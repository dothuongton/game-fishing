import assert from "node:assert/strict";
import test from "node:test";
import { Game, SAVE_KEY, fish, isPerfectCast, levelForXp, levelThreshold, maps, rods } from "../src/game.ts";

class MemoryStorage implements Storage {
  rejectWrites = false;
  private values = new Map<string, string>();

  get length(): number { return this.values.size; }
  clear(): void { this.values.clear(); }
  key(index: number): string | null { return [...this.values.keys()][index] ?? null; }
  getItem(key: string): string | null { return this.values.get(key) ?? null; }
  removeItem(key: string): void { this.values.delete(key); }

  setItem(key: string, value: string): void {
    if (this.rejectWrites) throw new Error("Storage full");
    this.values.set(key, value);
  }
}

function land(game: Game): void {
  let hold = true;
  for (let tick = 0; tick < 800 && game.round?.phase === "fight"; tick++) {
    if (game.round.tension > 81) hold = false;
    if (game.round.tension < 34) hold = true;
    if (game.round.requiredDirection !== 0) game.direction(game.round.requiredDirection);
    game.tick(0.05, hold);
  }
  assert.equal(game.round?.phase, "won");
}

test("a stale browser tab cannot overwrite a newer profile", () => {
  const storage = new MemoryStorage();
  const first = new Game(storage);
  const second = new Game(storage);
  assert.equal(first.checkIn(), true);
  const saved = storage.getItem(SAVE_KEY);
  assert.equal(second.checkIn(), false);
  assert.match(second.saveError, /tab khác/);
  assert.equal(storage.getItem(SAVE_KEY), saved);
  assert.equal(second.profile.coins, 0);
});

test("map XP thresholds and collectible rod purchase gates", () => {
  const game = new Game(new MemoryStorage());
  const thresholds = [0, 540, 1890, 3990, 6840, 10440];
  assert.equal(levelThreshold(30), 14790);
  assert.equal(fish.length, 24);
  assert.equal(rods.length, 8);

  for (let map = 0; map < maps.length; map++) {
    const level = maps[map].level;
    assert.equal(levelThreshold(level), thresholds[map]);
    if (map > 0) {
      game.profile.xp = thresholds[map] - 1;
      assert.equal(game.canCast(map, false), false);
    }
    game.profile.xp = thresholds[map];
    assert.equal(levelForXp(game.profile.xp), level);
    assert.equal(game.canCast(map, false), true);
  }

  assert.equal(game.canCast(0, true), false);
  game.profile.xp = 3990;
  game.profile.coins = 699999;
  assert.equal(game.buyRod(6), false);
  game.profile.coins++;
  assert.equal(game.buyRod(6), true);
  assert.equal(game.profile.rodIndex, 0);
  assert.equal(game.equipRod(6), true);
  assert.equal(game.canCast(3, true), true);
  assert.equal(game.profile.coins, 0);
  assert.equal(game.buyRod(6), false);
  assert.equal(rods[6].collectible, true);
  assert.equal(rods[6].damage, rods[3].damage);
  assert.equal(rods[7].criticalPercent, rods[5].criticalPercent);
});

test("timing distances and full seed distribution match Unity timed casts", () => {
  const preview = new Game(new MemoryStorage());
  assert.equal(preview.castDistance(0, false, 0), 6);
  assert.equal(preview.castDistance(0, false, 1), 6);
  assert.equal(preview.castDistance(0, false, 0.5), 58);
  assert.equal(preview.castDistance(0, false, 0.0625), 12); // tie rounds to even
  assert.equal(isPerfectCast(0.465), true);
  assert.equal(isPerfectCast(0.535), true);
  assert.equal(isPerfectCast(0.464), false);
  assert.equal(isPerfectCast(0.536), false);

  for (const far of [false, true]) {
    for (const perfect of [false, true]) {
      const histogram = [0, 0, 0, 0];
      for (let draw = 0; draw < 100; draw++) {
        const game = new Game(new MemoryStorage(), { random: () => (draw + 0.5) / 100 });
        game.profile.tutorialStarted = true;
        if (far) {
          game.profile.ownedRods[1] = true;
          game.profile.rodIndex = 1;
        }
        assert.equal(game.cast(0, far, perfect ? 0.5 : 0.4), true);
        histogram[game.round!.fishIndex]++;
      }
      assert.deepEqual(histogram, far ? perfect ? [0, 15, 30, 55] : [0, 30, 45, 25]
        : perfect ? [25, 30, 45, 0] : [50, 35, 15, 0]);
    }
  }
});

test("fixed-step fight, directions and techniques resume consistently", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  let game = new Game(storage, options);
  game.profile.xp = 510;
  assert.equal(game.cast(0, false, 0.5), true);
  assert.equal(game.profile.energy, 96);
  assert.equal(game.round?.fishIndex, 0);
  assert.equal(game.strike(), false);
  const session = game.round!.sessionId;

  game.tick(2.47, false);
  assert.equal(game.save(), true);
  game = new Game(storage, options);
  assert.equal(game.round?.sessionId, session);
  game.tick(0.03, false);
  assert.equal(game.round?.phase, "strike");
  assert.equal(game.strike(), true);
  game = new Game(storage, options);

  game.tick(0.05, true);
  assert.equal(game.round?.health, 49.822);
  assert.equal(game.round?.distance, 57.794);
  assert.equal(game.round?.tension, 20.8);
  game.tick(1.7, false);
  assert.equal(game.round?.requiredDirection, -1);
  assert.equal(game.direction(1), false);
  assert.equal(game.round?.tension, 8);
  assert.equal(game.direction(-1), false);
  assert.equal(game.skill(0), true);
  assert.equal(game.skill(0), false);
  assert.equal(game.skill(1), true);
  assert.equal(game.skill(2), true);
  game = new Game(storage, options);
  assert.deepEqual(game.round?.skillUses, [1, 1, 1, 0, 0]);

  land(game);
  assert.equal(game.profile.xp, 540);
  assert.equal(game.level, 5);
  assert.equal(game.profile.energy, 102);
  assert.equal(game.profile.inventory[0], 1);
  assert.equal(game.profile.totalKg, 8);

  game = new Game(storage, options);
  game.tick(60, true);
  assert.equal(game.round?.phase, "won");
  assert.equal(game.profile.inventory[0], 1);
  assert.equal(game.sell(0, 1), 16000);
  assert.equal(game.sellAll(), 0);
  assert.equal(game.profile.totalEarned, 16000);
  assert.equal(game.profile.coins, 16000);
  assert.equal(game.profile.seenFish[0], true);
  assert.equal(game.upgrade(), true);
  assert.equal(game.profile.characterLevel, 2);
  assert.equal(game.profile.coins, 1000);
});

test("missed strikes, a snapped line and abandoned rounds charge energy once", () => {
  const storage = new MemoryStorage();
  const game = new Game(storage, { random: () => 0, monotonicNow: () => 0 });
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(5, false);
  assert.equal(game.round?.phase, "lost");
  assert.equal(game.round?.reason, "Cá đã tuột mồi.");
  assert.equal(game.clearRound(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2, false);
  assert.equal(game.strike(), true);
  game.tick(10, true);
  assert.equal(game.round?.phase, "lost");
  assert.equal(game.round?.reason, "Dây câu bị đứt.");
  assert.equal(game.clearRound(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  assert.equal(game.abandon(), true);
  assert.equal(game.profile.energy, 84);
  assert.equal(game.profile.xp, 0);
});

test("daily reset in Vietnam, monotonic regeneration and recovery after storage error", () => {
  const storage = new MemoryStorage();
  let utc = Date.UTC(2026, 10, 26, 16, 59, 59);
  let monotonic = 0;
  const options = { now: () => utc, monotonicNow: () => monotonic, random: () => 0 };
  let game = new Game(storage, options);
  assert.equal(game.checkIn(), true);
  assert.equal(game.checkIn(), false);
  utc += 1000;
  assert.equal(game.checkIn(), true);
  utc -= 1000;
  assert.equal(game.checkIn(), false);

  storage.rejectWrites = true;
  assert.equal(game.cast(0, false, 0.5), false);
  assert.equal(game.round, null);
  assert.equal(game.profile.energy, 102);
  assert.ok(game.saveError);
  storage.rejectWrites = false;
  assert.equal(game.cast(0, false, 0.5), true);

  monotonic = 179_999;
  game.tick(0, false);
  assert.equal(game.profile.energy, 96);
  monotonic++;
  game.tick(0, false);
  assert.equal(game.profile.energy, 97);
  game.pause();
  monotonic += 180_000;
  game.tick(10, true);
  assert.equal(game.profile.energy, 97);
  assert.equal(game.round?.phase, "waiting");
  game.resume();
  game.tick(0, false);
  assert.equal(game.profile.energy, 97);

  storage.setItem(SAVE_KEY, "damaged");
  game = new Game(storage, options);
  assert.equal(game.recoveredBackup, true);
  assert.equal(game.profile.coins, 500);
  assert.equal(game.save(), true);
  assert.doesNotThrow(() => JSON.parse(storage.getItem(SAVE_KEY)!));
});

test("legacy six-slot records and positive safe-integer economy survive load", () => {
  const storage = new MemoryStorage();
  const game = new Game(storage, { monotonicNow: () => 0 });
  game.profile.coins = Number.MAX_SAFE_INTEGER - 100;
  game.profile.inventory[0] = 1;
  game.profile.ownedRods = [true, true, false, false, false, false];
  game.profile.rodIndex = 1;
  assert.equal(game.save(), true);
  const restored = new Game(storage, { monotonicNow: () => 0 });
  assert.deepEqual(restored.profile.ownedRods, [true, true, false, false, false, false, false, false]);
  assert.equal(restored.profile.rodIndex, 1);
  assert.equal(restored.sell(0, 1), 0);
  assert.equal(restored.sellAll(), 0);
  assert.equal(restored.profile.inventory[0], 1);
  assert.equal(restored.profile.coins, Number.MAX_SAFE_INTEGER - 100);
});

function unityProfile(): {
  SchemaVersion: number;
  ProfileId: string;
  SavedUtcTicks: number;
  Player: {
    Xp: number; Energy: number; RodIndex: number; CharacterLevel: number; Coins: number;
    TotalKg: number; TotalEarned: number; Inventory: number[]; OwnedRods: boolean[];
    TutorialStarted: boolean; LastCheckInDay: number;
  };
  Round: { Version: number; SessionId: string };
} {
  return {
    SchemaVersion: 1,
    ProfileId: "f".repeat(32),
    SavedUtcTicks: 639_317_376_000_000_000,
    Player: {
      Xp: 1890,
      Energy: 81,
      RodIndex: 2,
      CharacterLevel: 7,
      Coins: 270000,
      TotalKg: 4500,
      TotalEarned: 810000,
      Inventory: fish.map((_, index) => index === 2 ? 4 : 0),
      OwnedRods: [true, true, true, false, false, false],
      TutorialStarted: true,
      LastCheckInDay: 739950,
    },
    Round: { Version: 1, SessionId: "a".repeat(32) },
  };
}

test("Unity profile import previews without mutation, requires consent and retains prior browser backup", () => {
  const storage = new MemoryStorage();
  const options = { now: () => Date.UTC(2026, 11, 1), monotonicNow: () => 0, random: () => 0 };
  const game = new Game(storage, options);
  assert.equal(game.checkIn(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  const oldSession = game.round?.sessionId;
  const original = storage.getItem(SAVE_KEY);
  const raw = JSON.stringify(unityProfile());
  const preview = game.previewUnityProfile(raw);
  assert.equal(preview.omittedRound, true);
  assert.equal(preview.profile.ownedRods.length, 8);
  assert.equal(preview.profile.seenFish[2], true);
  assert.equal(game.profile.xp, 0);
  assert.equal(game.importUnityProfile(raw), false);
  assert.equal(storage.getItem(SAVE_KEY), original);

  storage.rejectWrites = true;
  assert.equal(game.importUnityProfile(raw, true), false);
  assert.equal(game.round?.sessionId, oldSession);
  assert.equal(game.profile.coins, 250);
  storage.rejectWrites = false;
  assert.equal(game.importUnityProfile(raw, true), true);
  assert.equal(game.round, null);
  assert.equal(game.profile.xp, 1890);
  assert.equal(game.profile.energy, 81);
  assert.equal(game.profile.rodIndex, 2);
  assert.equal(game.profile.characterLevel, 7);
  assert.equal(game.profile.coins, 270000);
  assert.equal(game.profile.totalKg, 4500);
  assert.equal(game.profile.totalEarned, 810000);
  assert.equal(game.profile.inventory[2], 4);
  assert.equal(game.profile.lastCheckInDay, 739950);
  assert.equal(storage.getItem(SAVE_KEY + ":backup"), original);
  assert.equal(new Game(storage, options).profile.xp, 1890);
});

test("Unity import rejects malformed schema, unsafe numbers, invalid equipment and inventories", () => {
  const game = new Game(new MemoryStorage());
  assert.throws(() => game.previewUnityProfile("{}"), /phiên bản 1/);
  assert.throws(() => game.previewUnityProfile("{"), /JSON/);
  const unsafe = unityProfile();
  unsafe.Player.Coins = Number.MAX_SAFE_INTEGER + 1;
  assert.throws(() => game.importUnityProfile(JSON.stringify(unsafe), true), /vượt giới hạn/);
  unsafe.Player.Coins = 1;
  unsafe.Player.OwnedRods[2] = false;
  assert.throws(() => game.previewUnityProfile(JSON.stringify(unsafe)), /trang bị/);
  unsafe.Player.OwnedRods[2] = true;
  unsafe.Player.Inventory[0] = -1;
  assert.throws(() => game.previewUnityProfile(JSON.stringify(unsafe)), /kho cá/);
  assert.equal(game.profile.coins, 0);
});

test("Thu cần closes waiting and bite windows once without refund or reward", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  const game = new Game(storage, options);
  assert.equal(game.retrieve(), false);
  assert.equal(game.cast(0, false, 0.5), true);

  storage.rejectWrites = true;
  assert.equal(game.retrieve(), false);
  assert.equal(game.round?.phase, "waiting");
  assert.equal(game.profile.energy, 96);
  storage.rejectWrites = false;
  assert.equal(game.retrieve(), true);
  assert.equal(game.round?.phase, "lost");
  assert.equal(game.round?.reason, "Đã thu cần.");
  assert.equal(game.retrieve(), false);
  assert.equal(game.strike(), false);
  assert.equal(new Game(storage, options).profile.energy, 96);

  assert.equal(game.clearRound(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2, false);
  assert.equal(game.round?.phase, "strike");
  assert.equal(game.retrieve(), true);
  assert.equal(game.profile.energy, 90);
  assert.equal(game.profile.inventory[0], 0);
  assert.equal(game.profile.xp, 0);

  assert.equal(game.clearRound(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2, false);
  assert.equal(game.strike(), true);
  assert.equal(game.retrieve(), false);
  assert.equal(game.round?.phase, "fight");
});

test("character level and coins gate skill and support upgrades; cast snapshots hold across reload", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  let game = new Game(storage, options);
  game.profile.coins = 100000;
  assert.equal(game.skillInfo(0).unlocked, true);
  assert.equal(game.skillInfo(3).unlocked, false);
  assert.equal(game.skillInfo(0).upgradeLevel, 3);
  assert.equal(game.upgradeSkill(0), false);
  assert.equal(game.supportInfo(0).equipped, true);
  assert.equal(game.equipSupport(1), false);
  assert.equal(game.equipSupport(2), false);
  assert.equal(game.profile.coins, 100000);

  game.profile.characterLevel = 7;
  assert.equal(game.skillInfo(3).unlocked, true);
  assert.equal(game.upgradeSkill(0), true);
  assert.equal(game.skillInfo(0).effect, "Giảm 15% sức cá tối đa");
  assert.equal(game.upgradeSkill(1), true);
  assert.equal(game.equipSupport(1), true);
  assert.equal(game.upgradeSupport(1), false);
  assert.equal(game.cast(0, false, 0.5), true);
  assert.deepEqual(game.round?.skillLevels, [2, 2, 1, 1, 0]);

  game.profile.characterLevel = 9;
  assert.equal(game.upgradeSkill(0), true);
  assert.equal(game.upgradeSupport(1), true);
  assert.equal(game.equipSupport(2), true);
  assert.equal(game.profile.coins, 32000);
  assert.equal(game.round?.supportIndex, 1);
  assert.equal(game.round?.supportLevel, 1);
  game = new Game(storage, options);
  assert.equal(game.supportInfo(2).equipped, true);
  assert.equal(game.supportInfo(1).level, 2);
  assert.equal(game.skillInfo(0).level, 3);
  assert.deepEqual(game.round?.skillLevels, [2, 2, 1, 1, 0]);

  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  assert.equal(game.round?.tieAvailable, true);
  game.tick(0.05, true);
  assert.equal(game.round?.health, 49.696); // Gear at cast: 282 milli-HP x 1.08.
  assert.equal(game.round?.tension, 20.8);
  assert.equal(game.skill(0), true);
  assert.equal(game.round?.health, 42.196); // Rank 2 is still equipped for this round.
  assert.equal(game.skill(1), true);
  game = new Game(storage, options);
  assert.equal(game.round?.phase, "fight"); // The ranked 76-tick effect is a valid checkpoint.
  assert.deepEqual(game.round?.skillUses, [1, 1, 0, 0, 0]);
  assert.equal(game.round?.fishStrength, 2);
});

test("upgraded support has measurable effects, while old records restore the neutral loadout", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  let game = new Game(storage, options);
  game.profile.characterLevel = 10;
  game.profile.coins = 29999;
  assert.equal(game.upgradeSupport(2), false);
  game.profile.coins++;
  assert.equal(game.upgradeSupport(2), true);
  assert.equal(game.equipSupport(2), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  game.tick(0.05, true);
  assert.equal(game.round?.tension, 20.688);
  assert.equal(game.round?.supportLevel, 2);

  const old = JSON.parse(storage.getItem(SAVE_KEY)!);
  delete old.profile.skillLevels;
  delete old.profile.supportLevels;
  delete old.profile.supportIndex;
  delete old.round.skillLevels;
  delete old.round.supportLevel;
  delete old.round.supportIndex;
  storage.setItem(SAVE_KEY, JSON.stringify(old));
  game = new Game(storage, options);
  assert.equal(game.round?.phase, "fight");
  assert.deepEqual(game.profile.skillLevels, [1, 1, 1, 1, 1]);
  assert.deepEqual(game.profile.supportLevels, [1, 1, 1]);
  assert.equal(game.profile.supportIndex, 0);
  assert.equal(game.round?.supportIndex, 0);

  const preview = game.previewUnityProfile(JSON.stringify(unityProfile()));
  assert.deepEqual(preview.profile.skillLevels, [1, 1, 1, 1, 1]);
  assert.deepEqual(preview.profile.supportLevels, [1, 1, 1]);
  assert.equal(preview.profile.supportIndex, 0);
});

test("Kéo dứt điểm unlocks and ranks up without changing the current fight's loadout", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  let game = new Game(storage, options);
  game.profile.characterLevel = 11;
  game.profile.coins = 240_000;
  assert.equal(game.skillInfo(4).unlocked, false);
  assert.equal(game.skillInfo(4).unlockLevel, 12);
  assert.equal(game.upgradeSkill(4), false);
  assert.equal(game.cast(0, false, 0.5), true);
  game.profile.characterLevel = 12;
  assert.equal(game.skillInfo(4).unlocked, true);
  assert.equal(game.upgradeSkill(4), false);
  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  assert.equal(game.round?.skillLevels[4], 0);
  assert.equal(game.skill(4), false);
  assert.equal(game.abandon(), true);
  assert.equal(game.clearRound(), true);

  game.profile.characterLevel = 13;
  assert.equal(game.upgradeSkill(4), true);
  assert.equal(game.profile.coins, 160_000);
  assert.equal(game.skillInfo(4).level, 2);
  assert.equal(game.cast(0, false, 0.5), true);
  assert.equal(game.skill(4), false);
  game.profile.characterLevel = 15;
  assert.equal(game.upgradeSkill(4), true);
  assert.equal(game.profile.coins, 0);
  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  assert.equal(game.round?.skillLevels[4], 2);
  assert.equal(game.skill(0), true);
  assert.equal(game.round?.health, 43.75);
  assert.equal(game.round?.tension, 20);
  assert.equal(game.skill(4), true);
  assert.equal(game.round?.health, 36.75);
  assert.equal(game.round?.tension, 8);
  assert.equal(game.skill(4), false);

  game = new Game(storage, options);
  assert.equal(game.skillInfo(4).level, 3);
  assert.equal(game.round?.skillLevels[4], 2);
  assert.equal(game.round?.skillUses[4], 1);
  assert.equal(game.skill(4), false);
});

test("old four-skill checkpoints preserve ranks and only unlock Kéo dứt điểm on a new cast", () => {
  const storage = new MemoryStorage();
  const options = { random: () => 0, monotonicNow: () => 0 };
  let game = new Game(storage, options);
  game.profile.characterLevel = 12;
  game.profile.coins = 16_000;
  assert.equal(game.upgradeSkill(3), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  assert.equal(game.skill(3), true);
  assert.equal(game.round?.skillUses[3], 1);

  const old = JSON.parse(storage.getItem(SAVE_KEY)!);
  old.profile.skillLevels.pop();
  old.round.skillLevels.pop();
  delete old.round.finisherAvailable;
  storage.setItem(SAVE_KEY, JSON.stringify(old));
  game = new Game(storage, options);
  assert.deepEqual(game.profile.skillLevels, [1, 1, 1, 2, 1]);
  assert.deepEqual(game.round?.skillLevels, [1, 1, 1, 2, 0]);
  assert.deepEqual(game.round?.skillUses, [0, 0, 0, 1, 0]);
  assert.equal(game.skill(3), false);
  assert.equal(game.skill(4), false);
  assert.equal(game.abandon(), true);
  assert.equal(game.clearRound(), true);
  assert.equal(game.cast(0, false, 0.5), true);
  game.tick(2.5, false);
  assert.equal(game.strike(), true);
  assert.equal(game.round?.skillLevels[4], 1);
  assert.equal(game.skill(4), true);
  assert.equal(game.round?.health, 44);
  assert.equal(game.round?.tension, 12);
});
