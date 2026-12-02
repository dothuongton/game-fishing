export const MAX_ENERGY = 102;
export const CAST_ENERGY = 6;
export const MAX_LEVEL = 30;
export const SAVE_KEY = "vancan:profile:v1";
const ENERGY_PER_LEVEL = 24;
const ENERGY_PERIOD_MS = 180_000;
const DAY_MS = 86_400_000;
const DOTNET_UNIX_DAY = 719_162;
const DOTNET_UNIX_TICKS = 621_355_968_000_000_000;
const DOTNET_MAX_TICKS = 3_155_378_975_999_999_999;
const CHECK_IN_COINS = 250;
const MAX_CHARACTER_LEVEL = 15;
const MAX_COUNT = 2_147_483_647;
const RATE = 20;
const STEP = 1 / RATE;
const SCALE = 1_000;
const LIMIT = 100 * SCALE;
const FIGHT_TICKS = 40 * RATE;
const TOTAL_TICKS = 60 * RATE;
const SCHEMA = 1;
const TIE_SKILL = 3;
const FINISHER_SKILL = 4;
const FINISHER_MASK = 1 << FINISHER_SKILL;
const TECHNIQUE_MASK = 0b111 | FINISHER_MASK;
const PHASES = ["waiting", "strike", "fight", "won", "lost"] as const;
export type Phase = typeof PHASES[number];

export const maps = [
  { id: "M01", name: "Ao Yên Bình", level: 1, xp: 30, farRange: 4, description: "Bờ cỏ và nước lặng, thích hợp tập giật và nhả cần.", startDistance: 55 },
  { id: "M02", name: "Bờ Sông Xanh", level: 5, xp: 75, farRange: 5, description: "Dòng sông tăng lực theo nhịp đều.", startDistance: 58 },
  { id: "M03", name: "Bờ Biển Sa Mạc", level: 10, xp: 120, farRange: 7, description: "Sóng ven vịnh báo hiệu những cú giật ngắn.", startDistance: 62 },
  { id: "M04", name: "Đập Thượng Lưu", level: 15, xp: 160, farRange: 9, description: "Dòng nước mạnh theo chu kỳ qua cửa đập.", startDistance: 66 },
  { id: "M05", name: "Hồ Mùa Thu", level: 20, xp: 200, farRange: 12, description: "Cá kéo mạnh đầu nhịp rồi chùng ở cuối nhịp.", startDistance: 70 },
  { id: "M06", name: "Hồ Bình Minh", level: 25, xp: 250, farRange: 15, description: "Cá đổi cách kéo khi sức còn 70% và 35%.", startDistance: 74 },
] as const;

export const fish = [
  { name: "Chép Bờ Cỏ", kg: 8, price: 16000, hp: 50, force: 4, map: 0 },
  { name: "Rô Đốm Bạc", kg: 12, price: 18000, hp: 60, force: 5, map: 0 },
  { name: "Trắm Vây Ngọc", kg: 18, price: 22000, hp: 68, force: 6, map: 0 },
  { name: "Trê Mắt Vàng", kg: 25, price: 27000, hp: 72, force: 8, map: 0 },
  { name: "Mè Dòng Xanh", kg: 58, price: 42000, hp: 68, force: 5, map: 1 },
  { name: "Chép Lam", kg: 84, price: 48000, hp: 90, force: 6, map: 1 },
  { name: "Ngạnh Vân Sông", kg: 120, price: 58000, hp: 100, force: 7, map: 1 },
  { name: "Trắm Vảy Đồng", kg: 180, price: 70000, hp: 112, force: 9, map: 1 },
  { name: "Kim Cát", kg: 180, price: 85000, hp: 95, force: 6, map: 2 },
  { name: "Nục Vây Lam", kg: 300, price: 95000, hp: 125, force: 7, map: 2 },
  { name: "Mú Vảy San Hô", kg: 620, price: 118000, hp: 142, force: 8, map: 2 },
  { name: "Đuối Đốm Hổ Phách", kg: 980, price: 145000, hp: 155, force: 10, map: 2 },
  { name: "Lăng Dòng Xiết", kg: 640, price: 145000, hp: 128, force: 8, map: 3 },
  { name: "Tầm Vân Đá", kg: 1800, price: 160000, hp: 170, force: 9, map: 3 },
  { name: "Trắm Giáp Xám", kg: 5200, price: 195000, hp: 190, force: 10, map: 3 },
  { name: "Kình Đập Cổ", kg: 10000, price: 240000, hp: 215, force: 12, map: 3 },
  { name: "Koi Lá Phong", kg: 5400, price: 245000, hp: 165, force: 10, map: 4 },
  { name: "Chép Vảy Hổ Phách", kg: 11800, price: 265000, hp: 220, force: 11, map: 4 },
  { name: "Hồng Vĩ Sương Thu", kg: 22000, price: 320000, hp: 245, force: 12, map: 4 },
  { name: "Lân Hồ Thu", kg: 50000, price: 390000, hp: 270, force: 14, map: 4 },
  { name: "Vược Sương Mai", kg: 48000, price: 390000, hp: 205, force: 12, map: 5 },
  { name: "Long Ngư Rạng Đông", kg: 82000, price: 425000, hp: 280, force: 13, map: 5 },
  { name: "Lam Kình Ánh Ngọc", kg: 130000, price: 520000, hp: 305, force: 14, map: 5 },
  { name: "Huyền Lân Thái Dương", kg: 230000, price: 680000, hp: 340, force: 16, map: 5 },
] as const;

const ordinaryUpperReach = { name: "Cần Thượng Lưu", level: 15, price: 550000, damage: 100, pull: 100, range: 9, collectible: false, criticalPercent: 165 };
const ordinaryDawn = { name: "Cần Bình Minh", level: 25, price: 1600000, damage: 150, pull: 150, range: 15, collectible: false, criticalPercent: 175 };
export const rods = [
  { name: "Cần Tre", level: 1, price: 0, damage: 25, pull: 25, range: 3, collectible: false, criticalPercent: 150 },
  { name: "Cần Sông", level: 5, price: 80000, damage: 50, pull: 50, range: 5, collectible: false, criticalPercent: 155 },
  { name: "Cần Thủy Triều", level: 10, price: 260000, damage: 75, pull: 75, range: 7, collectible: false, criticalPercent: 160 },
  ordinaryUpperReach,
  { name: "Cần Lá Phong", level: 20, price: 900000, damage: 125, pull: 125, range: 12, collectible: false, criticalPercent: 170 },
  ordinaryDawn,
  { ...ordinaryUpperReach, name: "Cần Vân Đá", price: 700000, collectible: true },
  { ...ordinaryDawn, name: "Cần Cực Quang", price: 2000000, collectible: true },
] as const;

interface UpgradeRank {
  characterLevel: number;
  price: number;
  power: number;
  tensionRelief?: number;
  effect: string;
}

interface UpgradeDefinition {
  name: string;
  description: string;
  ranks: readonly UpgradeRank[];
}

export const skills: readonly UpgradeDefinition[] = [
  {
    name: "Giật mạnh",
    description: "Làm cá mất ngay một phần sức tối đa.",
    ranks: [
      { characterLevel: 1, price: 0, power: 1250, effect: "Giảm 12,5% sức cá tối đa" },
      { characterLevel: 3, price: 8_000, power: 1500, effect: "Giảm 15% sức cá tối đa" },
      { characterLevel: 9, price: 30_000, power: 1800, effect: "Giảm 18% sức cá tối đa" },
    ],
  },
  {
    name: "Hãm cá",
    description: "Giảm một nửa lực của cá trong một khoảng ngắn.",
    ranks: [
      { characterLevel: 1, price: 0, power: 60, effect: "Giảm lực cá trong 3 giây" },
      { characterLevel: 4, price: 10_000, power: 76, effect: "Giảm lực cá trong 3,8 giây" },
      { characterLevel: 10, price: 36_000, power: 92, effect: "Giảm lực cá trong 4,6 giây" },
    ],
  },
  {
    name: "Xả cước",
    description: "Thả lỏng dây ngay khi độ căng tăng.",
    ranks: [
      { characterLevel: 1, price: 0, power: 35, effect: "Giảm 35 điểm căng dây" },
      { characterLevel: 5, price: 12_000, power: 42, effect: "Giảm 42 điểm căng dây" },
      { characterLevel: 11, price: 42_000, power: 50, effect: "Giảm 50 điểm căng dây" },
    ],
  },
  {
    name: "Giữ dây",
    description: "Hạ độ căng ở nhịp kéo tiếp theo.",
    ranks: [
      { characterLevel: 7, price: 0, power: 30, effect: "Giảm 30 điểm căng dây" },
      { characterLevel: 8, price: 16_000, power: 36, effect: "Giảm 36 điểm căng dây" },
      { characterLevel: 14, price: 48_000, power: 44, effect: "Giảm 44 điểm căng dây" },
    ],
  },
  {
    name: "Kéo dứt điểm",
    description: "Giảm một phần sức còn lại của cá và hạ độ căng dây ngay lập tức.",
    ranks: [
      { characterLevel: 12, price: 0, power: 12, tensionRelief: 8, effect: "Giảm 12% sức cá còn lại và 8 điểm căng dây" },
      { characterLevel: 13, price: 80_000, power: 16, tensionRelief: 12, effect: "Giảm 16% sức cá còn lại và 12 điểm căng dây" },
      { characterLevel: 15, price: 160_000, power: 20, tensionRelief: 16, effect: "Giảm 20% sức cá còn lại và 16 điểm căng dây" },
    ],
  },
];

export const supportKits: readonly UpgradeDefinition[] = [
  {
    name: "Bộ cơ bản",
    description: "Bộ đồ câu mặc định, có thể dùng ngay.",
    ranks: [{ characterLevel: 1, price: 0, power: 0, effect: "Chỉ số cơ bản" }],
  },
  {
    name: "Bộ trợ lực",
    description: "Tăng sức kéo tác dụng lên cá khi giữ cần.",
    ranks: [
      { characterLevel: 4, price: 0, power: 8, effect: "Tăng 8% sát thương khi giữ kéo" },
      { characterLevel: 8, price: 20_000, power: 13, effect: "Tăng 13% sát thương khi giữ kéo" },
      { characterLevel: 13, price: 70_000, power: 19, effect: "Tăng 19% sát thương khi giữ kéo" },
    ],
  },
  {
    name: "Bộ chống căng",
    description: "Giảm tốc độ dây căng lên khi giữ cần.",
    ranks: [
      { characterLevel: 7, price: 0, power: 8, effect: "Giảm 8% tốc độ tăng căng dây" },
      { characterLevel: 10, price: 30_000, power: 14, effect: "Giảm 14% tốc độ tăng căng dây" },
      { characterLevel: 15, price: 100_000, power: 20, effect: "Giảm 20% tốc độ tăng căng dây" },
    ],
  },
];

export interface UpgradeInfo {
  name: string;
  description: string;
  level: number;
  maxLevel: number;
  unlocked: boolean;
  unlockLevel: number;
  upgradeLevel: number | null;
  upgradePrice: number;
  canUpgrade: boolean;
  effect: string;
  nextEffect: string | null;
}

export interface Profile {
  xp: number;
  energy: number;
  coins: number;
  totalKg: number;
  totalEarned: number;
  rodIndex: number;
  characterLevel: number;
  skillLevels: number[];
  supportLevels: number[];
  supportIndex: number;
  inventory: number[];
  ownedRods: boolean[];
  seenFish: boolean[];
  lastCheckInDay: number;
  tutorialStarted: boolean;
  energyAnchorMs: number;
  clockMs: number;
}

interface RoundState {
  sessionId: string;
  phase: Phase;
  map: number;
  fishIndex: number;
  far: boolean;
  fishHp: number;
  fishKg: number;
  fishForce: number;
  awardXp: number;
  rodDamage: number;
  rodCriticalPercent: number;
  totalPull: number;
  criticalChance: number;
  criticalRoll: number;
  critical: boolean;
  tieAvailable: boolean;
  tieQueued: boolean;
  tieUsed: boolean;
  finisherAvailable: boolean;
  skillLevels: number[];
  supportIndex: number;
  supportLevel: number;
  waitingTicks: number;
  strikeTicks: number;
  lifetimeTicks: number;
  phaseTicks: number;
  remainder: number;
  tension: number;
  distance: number;
  castDistance: number;
  health: number;
  maximumTensionTicks: number;
  turnsCompleted: number;
  lastTurnWindow: number;
  techniqueMask: number;
  calmTicks: number;
  xpGained: number;
  reason: string;
}

export interface Round {
  sessionId: string;
  phase: Phase;
  map: number;
  fishIndex: number;
  far: boolean;
  tension: number;
  distance: number;
  maxDistance: number;
  health: number;
  timeLeft: number;
  xpGained: number;
  reason: string;
  requiredDirection: -1 | 0 | 1;
  skillUses: number[];
  skillLevels: number[];
  supportIndex: number;
  supportLevel: number;
  tieAvailable: boolean;
  turnsCompleted: number;
  fishSurging: boolean;
  fishStrength: number;
  critical: boolean;
}

interface SaveEnvelope {
  version: number;
  profile: Profile;
  round: RoundState | null;
}

export interface UnityImportPreview {
  profile: Profile;
  omittedRound: boolean;
}

interface GameOptions {
  random?: () => number;
  now?: () => number;
  monotonicNow?: () => number;
}

function validIndex(index: number, count: number): boolean {
  return Number.isInteger(index) && index >= 0 && index < count;
}

function integer(value: unknown, min: number, max: number): value is number {
  return typeof value === "number" && Number.isSafeInteger(value) && value >= min && value <= max;
}

function between(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(value, max));
}

export function levelThreshold(level: number): number {
  const bounded = between(Math.trunc(level), 1, MAX_LEVEL);
  return 15 * (bounded - 1) * (bounded + 4);
}

export function levelForXp(xp: number): number {
  let level = 1;
  while (level < MAX_LEVEL && xp >= levelThreshold(level + 1)) level++;
  return level;
}

export function isPerfectCast(timing: number): boolean {
  return timing >= 0.465 && timing <= 0.535;
}

export function checkInDay(utcMs: number): number {
  return DOTNET_UNIX_DAY + Math.floor((utcMs + 7 * 3_600_000) / DAY_MS);
}

function roundToEven(value: number): number {
  const lower = Math.floor(value);
  return value - lower === 0.5 ? lower + lower % 2 : Math.round(value);
}

function randomUnit(random: () => number): number {
  const value = random();
  return Number.isFinite(value) ? between(value, 0, 1 - Number.EPSILON) : 0;
}

function speciesOffset(far: boolean, perfect: boolean, draw: number): number {
  if (far) return draw < (perfect ? 15 : 30) ? 1 : draw < (perfect ? 45 : 75) ? 2 : 3;
  return draw < (perfect ? 25 : 50) ? 0 : draw < (perfect ? 55 : 85) ? 1 : 2;
}

function active(round: RoundState | null): round is RoundState {
  return round !== null && round.phase !== "won" && round.phase !== "lost";
}

function baseRanks(catalog: readonly UpgradeDefinition[]): number[] {
  return catalog.map(() => 1);
}

function validRankLevels(levels: unknown, catalog: readonly UpgradeDefinition[], characterLevel?: number): levels is number[] {
  return Array.isArray(levels) && levels.length === catalog.length && levels.every((rank, index) =>
    integer(rank, 1, catalog[index].ranks.length) &&
    (characterLevel === undefined || rank === 1 || characterLevel >= catalog[index].ranks[rank - 1].characterLevel));
}

function upgradeInfo(item: UpgradeDefinition, level: number, profile: Profile): UpgradeInfo {
  const next = item.ranks[level];
  const unlockLevel = item.ranks[0].characterLevel;
  return {
    name: item.name,
    description: item.description,
    level,
    maxLevel: item.ranks.length,
    unlocked: profile.characterLevel >= unlockLevel,
    unlockLevel,
    upgradeLevel: next?.characterLevel ?? null,
    upgradePrice: next?.price ?? 0,
    canUpgrade: Boolean(next && profile.characterLevel >= next.characterLevel && profile.coins >= next.price),
    effect: item.ranks[level - 1].effect,
    nextEffect: next?.effect ?? null,
  };
}

function newProfile(): Profile {
  return {
    xp: 0,
    energy: MAX_ENERGY,
    coins: 0,
    totalKg: 0,
    totalEarned: 0,
    rodIndex: 0,
    characterLevel: 1,
    skillLevels: baseRanks(skills),
    supportLevels: baseRanks(supportKits),
    supportIndex: 0,
    inventory: fish.map(() => 0),
    ownedRods: rods.map((_, index) => index === 0),
    seenFish: fish.map(() => false),
    lastCheckInDay: 0,
    tutorialStarted: false,
    energyAnchorMs: 0,
    clockMs: 0,
  };
}

function cloneProfile(profile: Profile): Profile {
  return {
    ...profile,
    inventory: [...profile.inventory],
    ownedRods: [...profile.ownedRods],
    seenFish: [...profile.seenFish],
    skillLevels: [...profile.skillLevels],
    supportLevels: [...profile.supportLevels],
  };
}

function decodeSave(raw: string | null): SaveEnvelope | null {
  if (raw === null) return null;
  let data: SaveEnvelope;
  try {
    data = JSON.parse(raw) as SaveEnvelope;
  } catch {
    return null;
  }
  if (!data || data.version !== SCHEMA || !data.profile) return null;
  const profile = data.profile;
  if (!integer(profile.xp, 0, levelThreshold(MAX_LEVEL)) || !integer(profile.energy, 0, MAX_ENERGY) ||
    !integer(profile.coins, 0, Number.MAX_SAFE_INTEGER) || !integer(profile.totalKg, 0, Number.MAX_SAFE_INTEGER) ||
    !integer(profile.totalEarned, 0, Number.MAX_SAFE_INTEGER) || !integer(profile.lastCheckInDay, 0, Number.MAX_SAFE_INTEGER) ||
    !integer(profile.energyAnchorMs, 0, Number.MAX_SAFE_INTEGER) || !integer(profile.clockMs, 0, Number.MAX_SAFE_INTEGER) ||
    profile.energyAnchorMs > profile.clockMs || !integer(profile.characterLevel, 1, MAX_CHARACTER_LEVEL) ||
    typeof profile.tutorialStarted !== "boolean" || !Array.isArray(profile.inventory) ||
    profile.inventory.length !== fish.length || !profile.inventory.every(value => integer(value, 0, MAX_COUNT)) ||
    !Array.isArray(profile.seenFish) || profile.seenFish.length !== fish.length ||
    !profile.seenFish.every(value => typeof value === "boolean") ||
    !Array.isArray(profile.ownedRods) || ![6, rods.length].includes(profile.ownedRods.length) ||
    !profile.ownedRods.every(value => typeof value === "boolean") || !profile.ownedRods[0] ||
    !validIndex(profile.rodIndex, profile.ownedRods.length) || !profile.ownedRods[profile.rodIndex]) return null;

  if (profile.skillLevels === undefined) profile.skillLevels = baseRanks(skills);
  else if (Array.isArray(profile.skillLevels) && profile.skillLevels.length === FINISHER_SKILL) profile.skillLevels.push(1);
  if (profile.supportLevels === undefined) profile.supportLevels = baseRanks(supportKits);
  if (profile.supportIndex === undefined) profile.supportIndex = 0;
  if (!validRankLevels(profile.skillLevels, skills, profile.characterLevel) ||
    !validRankLevels(profile.supportLevels, supportKits, profile.characterLevel) ||
    !validIndex(profile.supportIndex, supportKits.length) ||
    profile.characterLevel < supportKits[profile.supportIndex].ranks[0].characterLevel) return null;

  const round = data.round;
  if (round !== null) {
    if (!record(round)) return null;
    if (round.skillLevels === undefined) round.skillLevels = baseRanks(skills);
    else if (Array.isArray(round.skillLevels) && round.skillLevels.length === FINISHER_SKILL) round.skillLevels.push(1);
    if (round.finisherAvailable === undefined) round.finisherAvailable = false;
    if (round.supportIndex === undefined) round.supportIndex = 0;
    if (round.supportLevel === undefined) round.supportLevel = 1;
    if (!validRound(round)) return null;
  }

  while (profile.ownedRods.length < rods.length) profile.ownedRods.push(false);
  for (let index = 0; index < fish.length; index++) {
    if (profile.inventory[index] > 0) profile.seenFish[index] = true;
  }
  return data;
}

function record(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function unityField(source: Record<string, unknown>, name: string): unknown {
  return Object.hasOwn(source, name) ? source[name] : source[name[0].toLowerCase() + name.slice(1)];
}

function unityTime(value: unknown): number {
  if (value === undefined || value === 0) return 0;
  if (typeof value !== "number" || !Number.isInteger(value) || value < DOTNET_UNIX_TICKS || value > DOTNET_MAX_TICKS) {
    throw new Error("Mốc thời gian trong bản lưu Unity không hợp lệ.");
  }
  return Math.floor((value - DOTNET_UNIX_TICKS) / 10_000);
}

export function previewUnityProfile(raw: string): UnityImportPreview {
  if (typeof raw !== "string" || raw.length > 1_000_000) {
    throw new Error("Tệp lưu Unity quá lớn hoặc có định dạng sai.");
  }
  let envelope: unknown;
  try {
    envelope = JSON.parse(raw.replace(/^\uFEFF/, ""));
  } catch {
    throw new Error("Tệp lưu Unity không phải JSON hợp lệ.");
  }
  if (!record(envelope) || unityField(envelope, "SchemaVersion") !== 1) {
    throw new Error("Chỉ hỗ trợ tệp profile.json Unity phiên bản 1.");
  }

  const profileId = unityField(envelope, "ProfileId");
  const source = unityField(envelope, "Player");
  if (typeof profileId !== "string" || !/^[a-f0-9]{32}$/i.test(profileId) || !record(source)) {
    throw new Error("Tệp thiếu mã hồ sơ hoặc dữ liệu người chơi Unity.");
  }

  const xp = unityField(source, "Xp");
  const energy = unityField(source, "Energy");
  const coins = unityField(source, "Coins");
  const totalKg = unityField(source, "TotalKg");
  const totalEarned = unityField(source, "TotalEarned");
  const rodIndex = unityField(source, "RodIndex");
  const characterLevel = unityField(source, "CharacterLevel");
  const inventory = unityField(source, "Inventory");
  const ownedRods = unityField(source, "OwnedRods");
  const seenFish = unityField(source, "SeenFish");
  const lastCheckInDay = unityField(source, "LastCheckInDay") ?? 0;
  const tutorialStarted = unityField(source, "TutorialStarted") ?? false;

  if (!integer(coins, 0, Number.MAX_SAFE_INTEGER) || !integer(totalKg, 0, Number.MAX_SAFE_INTEGER) ||
    !integer(totalEarned, 0, Number.MAX_SAFE_INTEGER)) {
    throw new Error("Số xu hoặc khối lượng trong bản lưu Unity vượt giới hạn của bản web hoặc có giá trị sai.");
  }
  if (!integer(xp, 0, levelThreshold(MAX_LEVEL)) || !integer(energy, 0, MAX_ENERGY) ||
    !integer(characterLevel, 1, MAX_CHARACTER_LEVEL) || !integer(lastCheckInDay, 0, 3_652_058) ||
    typeof tutorialStarted !== "boolean" || !Array.isArray(inventory) || inventory.length !== fish.length ||
    !inventory.every(value => integer(value, 0, MAX_COUNT)) ||
    !Array.isArray(ownedRods) || ![6, rods.length].includes(ownedRods.length) ||
    !ownedRods.every(value => typeof value === "boolean") || !ownedRods[0] ||
    !integer(rodIndex, 0, ownedRods.length - 1) || !ownedRods[rodIndex] ||
    (seenFish !== undefined && (!Array.isArray(seenFish) || seenFish.length !== fish.length ||
      !seenFish.every(value => typeof value === "boolean")))) {
    throw new Error("Tiến trình, kho cá hoặc trang bị trong bản lưu Unity không hợp lệ.");
  }

  const round = unityField(envelope, "Round");
  if (round !== undefined && round !== null && !record(round)) {
    throw new Error("Dữ liệu lượt câu Unity không hợp lệ.");
  }
  const hasRound = record(round) && (Boolean(unityField(round, "SessionId")) || Boolean(unityField(round, "Version")));
  const session = unityField(source, "LatestSessionId");
  const hasPendingSession = typeof session === "string" && session.length > 0 &&
    unityField(source, "LatestSessionSettled") === false;

  const energyAnchorMs = unityTime(unityField(source, "EnergyUpdatedUtcTicks"));
  const clockMs = Math.max(energyAnchorMs, unityTime(unityField(source, "EnergyClockUtcTicks")));
  return {
    profile: {
      xp,
      energy,
      coins,
      totalKg,
      totalEarned,
      rodIndex,
      characterLevel,
      skillLevels: baseRanks(skills),
      supportLevels: baseRanks(supportKits),
      supportIndex: 0,
      inventory: [...inventory],
      ownedRods: rods.map((_, index) => ownedRods[index] ?? false),
      seenFish: inventory.map((count, index) => count > 0 || Boolean(seenFish?.[index])),
      lastCheckInDay,
      tutorialStarted,
      energyAnchorMs: energy === MAX_ENERGY ? 0 : energyAnchorMs,
      clockMs,
    },
    omittedRound: hasRound || hasPendingSession,
  };
}

function validRound(round: RoundState): boolean {
  if (!round || typeof round.sessionId !== "string" || round.sessionId.length < 1 || round.sessionId.length > 80 ||
    !PHASES.includes(round.phase) || !validIndex(round.map, maps.length) || !validIndex(round.fishIndex, fish.length) ||
    fish[round.fishIndex].map !== round.map || typeof round.far !== "boolean" ||
    typeof round.tieAvailable !== "boolean" || typeof round.tieQueued !== "boolean" ||
    typeof round.tieUsed !== "boolean" || typeof round.finisherAvailable !== "boolean" || typeof round.critical !== "boolean" ||
    (round.tieQueued && (round.tieUsed || round.phase !== "fight")) ||
    (!round.tieAvailable && (round.tieQueued || round.tieUsed)) ||
    !validRankLevels(round.skillLevels, skills) || !validIndex(round.supportIndex, supportKits.length) ||
    !integer(round.supportLevel, 1, supportKits[round.supportIndex].ranks.length) ||
    !integer(round.fishHp, 1, 20_000) || !integer(round.fishKg, 1, Number.MAX_SAFE_INTEGER) ||
    !integer(round.fishForce, 1, 100) || !integer(round.awardXp, 1, levelThreshold(MAX_LEVEL)) ||
    !integer(round.rodDamage, 1, 100_000) || !integer(round.rodCriticalPercent, 100, 1000) ||
    !integer(round.totalPull, 1, 100_000) || !integer(round.criticalChance, 0, 199) ||
    !integer(round.criticalRoll, 0, 199) || !integer(round.waitingTicks, 40, 100) ||
    (round.strikeTicks !== 30 && round.strikeTicks !== 50) ||
    !integer(round.lifetimeTicks, 0, TOTAL_TICKS) || !integer(round.phaseTicks, 0, round.lifetimeTicks) ||
    !(typeof round.remainder === "number" && round.remainder >= 0 && round.remainder < STEP) ||
    !integer(round.tension, 0, LIMIT) ||
    !integer(round.castDistance, 6 * SCALE, 85 * SCALE) || !integer(round.distance, 0, round.castDistance) ||
    !integer(round.health, 0, round.fishHp * SCALE) || !integer(round.maximumTensionTicks, 0, RATE) ||
    !integer(round.turnsCompleted, 0, 3) || !integer(round.lastTurnWindow, -1, Math.floor(FIGHT_TICKS / 60)) ||
    !integer(round.techniqueMask, 0, TECHNIQUE_MASK) || (round.techniqueMask & ~TECHNIQUE_MASK) !== 0 ||
    (!round.finisherAvailable && (round.techniqueMask & FINISHER_MASK) !== 0) ||
    !integer(round.calmTicks, 0, skills[1].ranks[round.skillLevels[1] - 1].power) ||
    !integer(round.xpGained, 0, round.awardXp) || typeof round.reason !== "string" ||
    (round.phase !== "won" && round.xpGained !== 0) || (round.phase !== "lost" && round.reason !== "")) return false;

  if (round.phase === "waiting") return round.phaseTicks === round.lifetimeTicks && round.phaseTicks < round.waitingTicks;
  if (round.phase === "strike") return round.lifetimeTicks === round.waitingTicks + round.phaseTicks &&
    round.phaseTicks < round.strikeTicks;
  if (round.phase === "fight") {
    const elapsedStrike = round.lifetimeTicks - round.waitingTicks - round.phaseTicks;
    return elapsedStrike >= 0 && elapsedStrike < round.strikeTicks && round.phaseTicks < FIGHT_TICKS &&
      round.health > 0 && round.maximumTensionTicks < RATE && round.critical === (round.criticalRoll < round.criticalChance);
  }
  if (round.phase === "won") return round.phaseTicks === 0 && round.health === 0 && round.distance === 0;
  return round.phaseTicks === 0 && round.reason.length > 0;
}

function safeStorage(): Storage | undefined {
  try {
    return globalThis.localStorage;
  } catch {
    return undefined;
  }
}

let roundCounter = 0;
function newRoundId(now: number): string {
  return globalThis.crypto?.randomUUID?.() ?? `${now}-${++roundCounter}`;
}

function forceAt(round: RoundState): number {
  const time = round.phaseTicks - 1;
  let force = round.fishForce;
  switch (round.map) {
    case 1: force += time % 80 >= 60 ? 3 : 0; break;
    case 2: force += time % 100 >= 90 ? 5 : 0; break;
    case 3: force += time % 120 >= 90 ? 6 : 0; break;
    case 4: force += time % 120 < 40 ? 4 : time % 120 >= 80 ? -2 : 0; break;
    case 5: {
      const remaining = round.health * 100;
      const full = round.fishHp * SCALE;
      force += remaining > 70 * full ? 0 : remaining >= 35 * full ? 3 : 5;
      break;
    }
  }
  return force;
}

function requiredDirection(round: RoundState): -1 | 0 | 1 {
  const window = Math.floor(round.phaseTicks / 60);
  if (round.phase !== "fight" || round.turnsCompleted >= 3 || round.phaseTicks < 35 ||
    round.phaseTicks % 60 >= 48 || round.lastTurnWindow === window) return 0;
  return (window + round.fishIndex) % 2 === 0 ? -1 : 1;
}

function surge(round: RoundState): boolean {
  return round.phase === "fight" && round.calmTicks === 0 &&
    (requiredDirection(round) !== 0 || round.phaseTicks % 80 >= 60);
}

function strength(round: RoundState): number {
  const force = round.phase === "fight" ? forceAt(round) : round.fishForce;
  if (round.calmTicks > 0) return Math.max(1, Math.floor(force / 2));
  return force + (surge(round) ? 4 : 0);
}

function phaseDuration(round: RoundState): number {
  if (round.phase === "waiting") return round.waitingTicks;
  if (round.phase === "strike") return round.strikeTicks;
  if (round.phase === "fight") return FIGHT_TICKS;
  return 0;
}

export class Game {
  profile: Profile;
  saveError = "";
  recoveredBackup = false;

  private state: RoundState | null;
  private readonly storage: Storage | undefined;
  private readonly random: () => number;
  private readonly now: () => number;
  private readonly monotonicNow: () => number;
  private clockBase = 0;
  private monotonicBase = 0;
  private paused = false;
  private lastSaved: string | null = null;
  private observedPrimary: string | null = null;
  private needsPrimaryRepair = false;
  private checkpointPending = false;
  private lastSaveAttempt = -Infinity;

  constructor(storage?: Storage, options: GameOptions = {}) {
    this.storage = storage ?? safeStorage();
    this.random = options.random ?? Math.random;
    this.now = options.now ?? Date.now;
    this.monotonicNow = options.monotonicNow ?? (() => performance.now());

    const restored = this.readSave();
    this.profile = restored?.profile ?? newProfile();
    this.state = restored?.round ?? null;
    if (!this.storage && typeof window !== "undefined") {
      this.saveError = "Trình duyệt chưa cho phép lưu. Tiến trình chỉ giữ trong phiên này.";
    }
    this.startClock();
  }

  get level(): number {
    return levelForXp(this.profile.xp);
  }

  get canCheckIn(): boolean {
    return checkInDay(this.now()) > this.profile.lastCheckInDay;
  }

  get upgradePrice(): number {
    const level = this.profile.characterLevel;
    return level >= MAX_CHARACTER_LEVEL ? 0 : 15000 * level * level;
  }

  get round(): Round | null {
    const round = this.state;
    if (!round) return null;
    return {
      sessionId: round.sessionId,
      phase: round.phase,
      map: round.map,
      fishIndex: round.fishIndex,
      far: round.far,
      tension: round.tension / SCALE,
      distance: round.distance / SCALE,
      maxDistance: round.castDistance / SCALE,
      health: round.health / SCALE,
      timeLeft: (phaseDuration(round) - round.phaseTicks) * STEP,
      xpGained: round.xpGained,
      reason: round.reason,
      requiredDirection: requiredDirection(round),
      skillUses: skills.map((_, index) => index === TIE_SKILL
        ? Number(round.tieUsed || round.tieQueued) : (round.techniqueMask >> index) & 1),
      skillLevels: round.skillLevels.map((rank, index) =>
        (index === TIE_SKILL && !round.tieAvailable) || (index === FINISHER_SKILL && !round.finisherAvailable) ? 0 : rank),
      supportIndex: round.supportIndex,
      supportLevel: round.supportLevel,
      tieAvailable: round.phase === "fight" && round.tieAvailable && !round.tieUsed && !round.tieQueued,
      turnsCompleted: round.turnsCompleted,
      fishSurging: surge(round),
      fishStrength: strength(round),
      critical: round.critical,
    };
  }

  canCast(map: number, far: boolean): boolean {
    this.refreshEnergy();
    const location = maps[map];
    return Boolean(location && this.level >= location.level && !this.paused && !this.checkpointPending &&
      !active(this.state) && this.profile.energy >= CAST_ENERGY &&
      (!far || rods[this.profile.rodIndex].range >= location.farRange));
  }

  castDistance(map: number, far: boolean, timing: number): number {
    const location = maps[map];
    if (!location) return 0;
    const maximum = Math.min(85, location.startDistance + (far ? 12 : 0) + Math.min(18, rods[this.profile.rodIndex].range));
    const accuracy = Number.isNaN(timing) ? 0 : 1 - Math.min(1, Math.abs(timing - 0.5) * 2);
    return 6 + roundToEven((maximum - 6) * accuracy);
  }

  cast(map: number, far: boolean, timing: number): boolean {
    if (!this.canCast(map, far) || typeof timing !== "number") return false;
    const tutorial = map === 0 && !far && !this.profile.tutorialStarted;
    const fishIndex = map * 4 + (tutorial ? 0 : speciesOffset(far, isPerfectCast(timing), Math.floor(randomUnit(this.random) * 100)));
    const species = fish[fishIndex];
    const distance = this.castDistance(map, far, timing) * SCALE;
    const waitingTicks = tutorial ? 50 : Math.ceil((2 + randomUnit(this.random) * 3) * RATE);
    const rod = rods[this.profile.rodIndex];
    const level = this.profile.characterLevel;
    return this.commit(false, () => {
      if (this.profile.energy === MAX_ENERGY) this.profile.energyAnchorMs = this.profile.clockMs;
      this.profile.energy -= CAST_ENERGY;
      this.profile.tutorialStarted ||= tutorial;
      this.state = {
        sessionId: newRoundId(this.profile.clockMs),
        phase: "waiting",
        map,
        fishIndex,
        far,
        fishHp: species.hp,
        fishKg: species.kg,
        fishForce: species.force,
        awardXp: maps[map].xp,
        rodDamage: rod.damage,
        rodCriticalPercent: rod.criticalPercent,
        totalPull: 51 + 3 * (level - 1) + (level === MAX_CHARACTER_LEVEL ? 8 : 0) + rod.pull,
        criticalChance: level - 1,
        criticalRoll: Math.floor(randomUnit(this.random) * 200),
        critical: false,
        tieAvailable: level >= skills[TIE_SKILL].ranks[0].characterLevel,
        tieQueued: false,
        tieUsed: false,
        finisherAvailable: level >= skills[FINISHER_SKILL].ranks[0].characterLevel,
        skillLevels: [...this.profile.skillLevels],
        supportIndex: this.profile.supportIndex,
        supportLevel: this.profile.supportLevels[this.profile.supportIndex],
        waitingTicks,
        strikeTicks: tutorial ? 50 : 30,
        lifetimeTicks: 0,
        phaseTicks: 0,
        remainder: 0,
        tension: 20 * SCALE,
        distance,
        castDistance: distance,
        health: species.hp * SCALE,
        maximumTensionTicks: 0,
        turnsCompleted: 0,
        lastTurnWindow: -1,
        techniqueMask: 0,
        calmTicks: 0,
        xpGained: 0,
        reason: "",
      };
      return true;
    });
  }

  tick(deltaSeconds: number, hold: boolean): void {
    if (this.paused) return;
    this.refreshEnergy();
    if (this.checkpointPending) {
      if (this.monotonicNow() - this.lastSaveAttempt >= 1_000) this.save();
      return;
    }
    const round = this.state;
    if (!active(round) || !Number.isFinite(deltaSeconds) || deltaSeconds <= 0) return;

    const previousPhase = round.phase;
    const previousSecond = Math.floor(round.lifetimeTicks / RATE);
    round.remainder += Math.min(deltaSeconds, TOTAL_TICKS * STEP);
    while (round.remainder + 1e-9 >= STEP && active(round)) {
      round.remainder = Math.max(0, round.remainder - STEP);
      this.step(round, hold);
    }

    if (previousPhase !== round.phase ||
      (round.phase === "fight" && Math.floor(round.lifetimeTicks / RATE) !== previousSecond)) {
      this.checkpointPending = !this.save();
    }
  }

  strike(): boolean {
    const round = this.state;
    if (this.paused || round?.phase !== "strike") return false;
    return this.commit(false, () => {
      round.critical = round.criticalRoll < round.criticalChance;
      round.phase = "fight";
      round.phaseTicks = 0;
      return true;
    });
  }

  direction(direction: -1 | 1): boolean {
    const round = this.state;
    if (this.paused || !round || (direction !== -1 && direction !== 1)) return false;
    const expected = requiredDirection(round);
    if (expected === 0) return false;
    return this.commit(false, () => {
      round.lastTurnWindow = Math.floor(round.phaseTicks / 60);
      if (direction !== expected) {
        round.tension = Math.min(LIMIT, round.tension + 8 * SCALE);
        return false;
      }

      round.turnsCompleted++;
      this.reduceHealth(round, Math.floor(round.fishHp * SCALE / 12));
      round.tension = Math.max(0, round.tension - 10 * SCALE);
      this.landFish(round);
      return true;
    });
  }

  skill(index: number): boolean {
    const round = this.state;
    if (this.paused || round?.phase !== "fight" || !validIndex(index, skills.length)) return false;
    const { power, tensionRelief = 0 } = skills[index].ranks[round.skillLevels[index] - 1];
    if (index === TIE_SKILL) {
      if (!round.tieAvailable || round.tieUsed || round.tieQueued) return false;
      return this.commit(false, () => {
        round.tieQueued = true;
        return true;
      });
    }

    if ((index === FINISHER_SKILL && !round.finisherAvailable) || (round.techniqueMask & (1 << index)) !== 0) return false;
    return this.commit(false, () => {
      round.techniqueMask |= 1 << index;
      if (index === 0) this.reduceHealth(round, Math.floor(round.fishHp * SCALE * power / 10_000));
      else if (index === 1) round.calmTicks = power;
      else if (index === FINISHER_SKILL) {
        this.reduceHealth(round, Math.ceil(round.health * power / 100));
        round.tension = Math.max(0, round.tension - tensionRelief * SCALE);
      } else round.tension = Math.max(0, round.tension - power * SCALE);
      this.landFish(round);
      return true;
    });
  }

  retrieve(): boolean {
    const round = this.state;
    if (this.paused || (round?.phase !== "waiting" && round?.phase !== "strike")) return false;
    return this.commit(false, () => {
      this.finish(round, "lost", "Đã thu cần.");
      return true;
    });
  }

  abandon(): boolean {
    const round = this.state;
    if (!active(round)) return false;
    return this.commit(false, () => {
      this.finish(round, "lost", "Đã bỏ lượt.");
      return true;
    });
  }

  clearRound(): boolean {
    if (!this.state || active(this.state)) return false;
    return this.commit(false, () => {
      this.state = null;
      return true;
    });
  }

  sell(index: number, quantity: number): number {
    if (!validIndex(index, fish.length) || !integer(quantity, 1, this.profile.inventory[index])) return 0;
    const amount = fish[index].price * quantity;
    if (!this.canCredit(amount)) return 0;
    return this.commit(0, () => {
      this.profile.inventory[index] -= quantity;
      this.credit(amount);
      return amount;
    });
  }

  sellAll(): number {
    let amount = 0;
    for (let index = 0; index < fish.length; index++) {
      amount += fish[index].price * this.profile.inventory[index];
      if (!Number.isSafeInteger(amount)) return 0;
    }
    if (!this.canCredit(amount)) return 0;
    return this.commit(0, () => {
      this.profile.inventory.fill(0);
      this.credit(amount);
      return amount;
    });
  }

  buyRod(index: number): boolean {
    const rod = rods[index];
    if (!rod || this.profile.ownedRods[index] || this.level < rod.level || this.profile.coins < rod.price) return false;
    return this.commit(false, () => {
      this.profile.coins -= rod.price;
      this.profile.ownedRods[index] = true;
      return true;
    });
  }

  equipRod(index: number): boolean {
    if (!validIndex(index, rods.length) || !this.profile.ownedRods[index]) return false;
    return this.commit(false, () => {
      this.profile.rodIndex = index;
      return true;
    });
  }

  upgrade(): boolean {
    const price = this.upgradePrice;
    if (price === 0 || this.profile.coins < price) return false;
    return this.commit(false, () => {
      this.profile.coins -= price;
      this.profile.characterLevel++;
      return true;
    });
  }

  skillInfo(index: number): UpgradeInfo {
    if (!validIndex(index, skills.length)) throw new RangeError("Kỹ năng không tồn tại.");
    return upgradeInfo(skills[index], this.profile.skillLevels[index], this.profile);
  }

  supportInfo(index: number): UpgradeInfo & { equipped: boolean } {
    if (!validIndex(index, supportKits.length)) throw new RangeError("Bộ hỗ trợ không tồn tại.");
    return {
      ...upgradeInfo(supportKits[index], this.profile.supportLevels[index], this.profile),
      equipped: this.profile.supportIndex === index,
    };
  }

  upgradeSkill(index: number): boolean {
    if (!validIndex(index, skills.length)) return false;
    return this.upgradeRank("skillLevels", skills, index);
  }

  upgradeSupport(index: number): boolean {
    if (!validIndex(index, supportKits.length)) return false;
    return this.upgradeRank("supportLevels", supportKits, index);
  }

  equipSupport(index: number): boolean {
    if (!validIndex(index, supportKits.length) || this.profile.characterLevel < supportKits[index].ranks[0].characterLevel)
      return false;
    return this.commit(false, () => {
      this.profile.supportIndex = index;
      return true;
    });
  }

  private upgradeRank(field: "skillLevels" | "supportLevels", catalog: readonly UpgradeDefinition[], index: number): boolean {
    const next = catalog[index].ranks[this.profile[field][index]];
    if (!next || this.profile.characterLevel < next.characterLevel || this.profile.coins < next.price) return false;
    return this.commit(false, () => {
      this.profile.coins -= next.price;
      this.profile[field][index]++;
      return true;
    });
  }

  checkIn(): boolean {
    const day = checkInDay(this.now());
    if (day <= this.profile.lastCheckInDay || !Number.isSafeInteger(this.profile.coins + CHECK_IN_COINS)) return false;
    return this.commit(false, () => {
      this.profile.coins += CHECK_IN_COINS;
      this.profile.lastCheckInDay = day;
      return true;
    });
  }

  previewUnityProfile(raw: string): UnityImportPreview {
    return previewUnityProfile(raw);
  }

  importUnityProfile(raw: string, confirmed = false): boolean {
    if (!confirmed) return false;
    const imported = previewUnityProfile(raw);
    const previousClockBase = this.clockBase;
    const previousMonotonicBase = this.monotonicBase;
    const saved = this.commit(false, () => {
      this.profile = imported.profile;
      this.state = null;
      this.startClock();
      return true;
    });
    if (!saved) {
      this.clockBase = previousClockBase;
      this.monotonicBase = previousMonotonicBase;
    }
    return saved;
  }

  pause(): void {
    this.refreshEnergy();
    this.paused = true;
    this.save();
  }

  resume(): void {
    if (!this.paused) return;
    this.paused = false;
    this.startClock();
  }

  save(): boolean {
    if (!this.storage) return true;
    this.refreshEnergy();
    this.lastSaveAttempt = this.monotonicNow();
    const encoded = JSON.stringify({ version: SCHEMA, profile: this.profile, round: this.state });
    if (encoded === this.lastSaved && !this.needsPrimaryRepair) {
      this.checkpointPending = false;
      this.saveError = "";
      return true;
    }

    try {
      if (this.storage.getItem(SAVE_KEY) !== this.observedPrimary) {
        this.saveError = "Hồ sơ đã đổi ở tab khác. Tải lại trang để tiếp tục.";
        return false;
      }
      this.storage.setItem(SAVE_KEY, encoded);
    } catch {
      this.saveError = "Chưa lưu được tiến trình. Kiểm tra bộ nhớ rồi thử lại.";
      return false;
    }

    if (this.lastSaved !== null) {
      try {
        this.storage.setItem(SAVE_KEY + ":backup", this.lastSaved);
      } catch {
        // Primary and checkpoint are already committed together. Backups are best effort.
      }
    }
    this.lastSaved = encoded;
    this.observedPrimary = encoded;
    this.needsPrimaryRepair = false;
    this.checkpointPending = false;
    this.saveError = "";
    return true;
  }

  private commit<Result>(onFailure: Result, action: () => Result): Result {
    if (this.checkpointPending && !this.save()) return onFailure;
    const previous = cloneProfile(this.profile);
    const previousRound = this.state === null ? null : { ...this.state };
    const result = action();
    if (this.save()) return result;
    this.profile = previous;
    this.state = previousRound;
    return onFailure;
  }

  private readSave(): SaveEnvelope | null {
    if (!this.storage) return null;
    try {
      const current = this.storage.getItem(SAVE_KEY);
      this.observedPrimary = current;
      const decoded = decodeSave(current);
      if (decoded) {
        this.lastSaved = current;
        return decoded;
      }

      const backup = this.storage.getItem(SAVE_KEY + ":backup");
      const recovered = decodeSave(backup);
      if (recovered) {
        this.lastSaved = backup;
        this.needsPrimaryRepair = true;
        this.recoveredBackup = true;
        return recovered;
      }

      if (current !== null) this.saveError = "Bản lưu không đọc được. Tiến trình mới đang được dùng.";
    } catch {
      this.saveError = "Không truy cập được dữ liệu đã lưu.";
    }
    return null;
  }

  private startClock(): void {
    this.clockBase = Math.max(this.profile.clockMs, this.now());
    this.monotonicBase = this.monotonicNow();
    this.refreshEnergy();
  }

  private refreshEnergy(): void {
    if (this.paused) return;
    const profile = this.profile;
    const elapsed = Math.max(0, this.monotonicNow() - this.monotonicBase);
    const now = Math.min(Number.MAX_SAFE_INTEGER, Math.trunc(this.clockBase + elapsed));
    profile.clockMs = Math.max(profile.clockMs, now);
    if (profile.energy === MAX_ENERGY) {
      profile.energyAnchorMs = 0;
      return;
    }
    if (profile.energyAnchorMs <= 0 || profile.energyAnchorMs > profile.clockMs) profile.energyAnchorMs = profile.clockMs;
    const recovered = Math.min(MAX_ENERGY - profile.energy, Math.floor((profile.clockMs - profile.energyAnchorMs) / ENERGY_PERIOD_MS));
    profile.energy += recovered;
    profile.energyAnchorMs = profile.energy === MAX_ENERGY ? 0 : profile.energyAnchorMs + recovered * ENERGY_PERIOD_MS;
  }

  private step(round: RoundState, hold: boolean): void {
    round.lifetimeTicks++;
    round.phaseTicks++;
    if (round.lifetimeTicks >= TOTAL_TICKS) {
      this.finish(round, "lost", "Lượt câu đã hết hạn.");
      return;
    }
    if (round.phase === "waiting") {
      if (round.phaseTicks >= round.waitingTicks) {
        round.phase = "strike";
        round.phaseTicks = 0;
      }
      return;
    }
    if (round.phase === "strike") {
      if (round.phaseTicks >= round.strikeTicks) this.finish(round, "lost", "Cá đã tuột mồi.");
      return;
    }
    if (round.phaseTicks >= FIGHT_TICKS) {
      this.finish(round, "lost", "Hết thời gian kéo cá.");
      return;
    }

    if (round.tieQueued) {
      round.tieQueued = false;
      round.tieUsed = true;
      const power = skills[TIE_SKILL].ranks[round.skillLevels[TIE_SKILL] - 1].power;
      round.tension = Math.max(0, round.tension - power * SCALE);
    }

    const force = strength(round);
    if (round.calmTicks > 0) round.calmTicks--;
    if (hold) {
      const damagePercent = round.critical ? round.rodCriticalPercent : 100;
      const baseDamage = Math.floor(round.rodDamage * 2 * damagePercent / RATE);
      const leverage = between(100 + Math.floor(round.totalPull / 3) - force * 3, 65, 135);
      const travel = 100 + Math.floor(round.castDistance / SCALE);
      let damage = Math.floor(baseDamage * leverage / travel);
      if (requiredDirection(round) !== 0) damage = Math.floor(damage / 2);
      const supportPower = supportKits[round.supportIndex].ranks[round.supportLevel - 1].power;
      if (round.supportIndex === 1) damage = Math.floor(damage * (100 + supportPower) / 100);
      this.reduceHealth(round, damage);
      let tensionGain = (12 + force) * SCALE / RATE;
      if (round.supportIndex === 2) tensionGain = Math.floor(tensionGain * (100 - supportPower) / 100);
      round.tension = Math.min(LIMIT, round.tension + tensionGain);
    } else {
      round.tension = Math.max(0, round.tension - 30 * SCALE / RATE);
    }

    round.maximumTensionTicks = round.tension === LIMIT ? round.maximumTensionTicks + 1 : 0;
    if (round.maximumTensionTicks >= RATE) this.finish(round, "lost", "Dây câu bị đứt.");
    else this.landFish(round);
  }

  private reduceHealth(round: RoundState, damage: number): void {
    round.health = Math.max(0, round.health - damage);
    round.distance = Math.ceil(round.castDistance * round.health / (round.fishHp * SCALE));
  }

  private landFish(round: RoundState): void {
    if (round.health > 0) return;
    const profile = this.profile;
    if (profile.inventory[round.fishIndex] === MAX_COUNT || !Number.isSafeInteger(profile.totalKg + round.fishKg)) {
      this.finish(round, "lost", "Kho cá đã đạt giới hạn.");
      return;
    }

    const previousLevel = this.level;
    profile.inventory[round.fishIndex]++;
    profile.seenFish[round.fishIndex] = true;
    profile.totalKg += round.fishKg;
    const newXp = Math.min(levelThreshold(MAX_LEVEL), profile.xp + round.awardXp);
    round.xpGained = newXp - profile.xp;
    profile.xp = newXp;
    const levels = this.level - previousLevel;
    if (levels > 0) {
      this.refreshEnergy();
      profile.energy = Math.min(MAX_ENERGY, profile.energy + levels * ENERGY_PER_LEVEL);
      if (profile.energy === MAX_ENERGY) profile.energyAnchorMs = 0;
    }
    this.finish(round, "won", "");
  }

  private finish(round: RoundState, phase: "won" | "lost", reason: string): void {
    round.phase = phase;
    round.phaseTicks = 0;
    round.remainder = 0;
    round.tieQueued = false;
    round.reason = reason;
  }

  private canCredit(amount: number): boolean {
    return Number.isSafeInteger(amount) && amount > 0 &&
      Number.isSafeInteger(this.profile.coins + amount) && Number.isSafeInteger(this.profile.totalEarned + amount);
  }

  private credit(amount: number): void {
    this.profile.coins += amount;
    this.profile.totalEarned += amount;
  }
}
