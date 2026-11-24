using System;
using System.Diagnostics;

namespace VanCan
{
    [Serializable]
    public sealed class PlayerState
    {
        public int Xp;
        public int Energy = FishingRules.MaxEnergy;
        public int RodIndex;
        public int CharacterLevel = 1;
        public long Coins;
        public long TotalKg;
        public long TotalEarned;
        public int[] Inventory = new int[24];
        public bool[] OwnedRods = { true, false, false, false, false, false };
        public bool[] SeenFish = new bool[24];
        public bool TutorialStarted;
        public long EnergyUpdatedUtcTicks;
        public long EnergyClockUtcTicks;
        public string LatestSessionId = "";
        public bool LatestSessionSettled;

        [NonSerialized] internal FishingRound ActiveRound;
        [NonSerialized] internal bool EnergyClockRunning;
        [NonSerialized] internal bool EnergyClockPaused;
        [NonSerialized] internal long EnergyClockStartTimestamp;
        [NonSerialized] internal long EnergyClockStartUtcTicks;

        public void Normalize()
        {
            Xp = Math.Max(0, Math.Min(Xp, FishingRules.ThresholdForLevel(FishingRules.MaxLevel)));
            Energy = Math.Max(0, Math.Min(Energy, FishingRules.MaxEnergy));
            CharacterLevel = Math.Max(1, Math.Min(CharacterLevel, FishingRules.MaxCharacterLevel));
            Coins = Math.Max(0, Coins);
            TotalKg = Math.Max(0, TotalKg);
            TotalEarned = Math.Max(0, TotalEarned);

            Resize(ref Inventory, FishingRules.Fish.Length);
            Resize(ref SeenFish, FishingRules.Fish.Length);
            Resize(ref OwnedRods, FishingRules.Rods.Length);

            OwnedRods[0] = true;
            if (RodIndex < 0 || RodIndex >= OwnedRods.Length || !OwnedRods[RodIndex])
                RodIndex = 0;

            for (int index = 0; index < Inventory.Length; index++)
            {
                Inventory[index] = Math.Max(0, Inventory[index]);
                SeenFish[index] |= Inventory[index] > 0;
            }
        }

        private static void Resize<T>(ref T[] values, int length)
        {
            if (values == null || values.Length != length)
                Array.Resize(ref values, length);
        }
    }

    public sealed class FishingMap
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int Level;
        public readonly int Xp;
        public readonly int FarRange;
        public readonly string Description;
        internal readonly int StartingDistance;

        internal FishingMap(string id, string name, int level, int xp, int farRange, int startingDistance, string description)
        {
            Id = id;
            Name = name;
            Level = level;
            Xp = xp;
            FarRange = farRange;
            StartingDistance = startingDistance;
            Description = description;
        }
    }

    public sealed class FishingRod
    {
        public readonly string Name;
        public readonly long Price;
        public readonly int Level;
        public readonly int Damage;
        public readonly int Pull;
        public readonly int Range;
        public double CriticalMultiplier => CriticalPercent / 100.0;
        internal readonly int CriticalPercent;

        internal FishingRod(string name, long price, int level, int damage, int pull, int range, int criticalPercent)
        {
            Name = name;
            Price = price;
            Level = level;
            Damage = damage;
            Pull = pull;
            Range = range;
            CriticalPercent = criticalPercent;
        }
    }

    public sealed class FishDef
    {
        public readonly string Name;
        public readonly int Kg;
        public readonly long Price;
        public readonly int Hp;
        public readonly int Force;

        internal FishDef(string name, int kg, long price, int hp, int force)
        {
            Name = name;
            Kg = kg;
            Price = price;
            Hp = hp;
            Force = force;
        }
    }

    public static class FishingRules
    {
        public const int MaxEnergy = 102;
        public const int EnergyPerCast = 6;
        public const int EnergyRechargeSeconds = 180;
        public const int MaxLevel = 30;
        public const int MaxCharacterLevel = 15;
        private const int EnergyPerLevel = 24;
        private const int FishPerMap = 4;
        private const long TicksPerEnergy = TimeSpan.TicksPerSecond * EnergyRechargeSeconds;

        public static readonly FishingMap[] Maps =
        {
            new FishingMap("M01", "Ao Yên Bình", 1, 30, 4, 55, "Bờ cỏ và nước lặng, thích hợp tập giật và nhả cần."),
            new FishingMap("M02", "Bờ Sông Xanh", 5, 75, 5, 58, "Dòng sông tăng lực theo nhịp đều."),
            new FishingMap("M03", "Bờ Biển Sa Mạc", 10, 120, 7, 62, "Sóng ven vịnh báo hiệu những cú giật ngắn."),
            new FishingMap("M04", "Đập Thượng Lưu", 15, 160, 9, 66, "Dòng nước mạnh theo chu kỳ qua cửa đập."),
            new FishingMap("M05", "Hồ Mùa Thu", 20, 200, 12, 70, "Cá kéo mạnh đầu nhịp rồi chùng ở cuối nhịp."),
            new FishingMap("M06", "Hồ Bình Minh", 25, 250, 15, 74, "Cá đổi cách kéo khi sức còn 70% và 35%.")
        };

        public static readonly FishingRod[] Rods =
        {
            new FishingRod("Cần Tre", 0, 1, 25, 25, 3, 150),
            new FishingRod("Cần Sông", 80000, 5, 50, 50, 5, 155),
            new FishingRod("Cần Thủy Triều", 260000, 10, 75, 75, 7, 160),
            new FishingRod("Cần Thượng Lưu", 550000, 15, 100, 100, 9, 165),
            new FishingRod("Cần Lá Phong", 900000, 20, 125, 125, 12, 170),
            new FishingRod("Cần Bình Minh", 1600000, 25, 150, 150, 15, 175)
        };

        public static readonly FishDef[] Fish =
        {
            new FishDef("Chép Bờ Cỏ", 8, 16000, 50, 4),
            new FishDef("Rô Đốm Bạc", 12, 18000, 60, 5),
            new FishDef("Trắm Vây Ngọc", 18, 22000, 68, 6),
            new FishDef("Trê Mắt Vàng", 25, 27000, 72, 8),
            new FishDef("Mè Dòng Xanh", 58, 42000, 68, 5),
            new FishDef("Chép Lam", 84, 48000, 90, 6),
            new FishDef("Ngạnh Vân Sông", 120, 58000, 100, 7),
            new FishDef("Trắm Vảy Đồng", 180, 70000, 112, 9),
            new FishDef("Kim Cát", 180, 85000, 95, 6),
            new FishDef("Nục Vây Lam", 300, 95000, 125, 7),
            new FishDef("Mú Vảy San Hô", 620, 118000, 142, 8),
            new FishDef("Đuối Đốm Hổ Phách", 980, 145000, 155, 10),
            new FishDef("Lăng Dòng Xiết", 640, 145000, 128, 8),
            new FishDef("Tầm Vân Đá", 1800, 160000, 170, 9),
            new FishDef("Trắm Giáp Xám", 5200, 195000, 190, 10),
            new FishDef("Kình Đập Cổ", 10000, 240000, 215, 12),
            new FishDef("Koi Lá Phong", 5400, 245000, 165, 10),
            new FishDef("Chép Vảy Hổ Phách", 11800, 265000, 220, 11),
            new FishDef("Hồng Vĩ Sương Thu", 22000, 320000, 245, 12),
            new FishDef("Lân Hồ Thu", 50000, 390000, 270, 14),
            new FishDef("Vược Sương Mai", 48000, 390000, 205, 12),
            new FishDef("Long Ngư Rạng Đông", 82000, 425000, 280, 13),
            new FishDef("Lam Kình Ánh Ngọc", 130000, 520000, 305, 14),
            new FishDef("Huyền Lân Thái Dương", 230000, 680000, 340, 16)
        };

        public static int ThresholdForLevel(int level)
        {
            level = Math.Max(1, Math.Min(level, MaxLevel));
            return 15 * (level - 1) * (level + 4);
        }

        public static int LevelForXp(int xp)
        {
            int level = 1;
            while (level < MaxLevel && xp >= ThresholdForLevel(level + 1))
                level++;

            return level;
        }

        public static void RefreshEnergy(PlayerState player)
        {
            if (player == null || player.EnergyClockPaused)
                return;

            if (!player.EnergyClockRunning)
            {
                ResumeEnergyClock(player);
                return;
            }

            long elapsed = Math.Max(0, Stopwatch.GetTimestamp() - player.EnergyClockStartTimestamp);
            double elapsedUtcTicks = elapsed * (TimeSpan.TicksPerSecond / (double)Stopwatch.Frequency);
            long maxElapsed = DateTime.MaxValue.Ticks - player.EnergyClockStartUtcTicks;
            long elapsedTicks = elapsedUtcTicks >= maxElapsed ? maxElapsed : (long)elapsedUtcTicks;
            RefreshEnergyAt(player, player.EnergyClockStartUtcTicks + elapsedTicks);
        }

        public static void ResumeEnergyClock(PlayerState player)
        {
            if (player == null || player.EnergyClockRunning)
                return;

            long lastUtc = Math.Min(player.EnergyClockUtcTicks, DateTime.MaxValue.Ticks);
            player.EnergyClockStartUtcTicks = Math.Max(lastUtc, DateTime.UtcNow.Ticks);
            player.EnergyClockStartTimestamp = Stopwatch.GetTimestamp();
            player.EnergyClockRunning = true;
            player.EnergyClockPaused = false;
            RefreshEnergyAt(player, player.EnergyClockStartUtcTicks);
        }

        public static void PauseEnergyClock(PlayerState player)
        {
            if (player == null)
                return;

            RefreshEnergy(player);
            player.EnergyClockRunning = false;
            player.EnergyClockPaused = true;
        }

        private static void RefreshEnergyAt(PlayerState player, long now)
        {
            player.EnergyClockUtcTicks = now;
            player.Energy = Math.Max(0, Math.Min(player.Energy, MaxEnergy));
            if (player.Energy == MaxEnergy)
            {
                player.EnergyUpdatedUtcTicks = 0;
                return;
            }

            if (player.EnergyUpdatedUtcTicks <= 0 || player.EnergyUpdatedUtcTicks > now)
                player.EnergyUpdatedUtcTicks = now;

            int recovered = (int)Math.Min(MaxEnergy - player.Energy, (now - player.EnergyUpdatedUtcTicks) / TicksPerEnergy);
            player.Energy += recovered;
            player.EnergyUpdatedUtcTicks = player.Energy == MaxEnergy
                ? 0
                : player.EnergyUpdatedUtcTicks + recovered * TicksPerEnergy;
        }

        public static bool IsUnlocked(PlayerState player, int mapIndex)
        {
            return player != null && mapIndex >= 0 && mapIndex < Maps.Length &&
                LevelForXp(player.Xp) >= Maps[mapIndex].Level;
        }

        public static bool CanCast(PlayerState player, int mapIndex, bool far)
        {
            if (!IsUnlocked(player, mapIndex) || player.ActiveRound != null ||
                (!string.IsNullOrEmpty(player.LatestSessionId) && !player.LatestSessionSettled))
                return false;

            player.Normalize();
            RefreshEnergy(player);
            return player.Energy >= EnergyPerCast && (!far || Rods[player.RodIndex].Range >= Maps[mapIndex].FarRange);
        }

        public static FishingRound Start(PlayerState player, int mapIndex, bool far, Random random)
        {
            if (random == null || !CanCast(player, mapIndex, far))
                return null;

            bool tutorial = mapIndex == 0 && !far && !player.TutorialStarted;
            int fishIndex = mapIndex * FishPerMap + (tutorial ? 0 : DrawFishOffset(far, random));
            double waitingTime = tutorial ? 2.5 : 2 + random.NextDouble() * 3;
            var round = new FishingRound(player, mapIndex, fishIndex, far, waitingTime, tutorial, random);

            if (player.Energy == MaxEnergy)
                player.EnergyUpdatedUtcTicks = player.EnergyClockUtcTicks;
            player.Energy -= EnergyPerCast;
            player.TutorialStarted |= tutorial;
            player.LatestSessionId = round.SessionId;
            player.LatestSessionSettled = false;
            player.ActiveRound = round;
            return round;
        }

        private static int DrawFishOffset(bool far, Random random)
        {
            int draw = random.Next(100);
            if (far)
                return draw < 30 ? 1 : draw < 75 ? 2 : 3;

            return draw < 50 ? 0 : draw < 85 ? 1 : 2;
        }

        public static bool BuyOrEquipRod(PlayerState player, int rodIndex)
        {
            if (player == null || rodIndex < 0 || rodIndex >= Rods.Length)
                return false;

            player.Normalize();
            FishingRod rod = Rods[rodIndex];
            if (!player.OwnedRods[rodIndex])
            {
                if (LevelForXp(player.Xp) < rod.Level || player.Coins < rod.Price)
                    return false;

                player.Coins -= rod.Price;
                player.OwnedRods[rodIndex] = true;
            }

            player.RodIndex = rodIndex;
            return true;
        }

        public static long CharacterUpgradePrice(int level)
        {
            return level >= 1 && level < MaxCharacterLevel ? 15000L * level * level : 0;
        }

        public static bool UpgradeCharacter(PlayerState player)
        {
            if (player == null)
                return false;

            player.Normalize();
            long price = CharacterUpgradePrice(player.CharacterLevel);
            if (price == 0 || player.Coins < price)
                return false;

            player.Coins -= price;
            player.CharacterLevel++;
            return true;
        }

        public static long Sell(PlayerState player, int fishIndex, int quantity)
        {
            if (player == null || fishIndex < 0 || fishIndex >= Fish.Length || quantity <= 0)
                return 0;

            player.Normalize();
            if (player.Inventory[fishIndex] < quantity)
                return 0;

            long amount = Fish[fishIndex].Price * quantity;
            if (!CanCreditSale(player, amount))
                return 0;

            player.Inventory[fishIndex] -= quantity;
            CreditSale(player, amount);
            return amount;
        }

        public static long SellAll(PlayerState player)
        {
            if (player == null)
                return 0;

            player.Normalize();
            long amount = 0;
            for (int index = 0; index < Fish.Length; index++)
                amount += Fish[index].Price * player.Inventory[index];

            if (amount == 0 || !CanCreditSale(player, amount))
                return 0;

            Array.Clear(player.Inventory, 0, player.Inventory.Length);
            CreditSale(player, amount);
            return amount;
        }

        private static bool CanCreditSale(PlayerState player, long amount)
        {
            return long.MaxValue - amount >= player.Coins && long.MaxValue - amount >= player.TotalEarned;
        }

        private static void CreditSale(PlayerState player, long amount)
        {
            player.Coins += amount;
            player.TotalEarned += amount;
        }

        internal static bool TryAwardCatch(PlayerState player, int fishIndex, FishDef fish, int awardXp, out int xpGained)
        {
            xpGained = 0;
            player.Normalize();
            if (player.Inventory[fishIndex] == int.MaxValue || player.TotalKg > long.MaxValue - fish.Kg)
                return false;

            int previousLevel = LevelForXp(player.Xp);
            int xp = Math.Min(ThresholdForLevel(MaxLevel), player.Xp + awardXp);

            player.Inventory[fishIndex]++;
            player.SeenFish[fishIndex] = true;
            player.TotalKg += fish.Kg;
            xpGained = xp - player.Xp;
            player.Xp = xp;

            int levelGain = LevelForXp(xp) - previousLevel;
            if (levelGain > 0)
            {
                RefreshEnergy(player);
                player.Energy = Math.Min(MaxEnergy, player.Energy + levelGain * EnergyPerLevel);
                if (player.Energy == MaxEnergy)
                    player.EnergyUpdatedUtcTicks = 0;
            }

            return true;
        }
    }

    public enum RoundPhase
    {
        Waiting,
        Strike,
        Fight,
        Won,
        Lost
    }

    [Serializable]
    public sealed class FishingRoundCheckpoint
    {
        public int Version;
        public string SessionId;
        public int MapIndex;
        public int FishIndex;
        public bool FarCast;
        public int AwardXp;
        public string FishName;
        public int FishKg;
        public long FishPrice;
        public int FishHp;
        public int FishForce;
        public int RodDamage;
        public int RodCriticalPercent;
        public int Pull;
        public int CriticalChanceUnits;
        public int CriticalRoll;
        public bool HasSkill;
        public int WaitingTicks;
        public int StrikeTicks;
        public RoundPhase Phase;
        public double Remainder;
        public int LifetimeTicks;
        public int PhaseTicks;
        public int Tension;
        public int Distance;
        public int Health;
        public int TicksAtMaximumTension;
        public bool SkillQueued;
        public bool SkillUsed;
        public bool Critical;
        public string Reason;
        public int XpGained;
    }

    public sealed class FishingRound
    {
        private const int CheckpointVersion = 1;
        private const int TicksPerSecond = 20;
        private const double SecondsPerTick = 1.0 / TicksPerSecond;
        private const int Scale = 1000;
        private const int Limit = 100 * Scale;
        private const int FightTicks = 40 * TicksPerSecond;
        private const int MaximumTicks = 60 * TicksPerSecond;

        private readonly PlayerState player;
        private readonly int awardXp;
        private readonly int rodDamage;
        private readonly int rodCriticalPercent;
        private readonly int pull;
        private readonly int criticalChanceUnits;
        private readonly int criticalRoll;
        private readonly bool hasSkill;
        private readonly int waitingTicks;
        private readonly int strikeTicks;

        private double remainder;
        private int lifetimeTicks;
        private int phaseTicks;
        private int tension;
        private int distance;
        private int health;
        private int ticksAtMaximumTension;
        private bool skillQueued;
        private bool skillUsed;

        public RoundPhase Phase { get; private set; }
        public FishDef Fish { get; }
        public string SessionId { get; }
        public bool FarCast { get; }
        public int MapIndex { get; }
        public int FishIndex { get; }
        public double Tension => tension / (double)Scale;
        public double Distance => distance / (double)Scale;
        public double Health => health / (double)Scale;
        public string Reason { get; private set; } = "";
        public int XpGained { get; private set; }
        public bool Critical { get; private set; }
        public bool SkillAvailable => IsActive && hasSkill && !skillQueued && !skillUsed && Phase == RoundPhase.Fight;
        public bool IsFinished => Phase == RoundPhase.Won || Phase == RoundPhase.Lost;
        private bool IsActive => ReferenceEquals(player.ActiveRound, this);

        public double TimeLeft
        {
            get
            {
                switch (Phase)
                {
                    case RoundPhase.Waiting:
                        return (waitingTicks - phaseTicks) * SecondsPerTick;
                    case RoundPhase.Strike:
                        return (strikeTicks - phaseTicks) * SecondsPerTick;
                    case RoundPhase.Fight:
                        return (FightTicks - phaseTicks) * SecondsPerTick;
                    default:
                        return 0;
                }
            }
        }

        internal FishingRound(PlayerState player, int mapIndex, int fishIndex, bool far, double waitingTime, bool tutorial, Random random)
        {
            this.player = player;
            FishingRod rod = FishingRules.Rods[player.RodIndex];
            FishingMap map = FishingRules.Maps[mapIndex];
            int level = player.CharacterLevel;
            awardXp = map.Xp;
            rodDamage = rod.Damage;
            rodCriticalPercent = rod.CriticalPercent;
            pull = 51 + 3 * (level - 1) + (level == FishingRules.MaxCharacterLevel ? 8 : 0) + rod.Pull;
            criticalChanceUnits = level - 1;
            // Save a draw that is only applied on a valid strike, so reload never rerolls.
            criticalRoll = random.Next(200);
            hasSkill = level >= 7;
            waitingTicks = (int)Math.Ceiling(waitingTime * TicksPerSecond);
            strikeTicks = tutorial ? 50 : 30;

            SessionId = Guid.NewGuid().ToString("N");
            FarCast = far;
            MapIndex = mapIndex;
            FishIndex = fishIndex;
            Fish = FishingRules.Fish[fishIndex];
            Phase = RoundPhase.Waiting;
            tension = 20 * Scale;
            distance = (map.StartingDistance + (far ? 12 : 0)) * Scale;
            health = Fish.Hp * Scale;
        }

        private FishingRound(PlayerState player, FishingRoundCheckpoint saved)
        {
            this.player = player;
            SessionId = saved.SessionId;
            MapIndex = saved.MapIndex;
            FishIndex = saved.FishIndex;
            FarCast = saved.FarCast;
            Fish = new FishDef(saved.FishName, saved.FishKg, saved.FishPrice, saved.FishHp, saved.FishForce);
            awardXp = saved.AwardXp;
            rodDamage = saved.RodDamage;
            rodCriticalPercent = saved.RodCriticalPercent;
            pull = saved.Pull;
            criticalChanceUnits = saved.CriticalChanceUnits;
            criticalRoll = saved.CriticalRoll;
            hasSkill = saved.HasSkill;
            waitingTicks = saved.WaitingTicks;
            strikeTicks = saved.StrikeTicks;

            Phase = saved.Phase;
            remainder = saved.Remainder;
            lifetimeTicks = saved.LifetimeTicks;
            phaseTicks = saved.PhaseTicks;
            tension = saved.Tension;
            distance = saved.Distance;
            health = saved.Health;
            ticksAtMaximumTension = saved.TicksAtMaximumTension;
            skillQueued = saved.SkillQueued;
            skillUsed = saved.SkillUsed;
            Critical = saved.Critical;
            Reason = saved.Reason;
            XpGained = saved.XpGained;
        }

        public FishingRoundCheckpoint CreateCheckpoint()
        {
            return new FishingRoundCheckpoint
            {
                Version = CheckpointVersion,
                SessionId = SessionId,
                MapIndex = MapIndex,
                FishIndex = FishIndex,
                FarCast = FarCast,
                AwardXp = awardXp,
                FishName = Fish.Name,
                FishKg = Fish.Kg,
                FishPrice = Fish.Price,
                FishHp = Fish.Hp,
                FishForce = Fish.Force,
                RodDamage = rodDamage,
                RodCriticalPercent = rodCriticalPercent,
                Pull = pull,
                CriticalChanceUnits = criticalChanceUnits,
                CriticalRoll = criticalRoll,
                HasSkill = hasSkill,
                WaitingTicks = waitingTicks,
                StrikeTicks = strikeTicks,
                Phase = Phase,
                Remainder = remainder,
                LifetimeTicks = lifetimeTicks,
                PhaseTicks = phaseTicks,
                Tension = tension,
                Distance = distance,
                Health = health,
                TicksAtMaximumTension = ticksAtMaximumTension,
                SkillQueued = skillQueued,
                SkillUsed = skillUsed,
                Critical = Critical,
                Reason = Reason,
                XpGained = XpGained
            };
        }

        public static FishingRound Restore(PlayerState player, FishingRoundCheckpoint checkpoint)
        {
            if (player == null || checkpoint == null || !IsValidCheckpoint(player, checkpoint))
                throw new ArgumentException("Dữ liệu lượt câu đã lưu không hợp lệ.", nameof(checkpoint));

            var round = new FishingRound(player, checkpoint);
            player.ActiveRound = round.IsFinished ? null : round;
            return round;
        }

        private static bool IsValidCheckpoint(PlayerState player, FishingRoundCheckpoint saved)
        {
            if (saved.Version != CheckpointVersion || !Guid.TryParseExact(saved.SessionId, "N", out _) ||
                !string.Equals(saved.SessionId, player.LatestSessionId, StringComparison.Ordinal) ||
                saved.MapIndex < 0 || saved.MapIndex >= FishingRules.Maps.Length ||
                saved.FishIndex < 0 || saved.FishIndex >= FishingRules.Fish.Length ||
                (player.ActiveRound != null && player.ActiveRound.SessionId != saved.SessionId))
                return false;

            if (string.IsNullOrWhiteSpace(saved.FishName) || saved.FishKg <= 0 || saved.FishPrice < 0 ||
                saved.FishHp <= 0 || saved.FishHp > int.MaxValue / (100 * Scale) ||
                saved.FishForce <= 0 || saved.FishForce > 100 || saved.AwardXp <= 0 ||
                saved.AwardXp > FishingRules.ThresholdForLevel(FishingRules.MaxLevel) ||
                saved.RodCriticalPercent < 100 || saved.RodCriticalPercent > 1000 ||
                saved.RodDamage <= 0 || saved.RodDamage > int.MaxValue / (2 * saved.RodCriticalPercent) ||
                saved.Pull <= 0 || saved.Pull > 100000 ||
                saved.CriticalChanceUnits < 0 || saved.CriticalChanceUnits >= 200 ||
                saved.CriticalRoll < 0 || saved.CriticalRoll >= 200)
                return false;

            if (saved.WaitingTicks < 40 || saved.WaitingTicks > 100 ||
                (saved.StrikeTicks != 30 && saved.StrikeTicks != 50) ||
                saved.LifetimeTicks < 0 || saved.LifetimeTicks > MaximumTicks ||
                saved.PhaseTicks < 0 || saved.PhaseTicks > saved.LifetimeTicks ||
                !(saved.Remainder >= 0 && saved.Remainder < SecondsPerTick) ||
                saved.Tension < 0 || saved.Tension > Limit || saved.Distance < 0 || saved.Distance > Limit ||
                saved.Health < 0 || saved.Health > saved.FishHp * Scale ||
                saved.TicksAtMaximumTension < 0 || saved.TicksAtMaximumTension > TicksPerSecond ||
                saved.Reason == null || saved.XpGained < 0 || saved.XpGained > saved.AwardXp ||
                (saved.SkillQueued && (saved.SkillUsed || saved.Phase != RoundPhase.Fight)) ||
                (!saved.HasSkill && (saved.SkillQueued || saved.SkillUsed)))
                return false;

            bool isSettled = saved.Phase == RoundPhase.Won || saved.Phase == RoundPhase.Lost;
            if (isSettled != player.LatestSessionSettled || (saved.Phase != RoundPhase.Won && saved.XpGained != 0))
                return false;

            switch (saved.Phase)
            {
                case RoundPhase.Waiting:
                    return saved.LifetimeTicks == saved.PhaseTicks && saved.PhaseTicks < saved.WaitingTicks &&
                        !saved.Critical && !saved.SkillUsed && saved.Reason.Length == 0;
                case RoundPhase.Strike:
                    return saved.LifetimeTicks == saved.WaitingTicks + saved.PhaseTicks &&
                        saved.PhaseTicks < saved.StrikeTicks && !saved.Critical && !saved.SkillUsed &&
                        saved.Reason.Length == 0;
                case RoundPhase.Fight:
                    int strikeElapsed = saved.LifetimeTicks - saved.WaitingTicks - saved.PhaseTicks;
                    return strikeElapsed >= 0 && strikeElapsed < saved.StrikeTicks &&
                        saved.PhaseTicks < FightTicks && saved.LifetimeTicks < MaximumTicks &&
                        saved.TicksAtMaximumTension < TicksPerSecond && saved.Reason.Length == 0 &&
                        saved.Critical == (saved.CriticalRoll < saved.CriticalChanceUnits);
                case RoundPhase.Won:
                    return saved.PhaseTicks == 0 && saved.Health == 0 && saved.Distance == 0 &&
                        saved.Reason.Length == 0 && saved.Critical == (saved.CriticalRoll < saved.CriticalChanceUnits);
                case RoundPhase.Lost:
                    return saved.PhaseTicks == 0 && saved.Reason.Length > 0;
                default:
                    return false;
            }
        }

        public void Tick(double delta, bool hold)
        {
            if (!IsActive || IsFinished || delta <= 0 || double.IsNaN(delta) || double.IsInfinity(delta))
                return;

            remainder += Math.Min(delta, MaximumTicks * SecondsPerTick);
            while (remainder + 1e-9 >= SecondsPerTick && !IsFinished)
            {
                remainder = Math.Max(0, remainder - SecondsPerTick);
                Step(hold);
            }
        }

        public void Strike()
        {
            if (!IsActive || Phase != RoundPhase.Strike)
                return;

            // Each character level after level 1 adds half a percentage point.
            Critical = criticalRoll < criticalChanceUnits;
            SetPhase(RoundPhase.Fight);
        }

        public void UseSkill()
        {
            if (SkillAvailable)
                skillQueued = true;
        }

        public void Abandon()
        {
            if (IsActive && !IsFinished)
                Finish(RoundPhase.Lost, "Đã bỏ lượt.");
        }

        private void Step(bool hold)
        {
            lifetimeTicks++;
            phaseTicks++;
            if (lifetimeTicks >= MaximumTicks)
            {
                Finish(RoundPhase.Lost, "Lượt câu đã hết hạn.");
                return;
            }

            switch (Phase)
            {
                case RoundPhase.Waiting:
                    if (phaseTicks >= waitingTicks)
                        SetPhase(RoundPhase.Strike);
                    break;
                case RoundPhase.Strike:
                    if (phaseTicks >= strikeTicks)
                        Finish(RoundPhase.Lost, "Cá đã tuột mồi.");
                    break;
                case RoundPhase.Fight:
                    if (phaseTicks >= FightTicks)
                        Finish(RoundPhase.Lost, "Hết thời gian kéo cá.");
                    else
                        StepFight(hold);
                    break;
            }
        }

        private void StepFight(bool hold)
        {
            if (skillQueued)
            {
                tension = Math.Max(0, tension - 30 * Scale);
                skillQueued = false;
                skillUsed = true;
            }

            if (hold)
            {
                int force = EffectiveForce();
                int distancePerSecond = Math.Max(2000, 9000 + 60 * pull - 600 * force);
                int damagePercent = Critical ? rodCriticalPercent : 100;
                int healthPerSecond = rodDamage * 2 * damagePercent;

                distance = Math.Max(0, distance - distancePerSecond / TicksPerSecond);
                health = Math.Max(0, health - healthPerSecond / TicksPerSecond);
                tension = Math.Min(Limit, tension + (12 + force) * Scale / TicksPerSecond);
            }
            else
            {
                tension = Math.Max(0, tension - 30 * Scale / TicksPerSecond);
                if (health > 0)
                    distance = Math.Min(Limit, distance + 2 * Scale / TicksPerSecond);
            }

            ticksAtMaximumTension = tension == Limit ? ticksAtMaximumTension + 1 : 0;
            if (ticksAtMaximumTension >= TicksPerSecond)
            {
                Finish(RoundPhase.Lost, "Dây câu bị đứt.");
                return;
            }

            if (distance == 0 && health == 0)
            {
                if (FishingRules.TryAwardCatch(player, FishIndex, Fish, awardXp, out int gained))
                {
                    XpGained = gained;
                    Finish(RoundPhase.Won, "");
                }
                else
                {
                    Finish(RoundPhase.Lost, "Kho cá đã đạt giới hạn.");
                }
            }
        }

        private int EffectiveForce()
        {
            int force = Fish.Force;
            int elapsedTicks = phaseTicks - 1;
            switch (MapIndex)
            {
                case 1:
                    return force + (elapsedTicks % 80 >= 60 ? 3 : 0);
                case 2:
                    return force + (elapsedTicks % 100 >= 90 ? 5 : 0);
                case 3:
                    return force + (elapsedTicks % 120 >= 90 ? 6 : 0);
                case 4:
                    int tickInCycle = elapsedTicks % 120;
                    return force + (tickInCycle < 40 ? 4 : tickInCycle >= 80 ? -2 : 0);
                case 5:
                    int scaledHealth = health * 100;
                    int startingHealth = Fish.Hp * Scale;
                    return force + (scaledHealth > 70 * startingHealth ? 0 : scaledHealth >= 35 * startingHealth ? 3 : 5);
                default:
                    return force;
            }
        }

        private void SetPhase(RoundPhase phase)
        {
            Phase = phase;
            phaseTicks = 0;
        }

        private void Finish(RoundPhase phase, string reason)
        {
            SetPhase(phase);
            Reason = reason;
            remainder = 0;
            skillQueued = false;
            if (IsActive)
            {
                player.LatestSessionSettled = true;
                player.ActiveRound = null;
            }
        }
    }
}
