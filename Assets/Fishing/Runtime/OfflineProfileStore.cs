using System;
using System.IO;
using UnityEngine;

namespace VanCan
{
    [Serializable]
    public sealed class OfflineProfile
    {
        public int SchemaVersion = OfflineProfileStore.CurrentSchema;
        public string ProfileId;
        public long SavedUtcTicks;
        public PlayerState Player;
        public FishingRoundCheckpoint Round;
        public bool ResultSeen;
    }

    public sealed class OfflineProfileStore
    {
        public const int CurrentSchema = 1;
        private const int LegacyRodSlots = 6;
        private readonly AtomicSaveFile file;
        private string profileId;

        public OfflineProfileStore(string path)
        {
            file = new AtomicSaveFile(path);
        }

        public OfflineProfile Load()
        {
            OfflineProfile profile = Decode(file.Read());
            profileId = profile?.ProfileId;
            return profile;
        }

        public OfflineProfile LoadBackup() => Decode(file.ReadBackup());

        public void Save(OfflineProfile profile)
        {
            if (string.IsNullOrEmpty(profile.ProfileId))
                profile.ProfileId = profileId ?? Guid.NewGuid().ToString("N");

            profile.SavedUtcTicks = DateTime.UtcNow.Ticks;
            Validate(profile);
            file.Commit(JsonUtility.ToJson(profile));
            profileId = profile.ProfileId;
        }

        public void RestoreBackup()
        {
            string content = file.ReadBackup();
            OfflineProfile backup = Decode(content);
            if (backup == null)
                throw new FileNotFoundException("No profile backup is available.");

            file.Recover(content);
            profileId = backup.ProfileId;
        }

        private static OfflineProfile Decode(string content)
        {
            if (content == null)
                return null;

            var profile = JsonUtility.FromJson<OfflineProfile>(content);
            Validate(profile);
            if (profile.Player.OwnedRods.Length == LegacyRodSlots)
                Array.Resize(ref profile.Player.OwnedRods, FishingRules.Rods.Length);

            // JsonUtility can write a null nested object as a default-valued checkpoint.
            if (profile.Round != null && profile.Round.Version == 0 && string.IsNullOrEmpty(profile.Round.SessionId))
                profile.Round = null;

            if (profile.Round != null)
            {
                FishingRound round = FishingRound.Restore(profile.Player, profile.Round);
                if (profile.ResultSeen && !round.IsFinished)
                    throw new InvalidDataException("An unfinished round cannot have a seen result.");

                profile.Player.ActiveRound = null;
            }
            else if (!string.IsNullOrEmpty(profile.Player.LatestSessionId) && !profile.Player.LatestSessionSettled)
            {
                throw new InvalidDataException("The profile is missing its active fishing checkpoint.");
            }

            return profile;
        }

        private static void Validate(OfflineProfile profile)
        {
            if (profile == null || profile.SchemaVersion != CurrentSchema || profile.Player == null ||
                !Guid.TryParseExact(profile.ProfileId, "N", out _) ||
                profile.SavedUtcTicks <= 0 || profile.SavedUtcTicks > DateTime.MaxValue.Ticks)
            {
                throw new InvalidDataException("Invalid profile or unsupported save schema.");
            }

            PlayerState player = profile.Player;
            if (player.Xp < 0 || player.Xp > FishingRules.ThresholdForLevel(FishingRules.MaxLevel) ||
                player.Energy < 0 || player.Energy > FishingRules.MaxEnergy ||
                player.Coins < 0 || player.TotalKg < 0 || player.TotalEarned < 0 ||
                player.Inventory == null || player.Inventory.Length != FishingRules.Fish.Length ||
                Array.Exists(player.Inventory, count => count < 0) ||
                player.OwnedRods == null ||
                (player.OwnedRods.Length != FishingRules.Rods.Length && player.OwnedRods.Length != LegacyRodSlots) ||
                player.RodIndex < 0 || player.RodIndex >= player.OwnedRods.Length ||
                !player.OwnedRods[0] || !player.OwnedRods[player.RodIndex] ||
                player.CharacterLevel < 1 || player.CharacterLevel > FishingRules.MaxCharacterLevel)
            {
                throw new InvalidDataException("The profile contains invalid progression or inventory.");
            }
        }
    }
}
