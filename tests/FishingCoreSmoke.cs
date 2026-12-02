using System;
using System.IO;
using VanCan;

internal static class FishingCoreSmoke
{
    private const double Step = 0.05;
    private const int CastCost = 6;

    private static int Main()
    {
        Action[] cases =
        {
            MapGates,
            CastAndCatch,
            LostRounds,
            TimedCastAndTechniques,
            FightDistanceTracksStrength,
            PerfectCastFavorsHeavierFish,
            DailyCheckIn,
            RestoreActiveRound,
            RestoreCompletedRounds,
            EnergyClockResume,
            RodPurchaseAndEquip,
            CollectibleRodsAndLegacyLoad,
            CharacterUpgrade,
            InventorySales,
            AtomicSaveReplacementAndRecovery
        };

        try
        {
            foreach (Action test in cases)
            {
                test();
                Console.WriteLine("PASS " + test.Method.Name);
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }

        return 0;
    }

    private static void TimedCastAndTechniques()
    {
        var player = new PlayerState();
        int edge = FishingRules.CastDistance(player, 0, false, 0);
        int center = FishingRules.CastDistance(player, 0, false, .5);
        Require(center > edge, "timing centered gives more distance");
        Equal(edge, FishingRules.CastDistance(player, 0, false, 1), "timing is symmetric");
        FishingRound round = FishingRules.Start(player, 0, false, new Random(3), center);
        Equal((double)center, round.Distance, "cast distance reaches round");
        round.Tick(2.5, false);
        round.Strike();
        round.Tick(1.75, false);
        Require(round.RequiredDirection != 0, "direction prompt appears");
        int direction = round.RequiredDirection;
        double before = round.Tension;
        Require(!round.CounterPull(-direction) && round.Tension > before, "wrong input tensions line");
        Require(!round.CounterPull(direction), "one attempt per prompt");
        Require(round.UseTechnique(0) && !round.UseTechnique(0), "damage skill once per round");
        Require(round.UseTechnique(1) && round.UseTechnique(2), "other skills available separately");
        FishingRoundCheckpoint saved = round.CreateCheckpoint();
        FishingRound restored = FishingRound.Restore(player, saved);
        Require(restored != null && !restored.CanUseTechnique(0), "checkpoint retains skill use");
        round = restored;

        for (int tick = 0; tick < 700 && !round.IsFinished; tick++)
        {
            if (round.RequiredDirection != 0) round.CounterPull(round.RequiredDirection);
            round.Tick(Step, round.Tension < 75);
        }

        Equal(3, round.TurnsCompleted, "all three counter-pulls completed");
        Equal(RoundPhase.Won, round.Phase, "fish lands at zero strength");
        Equal(0d, round.Health, "strength depleted");
        Equal(0d, round.Distance, "fish moved to shore");
    }

    private static void FightDistanceTracksStrength()
    {
        var player = new PlayerState();
        FishingRound round = FishingRules.Start(player, 0, false, new Random(3), 30);
        round.Tick(2.5, false);
        round.Strike();

        for (int tick = 0; tick < 700 && !round.IsFinished; tick++)
        {
            double previousDistance = round.Distance;
            bool hold = round.Tension < 70;
            round.Tick(Step, hold);
            if (round.IsFinished) break;

            Require(round.Distance > 0, "an active fish cannot reach zero meters");
            Require(Math.Abs(round.Distance - 30 * round.Health / round.Fish.Hp) < .0011,
                "distance is proportional to remaining strength");
            Require(hold ? round.Distance <= previousDistance : round.Distance == previousDistance,
                "reeling advances the fish and releasing holds progress");
        }

        Equal(0, round.TurnsCompleted, "counter-pulls are optional");
        Equal(RoundPhase.Won, round.Phase, "steady reeling can finish without a hidden minimum");
        Equal(0d, round.Distance, "landing reaches zero distance");
        Equal(0d, round.Health, "landing reaches zero strength");
    }

    private static void PerfectCastFavorsHeavierFish()
    {
        Require(FishingRules.IsPerfectCast(.465) && FishingRules.IsPerfectCast(.535), "gold edges count");
        Require(!FishingRules.IsPerfectCast(.464) && !FishingRules.IsPerfectCast(.536), "outside gold is ordinary");
        foreach (bool far in new[] { false, true })
        {
            int ordinary = 0;
            int perfect = 0;
            for (int draw = 0; draw < 100; draw++)
            {
                int heaviest = far ? 3 : 2;
                if (CastWithDraw(draw, far, false) == heaviest) ordinary++;
                if (CastWithDraw(draw, far, true) == heaviest) perfect++;
                Equal(0, CastWithDraw(draw, false, true, true), "first cast remains a tutorial");
            }

            Equal(far ? 25 : 15, ordinary, "ordinary chance of heaviest eligible fish");
            Equal(far ? 55 : 45, perfect, "perfect chance of heaviest eligible fish");
        }
    }

    private static int CastWithDraw(int draw, bool far, bool perfect, bool tutorial = false)
    {
        var player = new PlayerState { TutorialStarted = !tutorial };
        if (far)
        {
            player.OwnedRods[1] = true;
            player.RodIndex = 1;
        }
        return FishingRules.Start(player, 0, far, new FixedDraw(draw), 30, perfect).FishIndex;
    }

    private sealed class FixedDraw : Random
    {
        private readonly int draw;

        internal FixedDraw(int draw)
        {
            this.draw = draw;
        }

        public override int Next(int maxValue) => maxValue == 100 ? draw : base.Next(maxValue);
    }

    private static void DailyCheckIn()
    {
        var player = new PlayerState();
        var priorDay = new DateTime(2026, 11, 26, 16, 59, 59, DateTimeKind.Utc);
        Require(FishingRules.ClaimCheckIn(player, priorDay), "first claim");
        Require(!FishingRules.ClaimCheckIn(player, priorDay), "same day rejected");
        Require(FishingRules.ClaimCheckIn(player, priorDay.AddSeconds(1)), "midnight in Vietnam resets");
        Require(!FishingRules.ClaimCheckIn(player, priorDay), "clock rollback cannot repeat claim");
        Equal(500L, player.Coins, "two rewards");
    }

    private static void MapGates()
    {
        int[] levels = { 1, 5, 10, 15, 20, 25 };
        int[] thresholds = { 0, 540, 1890, 3990, 6840, 10440 };
        Equal(levels.Length, FishingRules.Maps.Length, "map count");
        Equal(14790, FishingRules.ThresholdForLevel(30), "level 30 threshold");

        var player = new PlayerState();
        for (int mapIndex = 0; mapIndex < levels.Length; mapIndex++)
        {
            int level = levels[mapIndex];
            int threshold = thresholds[mapIndex];
            Equal(level, FishingRules.Maps[mapIndex].Level, "map unlock level");
            Equal(threshold, FishingRules.ThresholdForLevel(level), "XP threshold");

            if (level > 1)
            {
                player.Xp = threshold - 1;
                Equal(level - 1, FishingRules.LevelForXp(player.Xp), "level below threshold");
                Require(!FishingRules.IsUnlocked(player, mapIndex), "map stays locked before its threshold");
                Require(!FishingRules.CanCast(player, mapIndex, false), "cast respects the map level");
            }

            player.Xp = threshold;
            Equal(level, FishingRules.LevelForXp(player.Xp), "level at threshold");
            Require(FishingRules.IsUnlocked(player, mapIndex), "map unlocks at its threshold");
            Require(FishingRules.CanCast(player, mapIndex, false), "near cast works with starter gear");
            Require(FishingRules.IsUnlocked(player, 0), "earlier maps stay open");
        }
    }

    private static void CastAndCatch()
    {
        var player = new PlayerState
        {
            Xp = FishingRules.ThresholdForLevel(5) - FishingRules.Maps[0].Xp,
            Energy = 30
        };

        Require(!FishingRules.IsUnlocked(player, 1), "second map starts locked");
        Require(FishingRules.Start(player, 1, false, new Random(17)) == null, "locked map rejects the cast");
        Require(!FishingRules.CanCast(player, 0, true), "starter rod cannot cast far");
        Equal(30, player.Energy, "rejected cast preserves energy");

        var round = FishingRules.Start(player, 0, false, new Random(17));
        Require(round != null, "valid cast starts a round");
        Equal(30 - CastCost, player.Energy, "accepted cast spends energy");
        Equal(RoundPhase.Waiting, round.Phase, "cast starts waiting");
        Require(FishingRules.Start(player, 0, false, new Random(17)) == null, "active round blocks another cast");
        Equal(30 - CastCost, player.Energy, "blocked second cast cannot spend energy");

        AdvanceToStrike(round);
        round.Strike();
        Equal(RoundPhase.Fight, round.Phase, "timely strike starts the fight");

        LandFish(round);

        Equal(RoundPhase.Won, round.Phase, "managed tension lands a starter fish");
        Equal(FishingRules.Maps[0].Xp, round.XpGained, "catch grants map XP");
        Equal(FishingRules.ThresholdForLevel(5), player.Xp, "catch reaches level threshold");
        Require(FishingRules.IsUnlocked(player, 1), "second map unlocks immediately");
        Equal((long)round.Fish.Kg, player.TotalKg, "catch grants lifetime weight");
        Equal(1, FishCount(player), "catch grants one fish");
        Equal(0L, player.Coins, "catch does not grant coins");

        int settledEnergy = player.Energy;
        round.Tick(1, true);
        round.Strike();
        round.UseSkill();
        round.Abandon();
        Equal(RoundPhase.Won, round.Phase, "settled round keeps result");
        Equal(settledEnergy, player.Energy, "settled round keeps energy");
        Equal(FishingRules.ThresholdForLevel(5), player.Xp, "XP settles once");
        Equal((long)round.Fish.Kg, player.TotalKg, "weight settles once");
        Equal(1, FishCount(player), "fish settles once");
    }

    private static void LostRounds()
    {
        var player = new PlayerState { Energy = CastCost };
        var round = FishingRules.Start(player, 0, false, new Random(17));
        Require(round != null, "exact energy allows a cast");
        AdvanceToStrike(round);

        for (int step = 0; step < 200 && round.Phase == RoundPhase.Strike; step++)
            round.Tick(Step, false);

        Equal(RoundPhase.Lost, round.Phase, "missed strike loses the round");
        Require(!string.IsNullOrEmpty(round.Reason), "loss records a reason");
        Equal(0, player.Energy, "missed strike keeps the cast cost");
        Equal(0, player.Xp, "loss grants no XP");
        Equal(0L, player.TotalKg, "loss grants no weight");
        Equal(0, FishCount(player), "loss grants no fish");
        Require(!FishingRules.CanCast(player, 0, false), "insufficient energy blocks a cast");

        player.Energy = CastCost;
        round = FishingRules.Start(player, 0, false, new Random(17));
        Require(round != null, "new round allowed after loss");
        round.Abandon();
        round.Abandon();
        Equal(RoundPhase.Lost, round.Phase, "abandon settles the round");
        Equal(0, player.Energy, "abandon preserves the already-spent cast cost");
        Equal(0, FishCount(player), "abandon grants no fish");
    }

    private static void RestoreActiveRound()
    {
        const int mapIndex = 1;
        int nextLevelXp = FishingRules.ThresholdForLevel(10);
        var player = new PlayerState
        {
            Xp = nextLevelXp - FishingRules.Maps[mapIndex].Xp,
            Energy = 50,
            RodIndex = 1,
            CharacterLevel = 7
        };
        player.OwnedRods[1] = true;
        var round = FishingRules.Start(player, mapIndex, true, new Random(91));
        Require(round != null, "far cast creates a round");
        round.Tick(0.37, false);

        var restored = RestoreCheckpoint(player, round, out PlayerState restoredPlayer);
        Require(!FishingRules.CanCast(restoredPlayer, mapIndex, true), "restored round blocks a second cast");
        round.Tick(0.03, false);
        restored.Tick(0.03, false);
        CompareRounds(round, restored, "fractional tick remainder");
        AdvanceToStrike(round);
        AdvanceToStrike(restored);
        CompareRounds(round, restored, "waiting checkpoint replay");

        restored = RestoreCheckpoint(restoredPlayer, restored, out restoredPlayer);
        round.Strike();
        restored.Strike();
        CompareRounds(round, restored, "strike checkpoint replay");

        round.Tick(1.37, true);
        restored.Tick(1.37, true);
        round.UseSkill();
        restored.UseSkill();
        restored = RestoreCheckpoint(restoredPlayer, restored, out restoredPlayer);
        round.Tick(Step, false);
        restored.Tick(Step, false);
        Require(!restored.SkillAvailable, "restoring preserves a committed skill use");

        LandFish(round);
        LandFish(restored);
        CompareRounds(round, restored, "fight checkpoint replay");
        Equal(RoundPhase.Won, restored.Phase, "restored fight can be won");
        Equal(nextLevelXp, restoredPlayer.Xp, "restored catch grants XP once");
        Equal(50 - CastCost + 24, restoredPlayer.Energy, "restored catch only replenishes level-up energy");
        Equal((long)restored.Fish.Kg, restoredPlayer.TotalKg, "restored catch grants caught weight once");
        Equal(1, FishCount(restoredPlayer), "restored catch grants one fish");
    }

    private static void RestoreCompletedRounds()
    {
        var player = new PlayerState();
        var round = FishingRules.Start(player, 0, false, new Random(5));
        Require(round != null, "valid cast creates a round");
        var earlierCheckpoint = round.CreateCheckpoint();
        AdvanceToStrike(round);
        round.Strike();
        LandFish(round);
        Equal(RoundPhase.Won, round.Phase, "fixture lands a fish");

        var restored = RestoreCheckpoint(player, round, out PlayerState restoredPlayer);
        restored.Tick(60, true);
        restored.Strike();
        restored.Abandon();
        CompareRounds(round, restored, "settled win cannot change");
        Equal(player.Xp, restoredPlayer.Xp, "won checkpoint does not award XP again");
        Equal(player.TotalKg, restoredPlayer.TotalKg, "won checkpoint does not award weight again");
        Equal(1, FishCount(restoredPlayer), "won checkpoint does not award another fish");
        RequireCheckpointRejected(restoredPlayer, earlierCheckpoint, "settled session rejects its earlier checkpoint");
        Equal(1, FishCount(restoredPlayer), "rejecting earlier checkpoint preserves the catch");

        round = FishingRules.Start(restoredPlayer, 0, false, new Random(5));
        Require(round != null, "restored result permits a new cast");
        round.Abandon();
        restored = RestoreCheckpoint(restoredPlayer, round, out restoredPlayer);
        restored.Tick(60, false);
        CompareRounds(round, restored, "settled loss keeps its reason");
        Equal(1, FishCount(restoredPlayer), "lost checkpoint grants no fish");
    }

    private static FishingRound RestoreCheckpoint(PlayerState player, FishingRound round, out PlayerState loaded)
    {
        loaded = new PlayerState
        {
            Xp = player.Xp,
            Energy = player.Energy,
            RodIndex = player.RodIndex,
            CharacterLevel = player.CharacterLevel,
            Coins = player.Coins,
            TotalKg = player.TotalKg,
            TotalEarned = player.TotalEarned,
            Inventory = (int[])player.Inventory.Clone(),
            OwnedRods = (bool[])player.OwnedRods.Clone(),
            SeenFish = (bool[])player.SeenFish.Clone(),
            TutorialStarted = player.TutorialStarted,
            EnergyUpdatedUtcTicks = player.EnergyUpdatedUtcTicks,
            EnergyClockUtcTicks = player.EnergyClockUtcTicks,
            LatestSessionId = player.LatestSessionId,
            LatestSessionSettled = player.LatestSessionSettled
        };
        var restored = FishingRound.Restore(loaded, round.CreateCheckpoint());
        Require(restored != null, "valid checkpoint restores");
        CompareRounds(round, restored, "checkpoint state");
        Equal(player.Energy, loaded.Energy, "restoring does not charge another cast");
        Equal(player.Xp, loaded.Xp, "restoring preserves XP");
        Equal(player.TotalKg, loaded.TotalKg, "restoring preserves caught weight");
        Equal(FishCount(player), FishCount(loaded), "restoring preserves inventory");
        return restored;
    }

    private static void RequireCheckpointRejected(PlayerState player, FishingRoundCheckpoint checkpoint, string label)
    {
        try
        {
            FishingRound.Restore(player, checkpoint);
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new InvalidOperationException(label);
    }

    private static void CompareRounds(FishingRound original, FishingRound restored, string label)
    {
        Equal(original.SessionId, restored.SessionId, label + " session");
        Equal(original.MapIndex, restored.MapIndex, label + " map");
        Equal(original.FarCast, restored.FarCast, label + " distance selection");
        Equal(original.FishIndex, restored.FishIndex, label + " species");
        Equal(original.Phase, restored.Phase, label + " phase");
        Equal(original.TimeLeft, restored.TimeLeft, label + " timer");
        Equal(original.Tension, restored.Tension, label + " tension");
        Equal(original.Distance, restored.Distance, label + " distance");
        Equal(original.Health, restored.Health, label + " fish health");
        Equal(original.Critical, restored.Critical, label + " critical state");
        Equal(original.SkillAvailable, restored.SkillAvailable, label + " skill state");
        Equal(original.XpGained, restored.XpGained, label + " XP award");
        Equal(original.Reason, restored.Reason, label + " end reason");
    }

    private static void EnergyClockResume()
    {
        long effectiveUtc = DateTime.UtcNow.AddHours(1).Ticks;
        long rechargePeriod = TimeSpan.FromSeconds(FishingRules.EnergyRechargeSeconds).Ticks;
        var player = new PlayerState
        {
            Energy = FishingRules.MaxEnergy - 2,
            EnergyClockUtcTicks = effectiveUtc,
            EnergyUpdatedUtcTicks = effectiveUtc - rechargePeriod - rechargePeriod / 2
        };

        FishingRules.ResumeEnergyClock(player);
        Equal(effectiveUtc, player.EnergyClockUtcTicks, "clock does not go backward on resume");
        Equal(FishingRules.MaxEnergy - 1, player.Energy, "resume counts complete recharge periods");
        Equal(effectiveUtc - rechargePeriod / 2, player.EnergyUpdatedUtcTicks, "resume preserves partial recharge");

        FishingRules.PauseEnergyClock(player);
        FishingRules.ResumeEnergyClock(player);
        Equal(FishingRules.MaxEnergy - 1, player.Energy, "resuming cannot count the same period again");
    }

    private static void RodPurchaseAndEquip()
    {
        var player = new PlayerState();
        long price = FishingRules.Rods[1].Price;
        int requiredLevel = FishingRules.Rods[1].Level;
        player.Xp = FishingRules.ThresholdForLevel(requiredLevel);
        player.Coins = price - 1;
        Require(!FishingRules.BuyOrEquipRod(player, 1), "unaffordable purchase is rejected");
        Equal(price - 1, player.Coins, "failed purchase preserves balance");
        Equal(0, player.RodIndex, "failed purchase preserves equipped rod");
        Require(!player.OwnedRods[1], "failed purchase preserves ownership");

        player.Coins = price;
        Require(FishingRules.BuyOrEquipRod(player, 1), "affordable purchase is accepted");
        Require(player.OwnedRods[1], "purchase unlocks the rod");
        Equal(0L, player.Coins, "purchase charges the listed price");

        Require(FishingRules.BuyOrEquipRod(player, 0), "starter rod can be re-equipped");
        Equal(0, player.RodIndex, "starter rod equipped");
        Require(FishingRules.BuyOrEquipRod(player, 1), "owned rod can be re-equipped");
        Equal(1, player.RodIndex, "purchased rod equipped");
        Equal(0L, player.Coins, "equipping owned rods is free");
        Require(FishingRules.CanCast(player, 0, true), "upgraded rod can reach the far spot");
    }

    private static void CollectibleRodsAndLegacyLoad()
    {
        var player = new PlayerState
        {
            OwnedRods = new[] { true, true, false, false, false, false },
            RodIndex = 1,
            Xp = FishingRules.ThresholdForLevel(15) - 1,
            Coins = 700000
        };
        player.Normalize();
        Equal(FishingRules.Rods.Length, player.OwnedRods.Length, "legacy rod slots expanded");
        Equal(1, player.RodIndex, "legacy equipped rod");
        Equal(true, player.OwnedRods[1], "legacy owned rod");
        Equal(false, player.OwnedRods[6], "collectible stays locked");
        Equal(false, FishingRules.BuyOrEquipRod(player, 6), "collectible cannot skip level gate");
        player.Xp++;
        Equal(true, FishingRules.BuyRod(player, 6), "collectible purchase at exact price");
        Equal(1, player.RodIndex, "buying keeps the equipped rod");
        Equal(false, FishingRules.BuyRod(player, 6), "owned rod cannot be purchased twice");
        Equal(0L, player.Coins, "collectible price charged once");
        Equal(FishingRules.Rods[3].Damage, FishingRules.Rods[6].Damage, "stat parity with regular rod");
        Equal(true, FishingRules.Rods[6].IsCollectible, "collectible category");
        Equal(true, FishingRules.BuyOrEquipRod(player, 1), "switch to original rod");
        Equal(true, FishingRules.BuyOrEquipRod(player, 6), "equip owned collectible without payment");
        Equal(false, FishingRules.BuyOrEquipRod(player, 7), "later collectible unavailable");
    }

    private static void CharacterUpgrade()
    {
        var player = new PlayerState { Coins = 14999 };
        Require(!FishingRules.UpgradeCharacter(player), "unaffordable upgrade is rejected");
        Equal(1, player.CharacterLevel, "failed upgrade preserves character level");
        Equal(14999L, player.Coins, "failed upgrade preserves balance");

        player.Coins = 15000;
        Require(FishingRules.UpgradeCharacter(player), "first upgrade costs 15000 coins");
        Equal(2, player.CharacterLevel, "upgrade increases character level");
        Equal(1, FishingRules.LevelForXp(player.Xp), "upgrade preserves account level");
        Equal(0L, player.Coins, "upgrade charges the listed price");
    }

    private static void InventorySales()
    {
        var player = new PlayerState { TotalKg = 99, Coins = 25 };
        player.Inventory[0] = 3;
        player.Inventory[1] = 2;
        long unit0 = FishingRules.Fish[0].Price;
        long unit1 = FishingRules.Fish[1].Price;

        Equal(0L, FishingRules.Sell(player, 0, 4), "seller cannot sell more than held");
        Equal(3, player.Inventory[0], "rejected sale preserves inventory");
        Equal(25L, player.Coins, "rejected sale preserves balance");

        Equal(unit0 * 2, FishingRules.Sell(player, 0, 2), "sale pays the price times quantity");
        Equal(1, player.Inventory[0], "sale removes the selected quantity");
        Equal(2, player.Inventory[1], "sale preserves other species");
        Equal(unit0 + unit1 * 2, FishingRules.SellAll(player), "sell all pays remaining value");
        Equal(0, FishCount(player), "sell all empties inventory");
        Equal(0L, FishingRules.SellAll(player), "empty inventory yields no proceeds");

        Equal(unit0 * 3 + unit1 * 2, player.TotalEarned, "lifetime sales exclude opening balance");
        Equal(25L + player.TotalEarned, player.Coins, "wallet matches sale proceeds");
        Equal(99L, player.TotalKg, "selling preserves lifetime caught weight");
    }

    private static void AtomicSaveReplacementAndRecovery()
    {
        string directory = Path.Combine(Path.GetTempPath(), "fishing-save-smoke-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "profile.json");
        const string firstSave = "Cá đầu tiên";
        const string secondSave = "Cá thứ hai";
        const string damagedSave = "Dữ liệu hỏng";

        try
        {
            var file = new AtomicSaveFile(path);
            Equal<string>(null, file.Read(), "new profile has no save");
            Equal<string>(null, file.ReadBackup(), "new profile has no backup");
            file.Commit(firstSave);
            Equal(firstSave, file.Read(), "first commit writes the primary");
            Equal<string>(null, file.ReadBackup(), "first commit has no prior generation");

            file.Commit(secondSave);
            Equal(secondSave, file.Read(), "replacement writes the new primary");
            Equal(firstSave, file.ReadBackup(), "replacement retains the previous generation");

            File.WriteAllText(path, damagedSave);
            file.Recover(file.ReadBackup());
            Equal(firstSave, file.Read(), "recovery installs the validated backup as primary");
            Equal(firstSave, file.ReadBackup(), "recovery preserves the backup");
            string[] originals = Directory.GetFiles(directory, "profile.json.original-*");
            Equal(1, originals.Length, "recovery preserves exactly one copy of the replaced primary");
            Equal(damagedSave, File.ReadAllText(originals[0]), "preserved copy retains damaged data");

            File.Delete(path);
            bool refusedEmptyProfile = false;
            try
            {
                file.Read();
            }
            catch (InvalidDataException)
            {
                refusedEmptyProfile = true;
            }

            Require(refusedEmptyProfile, "missing primary with backup requires recovery");
            file.Recover(file.ReadBackup());
            Equal(firstSave, file.Read(), "recovery recreates a missing primary");
            Equal(firstSave, file.ReadBackup(), "missing-primary recovery retains backup");
            Equal(0, Directory.GetFiles(directory, "*.tmp").Length, "writes leave no temporary files");
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static void AdvanceToStrike(FishingRound round)
    {
        for (int step = 0; step < 200 && round.Phase == RoundPhase.Waiting; step++)
            round.Tick(Step, false);

        Equal(RoundPhase.Strike, round.Phase, "waiting reaches the strike window");
    }

    private static void LandFish(FishingRound round)
    {
        bool hold = true;
        for (int step = 0; step < 1200 && round.Phase == RoundPhase.Fight; step++)
        {
            if (round.Tension >= 64)
                hold = false;
            else if (round.Tension <= 28)
                hold = true;

            round.Tick(Step, hold);
        }
    }

    private static int FishCount(PlayerState player)
    {
        int count = 0;
        foreach (int quantity in player.Inventory)
            count += quantity;

        return count;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        if (!object.Equals(expected, actual))
            throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual);
    }
}
