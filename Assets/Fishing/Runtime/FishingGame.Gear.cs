using System;
using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private int gearConfirmationIndex = -1;

        private bool GearConfirmationOpen => gearConfirmationIndex >= 0;

        private void CloseGearConfirmation()
        {
            gearConfirmationIndex = -1;
        }

        private void SelectRodsTab(int index)
        {
            rodIndex = Mathf.Clamp(index, 0, FishingRules.Rods.Length - 1);
        }

        private void DrawRods()
        {
            Header("Cần câu");
            if (view != View.Rods) return;

            bool collectible = FishingRules.Rods[rodIndex].IsCollectible;
            if (Action(new Rect(48, 144, 210, 54), "Thường", collectible ? PanelLight : Accent))
                SelectRodCategory(false);
            if (Action(new Rect(275, 144, 210, 54), "Giới hạn", collectible ? Gold : PanelLight))
                SelectRodCategory(true);

            collectible = FishingRules.Rods[rodIndex].IsCollectible;
            Text(new Rect(507, 144, 314, 54), collectible ? "Bộ sưu tầm" : "Trang bị theo tiến trình", small, Muted);
            int profileLevel = FishingRules.LevelForXp(player.Xp);
            DrawRodCards(collectible, profileLevel);
            DrawRodComparison(profileLevel);
            if (GearConfirmationOpen && pendingSave == null) DrawGearConfirmation(profileLevel);
        }

        private void SelectRodCategory(bool collectible)
        {
            if (FishingRules.Rods[rodIndex].IsCollectible == collectible) return;
            if (FishingRules.Rods[player.RodIndex].IsCollectible == collectible)
            {
                rodIndex = player.RodIndex;
                return;
            }

            for (int index = 0; index < FishingRules.Rods.Length; index++)
            {
                if (FishingRules.Rods[index].IsCollectible != collectible) continue;
                rodIndex = index;
                return;
            }
        }

        private void DrawRodCards(bool collectible, int profileLevel)
        {
            int displayIndex = 0;
            for (int index = 0; index < FishingRules.Rods.Length; index++)
            {
                FishingRod rod = FishingRules.Rods[index];
                if (rod.IsCollectible != collectible) continue;

                Rect tile = new Rect(48 + displayIndex % 2 * 402, 221 + displayIndex / 2 * 191, 384, 178);
                displayIndex++;
                if (Tile(tile, rodIndex == index)) rodIndex = index;
                DrawRod(tile.x + 26, tile.y + 22, index, 0.97f);
                Text(new Rect(tile.x + 23, tile.y + 83, 338, 55), rod.Name, cardTitle);
                string state = GearCardState(index, profileLevel, out Color stateColor);
                Text(new Rect(tile.x + 23, tile.y + 136, 338, 32), state, small, stateColor);
            }

            if (collectible)
            {
                Text(new Rect(52, 415, 750, 50), "Cần sưu tầm mở theo cấp và mua bằng xu.", small, Muted);
            }
        }

        private string GearCardState(int index, int profileLevel, out Color stateColor)
        {
            stateColor = Muted;
            if (index == player.RodIndex)
            {
                stateColor = Accent;
                return "Đang trang bị";
            }

            if (player.OwnedRods[index]) return "Đã sở hữu";
            FishingRod rod = FishingRules.Rods[index];
            if (profileLevel < rod.Level) return $"Khóa · Cấp hồ sơ {rod.Level}";

            stateColor = Gold;
            return $"{Format(rod.Price)} xu";
        }

        private void DrawRodComparison(int profileLevel)
        {
            FishingRod selected = FishingRules.Rods[rodIndex];
            FishingRod equipped = FishingRules.Rods[player.RodIndex];
            bool isEquipped = rodIndex == player.RodIndex;
            bool owned = player.OwnedRods[rodIndex];
            bool levelMet = profileLevel >= selected.Level;
            bool affordable = player.Coins >= selected.Price;

            Frame(new Rect(866, 144, 686, 665), 22, Panel);
            Frame(new Rect(889, 168, 640, 145), 15, Ink);
            DrawRod(954, 200, rodIndex, 1.65f);
            Text(new Rect(1260, 194, 235, 40), selected.IsCollectible ? "Cần sưu tầm" : "Cần thường", label,
                selected.IsCollectible ? Gold : Muted);
            Text(new Rect(1260, 243, 235, 42), $"Cấp hồ sơ {selected.Level}", small, Muted);

            Text(new Rect(893, 321, 630, 54), selected.Name, heading);
            if (isEquipped)
                Text(new Rect(894, 377, 626, 38), "Cần đang dùng", small, Accent);
            else
                Text(new Rect(894, 377, 626, 38), $"Đang dùng · {equipped.Name}", small, Muted);

            Fill(new Rect(893, 421, 632, 1), Border);
            Text(new Rect(1151, 426, 122, 34), "Đang dùng", label, Muted);
            Text(new Rect(1287, 426, 110, 34), "Đang xem", label);
            Text(new Rect(1414, 426, 99, 34), "Thay đổi", label, Muted);
            DrawGearStat(467, "Sát thương", Format(equipped.Damage), Format(selected.Damage), selected.Damage - equipped.Damage);
            DrawGearStat(508, "Lực kéo", Format(equipped.Pull), Format(selected.Pull), selected.Pull - equipped.Pull);
            DrawGearStat(549, "Tầm ném (hạng)", Format(equipped.Range), Format(selected.Range), selected.Range - equipped.Range);
            DrawGearStat(590, "Hệ số chí mạng", GearMultiplier(equipped.CriticalMultiplier),
                GearMultiplier(selected.CriticalMultiplier), selected.CriticalMultiplier - equipped.CriticalMultiplier, true);

            string status = GearAvailabilityText(selected, isEquipped, owned, levelMet, affordable);
            Text(new Rect(893, 641, 633, 65), status, small, !owned && (!levelMet || !affordable) ? Gold : Muted);

            string caption = isEquipped ? "Đang trang bị" : owned ? "Trang bị" : $"Mua · {Format(selected.Price)} xu";
            if (!Action(new Rect(891, 722, 636, 59), caption, Accent, !isEquipped && (owned || levelMet && affordable))) return;

            if (owned)
                EquipOwnedRod(rodIndex);
            else
                gearConfirmationIndex = rodIndex;
        }

        private string GearAvailabilityText(FishingRod selected, bool equipped, bool owned, bool levelMet, bool affordable)
        {
            if (!owned && !levelMet) return $"Cần cấp hồ sơ {selected.Level} để mua.";
            if (!owned && !affordable) return $"Thiếu {Format(selected.Price - player.Coins)} xu.";

            if (rodsBack == View.Prepare && mapIndex >= 0 && mapIndex < FishingRules.Maps.Length)
            {
                FishingMap map = FishingRules.Maps[mapIndex];
                return selected.Range >= map.FarRange
                    ? $"Đủ tầm ném xa ở {map.Name}."
                    : $"Tầm xa ở {map.Name} cần hạng {map.FarRange}.";
            }

            if (equipped) return "Cần này áp dụng cho lượt thả mới.";
            return owned ? "Trang bị miễn phí cho lượt thả mới." : "Mở khóa bằng xu cho hồ sơ hiện tại.";
        }

        private static string GearMultiplier(double multiplier) => "×" + multiplier.ToString("0.00", Vietnamese);

        private void DrawGearStat(float y, string caption, string current, string candidate, double delta, bool fractional = false)
        {
            Fill(new Rect(893, y + 36, 632, 1), Border);
            Text(new Rect(893, y, 242, 35), caption, small, Muted);
            Text(new Rect(1155, y, 108, 35), current, small, Muted);
            Text(new Rect(1291, y, 108, 35), candidate, small);

            if (Math.Abs(delta) < 0.0001)
            {
                Text(new Rect(1415, y, 95, 35), "—", small, Muted);
                return;
            }

            string sign = delta > 0 ? "+" : "−";
            string amount = Math.Abs(delta).ToString(fractional ? "0.00" : "0", Vietnamese);
            Text(new Rect(1415, y, 95, 35), sign + amount, small, delta > 0 ? Accent : Red);
        }

        private void EquipOwnedRod(int index)
        {
            if (!player.OwnedRods[index] || !FishingRules.BuyOrEquipRod(player, index)) return;
            SavePlayer(() => Notice("Đã trang bị cần câu"), "Chưa lưu được thay đổi cần câu");
        }

        private void DrawGearConfirmation(int profileLevel)
        {
            int index = gearConfirmationIndex;
            FishingRod rod = FishingRules.Rods[index];
            bool allowed = !player.OwnedRods[index] && profileLevel >= rod.Level && player.Coins >= rod.Price;

            drawingModal = true;
            Dim();
            Frame(new Rect(445, 234, 710, 432), 24, PanelLight);
            Text(new Rect(482, 269, 632, 57), "Mua cần câu?", heading);
            Text(new Rect(482, 331, 632, 53), rod.Name, cardTitle, Gold);
            Text(new Rect(482, 395, 632, 38), $"Số dư hiện tại · {Format(player.Coins)} xu", body);
            Text(new Rect(482, 442, 632, 38), $"Giá mua · {Format(rod.Price)} xu", body);
            Text(new Rect(482, 489, 632, 46),
                allowed ? $"Còn lại · {Format(player.Coins - rod.Price)} xu" : "Cần đạt cấp yêu cầu và đủ xu để mua.", body, allowed ? Accent : Gold);

            if (Action(new Rect(482, 569, 244, 62), "Hủy", Panel))
                CloseGearConfirmation();
            if (Action(new Rect(750, 569, 365, 62), "Xác nhận mua", Accent, allowed))
            {
                CloseGearConfirmation();
                if (FishingRules.BuyRod(player, index))
                    SavePlayer(() => Notice($"Đã mua {rod.Name}"), "Chưa lưu được giao dịch mua cần");
                else
                    Notice("Cần đạt cấp yêu cầu và đủ xu");
            }
            drawingModal = false;
        }
    }
}
