using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private static readonly string[] FishBandLabels =
        {
            "Tất cả", "Dưới 50 kg", "50–499 kg", "500–4.999 kg", "5.000–49.999 kg", "Từ 50.000 kg"
        };

        private readonly int[] visibleFish = new int[FishingRules.Fish.Length];
        private int fishBand;
        private int selectedFish = -1;
        private bool fishScrollTracking;
        private bool fishScrollDragging;
        private float fishScrollStartY;
        private float fishScrollStartOffset;

        private static int FishBandForWeight(int kg)
        {
            if (kg < 50) return 1;
            if (kg < 500) return 2;
            if (kg < 5000) return 3;
            if (kg < 50000) return 4;
            return 5;
        }

        private bool IsKnownFish(int index)
        {
            return player.SeenFish[index] || player.Inventory[index] > 0;
        }

        private bool InFishBand(int index)
        {
            return fishBand == 0 || FishBandForWeight(FishingRules.Fish[index].Kg) == fishBand;
        }

        private void ResetFishCatalog()
        {
            showCollection = false;
            fishBand = 0;
            selectedFish = -1;
            ResetFishCatalogScroll();
        }

        private void ResetFishCatalogScroll()
        {
            inventoryScroll = Vector2.zero;
            fishScrollTracking = false;
            fishScrollDragging = false;
        }

        private void BackToFishCatalog()
        {
            view = View.Inventory;
            notice = null;
            fishScrollTracking = false;
            fishScrollDragging = false;
        }

        private void DrawInventory()
        {
            Header("Kho cá");

            if (Action(new Rect(48, 143, 190, 55), "Đang có", showCollection ? PanelLight : Accent))
            {
                showCollection = false;
                ResetFishCatalogScroll();
            }
            if (Action(new Rect(252, 143, 210, 55), "Bộ sưu tập", showCollection ? Accent : PanelLight))
            {
                showCollection = true;
                ResetFishCatalogScroll();
            }

            long total = InventoryCount();
            int discovered = 0;
            for (int index = 0; index < FishingRules.Fish.Length; index++)
                if (IsKnownFish(index)) discovered++;

            string summary = showCollection
                ? $"Đã khám phá {discovered}/{FishingRules.Fish.Length} loài"
                : $"{Format(total)} con trong kho";
            Text(new Rect(489, 143, 701, 55), summary, body, Muted);
            if (Action(new Rect(1242, 143, 310, 55), "Bán toàn bộ kho", Gold, total > 0))
                sellAllDialog = true;

            for (int index = 0; index < FishBandLabels.Length; index++)
            {
                var pill = new Rect(48 + index * 252f, 224, 244, 54);
                if (Action(pill, FishBandLabels[index], index == fishBand ? Accent : PanelLight) && fishBand != index)
                {
                    fishBand = index;
                    ResetFishCatalogScroll();
                }
            }

            int count = 0;
            for (int index = 0; index < FishingRules.Fish.Length; index++)
                if (InFishBand(index) && (showCollection || player.Inventory[index] > 0))
                    visibleFish[count++] = index;

            if (count == 0)
                DrawEmptyFishBand(total);
            else
                DrawFishCatalogGrid(count);

            if ((sellAllDialog || sellIndex >= 0) && pendingSave == null) DrawSaleDialog();
        }

        private void DrawEmptyFishBand(long total)
        {
            Frame(new Rect(48, 321, 1504, 427), 22, Panel);
            var accent = new Rect(88, 369, 180, 124);
            Frame(accent, 18, PanelLight);
            DrawFishSilhouette(accent.center.x, accent.center.y, 1.28f);
            string headingText = total == 0 ? "Kho cá đang trống" : "Chưa có cá trong nhóm này";
            string hint = total == 0
                ? "Cá bắt được sẽ vào kho để bán lấy xu."
                : "Chọn nhóm khác hoặc xem tất cả cá trong kho.";
            Text(new Rect(304, 375, 1186, 67), headingText, title);
            Text(new Rect(306, 455, 1175, 61), hint, body, Muted);

            if (total == 0)
            {
                if (Action(new Rect(305, 556, 278, 63), "Chọn điểm câu", Accent)) Go(View.Maps);
            }
            else
            {
                if (Action(new Rect(305, 556, 278, 63), "Xem tất cả cá", Accent))
                {
                    fishBand = 0;
                    ResetFishCatalogScroll();
                }
            }
        }

        private void DrawFishCatalogGrid(int count)
        {
            const int columns = 3;
            const float rowHeight = 182f;
            var viewport = new Rect(48, 307, 1504, 522);
            float contentHeight = Mathf.CeilToInt(count / (float)columns) * rowHeight;
            float maxScroll = Mathf.Max(0, contentHeight - viewport.height);
            inventoryScroll.y = Mathf.Clamp(inventoryScroll.y, 0, maxScroll);
            HandleFishCatalogDrag(viewport, maxScroll);

            Vector2 next = GUI.BeginScrollView(viewport, inventoryScroll,
                new Rect(0, 0, 1481, Mathf.Max(viewport.height, contentHeight)));
            if (!InModal) inventoryScroll = next;

            int first = Mathf.Clamp(Mathf.FloorToInt(inventoryScroll.y / rowHeight) * columns, 0, count);
            int last = Mathf.Clamp(Mathf.CeilToInt((inventoryScroll.y + viewport.height) / rowHeight) * columns, first, count);
            for (int offset = first; offset < last; offset++)
            {
                var bounds = new Rect(offset % columns * 495f, offset / columns * rowHeight, 481, 167);
                DrawFishCatalogCard(bounds, visibleFish[offset]);
            }
            GUI.EndScrollView();
        }

        private void HandleFishCatalogDrag(Rect viewport, float maxScroll)
        {
            if (InModal || maxScroll <= 0) return;
            Event pointer = Event.current;
            var surface = new Rect(viewport.x, viewport.y, viewport.width - 28, viewport.height);
            if (pointer.type == EventType.MouseDown && pointer.button == 0 && surface.Contains(pointer.mousePosition))
            {
                fishScrollTracking = true;
                fishScrollDragging = false;
                fishScrollStartY = pointer.mousePosition.y;
                fishScrollStartOffset = inventoryScroll.y;
            }
            else if (pointer.type == EventType.MouseDrag && pointer.button == 0 && fishScrollTracking)
            {
                float delta = pointer.mousePosition.y - fishScrollStartY;
                if (!fishScrollDragging && Mathf.Abs(delta) < 14) return;
                fishScrollDragging = true;
                GUIUtility.hotControl = 0;
                inventoryScroll.y = Mathf.Clamp(fishScrollStartOffset - delta, 0, maxScroll);
                pointer.Use();
            }
            else if (pointer.type == EventType.MouseUp && pointer.button == 0 && fishScrollTracking)
            {
                fishScrollTracking = false;
                if (fishScrollDragging) pointer.Use();
                fishScrollDragging = false;
            }
        }

        private void DrawFishCatalogCard(Rect card, int index)
        {
            FishDef fish = FishingRules.Fish[index];
            bool known = IsKnownFish(index);
            int owned = player.Inventory[index];
            Frame(card, 18, Panel);

            var image = new Rect(card.x + 13, card.y + 13, 130, 141);
            Fill(image, known ? Color.Lerp(PanelLight, FishColor(index), 0.16f) : PanelLight, 12);
            if (known)
                DrawFish(image.center.x + 4, image.center.y, 1.04f, FishColor(index));
            else
                DrawFishSilhouette(image.center.x + 3, image.center.y, 1.05f);

            float x = card.x + 157;
            if (!known)
            {
                Text(new Rect(x, card.y + 42, 298, 42), "Chưa khám phá", cardTitle, Muted);
                Text(new Rect(x, card.y + 85, 295, 35), "Bắt được cá để xem chi tiết", small, Muted);
                return;
            }

            Text(new Rect(x, card.y + 12, 307, 40), fish.Name, cardTitle);
            Text(new Rect(x, card.y + 50, 307, 31), $"{Format(fish.Kg)} kg  ·  Trong kho {Format(owned)}", small, Muted);
            Text(new Rect(x, card.y + 79, 307, 28), $"{Format(fish.Price)} xu/con", small, Gold);
            if (Action(new Rect(x, card.y + 112, 163, 43), "Chi tiết ›", PanelLight))
            {
                selectedFish = index;
                view = View.FishDetail;
                notice = null;
            }
            if (Action(new Rect(x + 175, card.y + 112, 133, 43), "Bán", PanelLight, owned > 0, Gold))
                OpenFishSale(index);
        }

        private static void DrawFishSilhouette(float x, float y, float scale)
        {
            Color shape = Color.Lerp(Border, Muted, 0.23f);
            Line(new Vector2(x - 29 * scale, y), new Vector2(x - 54 * scale, y - 18 * scale), shape, 11 * scale);
            Line(new Vector2(x - 29 * scale, y), new Vector2(x - 54 * scale, y + 18 * scale), shape, 11 * scale);
            Ellipse(x, y, 75 * scale, 43 * scale, shape);
        }

        private void DrawFishDetail()
        {
            if (selectedFish < 0 || selectedFish >= FishingRules.Fish.Length || !IsKnownFish(selectedFish))
            {
                BackToFishCatalog();
                return;
            }

            Header("Chi tiết loài cá");
            FishDef fish = FishingRules.Fish[selectedFish];
            int owned = player.Inventory[selectedFish];
            int fishPerMap = FishingRules.Fish.Length / FishingRules.Maps.Length;
            int habitat = selectedFish / fishPerMap;
            FishingMap location = FishingRules.Maps[habitat];

            Color fishColor = FishColor(selectedFish);
            Frame(new Rect(48, 150, 758, 654), 23, Panel);
            Fill(new Rect(64, 166, 726, 412), Color.Lerp(PanelLight, fishColor, 0.14f), 18);
            Fill(new Rect(124, 258, 610, 214), Color.Lerp(Panel, fishColor, 0.13f), 70);
            DrawFish(438, 363, 5.42f, fishColor);
            Text(new Rect(86, 600, 682, 44), FishBandLabels[FishBandForWeight(fish.Kg)], small, Accent);
            Text(new Rect(85, 657, 688, 103), fish.Name, title);

            Frame(new Rect(833, 150, 719, 654), 23, Panel);
            StatFishDetail(866, 184, 210, "Khối lượng", $"{Format(fish.Kg)} kg", White);
            StatFishDetail(1094, 184, 222, "Đơn giá", $"{Format(fish.Price)} xu", Gold);
            StatFishDetail(1335, 184, 184, "Trong kho", $"{Format(owned)} con", Accent);
            Fill(new Rect(865, 318, 654, 1), Border);

            Text(new Rect(866, 346, 651, 41), "Nơi sinh sống", cardTitle, Muted);
            var habitatCard = new Rect(866, 406, 652, 160);
            Frame(habitatCard, 15, PanelLight);
            GUI.BeginGroup(new Rect(872, 412, 224, 148));
            MapPreview(new Rect(0, 0, 224, 148), habitat);
            GUI.EndGroup();
            Text(new Rect(1114, 435, 375, 50), location.Name, cardTitle);
            Text(new Rect(1114, 486, 375, 44), $"Điểm câu cấp {location.Level}", small, Muted);

            if (Action(new Rect(865, 700, 355, 62), owned > 0 ? "Bán cá" : "Đã hết cá trong kho", Accent, owned > 0))
                OpenFishSale(selectedFish);
            if (Action(new Rect(1234, 700, 284, 62), "Về kho cá", PanelLight))
                BackToFishCatalog();

            if ((sellAllDialog || sellIndex >= 0) && pendingSave == null) DrawSaleDialog();
        }

        private void StatFishDetail(float x, float y, float width, string name, string value, Color accent)
        {
            Text(new Rect(x, y, width, 35), name, small, Muted);
            Text(new Rect(x, y + 47, width, 65), value, cardTitle, accent);
        }

        private void OpenFishSale(int index)
        {
            sellIndex = index;
            sellAllDialog = false;
            quantity = 1;
        }
    }
}
