using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanCan
{
    internal static class FishingScenery3D
    {
        private enum Paint
        {
            Water, Glint, Wake, Haze, FarHill, NearHill, Shore, Grass, GrassLight,
            Rock, RockLight, RockShade, Timber, Deck, DeckLight, Bark, Leaves,
            LeavesLight, LeavesShade, Reed, Bloom, Spillway, Lily, Lotus
        }

        private sealed class Palette
        {
            private readonly Color[] colors;

            public Palette(params string[] hexColors)
            {
                colors = new Color[hexColors.Length];
                for (int i = 0; i < colors.Length; i++)
                    ColorUtility.TryParseHtmlString("#" + hexColors[i], out colors[i]);
            }

            public Color this[Paint paint] => colors[(int)paint];
        }

        private static readonly Palette[] Palettes =
        {
            new Palette("227A80", "8CC6B2", "52A89E", "A1BEA8", "77A88A", "54896C",
                "8E8855", "637D3F", "8DA151", "68746C", "9B9C82", "455B56",
                "765234", "BC8752", "D29F62", "6A5137", "457F57", "7E9F53",
                "315D48", "98AB62", "EBD799", "8EC5BD", "507D57", "E8A3B0"),
            new Palette("246C78", "85C9C1", "4E9C9C", "A1C1BD", "709894", "456E68",
                "807A58", "577657", "78976A", "63766E", "8F9C8B", "435650",
                "6A4D3C", "A47857", "BE9472", "604B3D", "355E52", "59835C",
                "28473F", "86A16D", "EBCA86", "78C0B8"),
            new Palette("2B7C9E", "A1DED8", "5BAFC3", "CABCB2", "AB9889", "9B7761",
                "C9A674", "C1A167", "DFC18A", "B0876F", "D9AE82", "876755",
                "795444", "B18563", "D6A87C", "755344", "7D9163", "A3A767",
                "627853", "AC985A", "E9AC93", "A3D0D0"),
            new Palette("285F7A", "9BCDD2", "528DA8", "A4B2BE", "728998", "526C79",
                "6F7773", "637A67", "879184", "667180", "9CA6AC", "434F62",
                "635346", "947B67", "B09A81", "4E4D47", "456964", "63847A",
                "355853", "889B7F", "E0BC80", "A5D6DF"),
            new Palette("315D68", "B4CEB0", "688F86", "C0AC9B", "998E7B", "8A695A",
                "9D7753", "997E4F", "BE9761", "7E7066", "A4907C", "5B524B",
                "745040", "AA7B52", "CD9866", "624036", "BD743D", "DE9C53",
                "985341", "B9A26C", "EDBB6C", "AAC0B0"),
            new Palette("3C688D", "B3DCDF", "758DB2", "BFB6D1", "9D9AB8", "777B9C",
                "827C91", "6E7583", "9A94A3", "77798D", "A6A4B3", "545971",
                "574B58", "8B7982", "B7A095", "5C5269", "65738F", "8787A1",
                "475A76", "9A9DB0", "F0BCCC", "A6C6DB")
        };

        private sealed class Piece
        {
            public string Name;
            public Mesh Mesh;
            public Material Material;
            public Paint Paint;
        }

        private const int RidgeSections = 24;
        private const float FarBankDepth = 21;
        private const float FarBankThickness = 9;
        private const float FarBankHeight = 1.8f;
        private const float FarBankVariation = 2.4f;
        private const float FarBankHalfWidth = 35;
        private static readonly Piece[][] CachedMaps = new Piece[Palettes.Length][];

        public static void Build(Transform root, int mapIndex)
        {
            if (root == null)
                return;

            mapIndex = Mathf.Clamp(mapIndex, 0, Palettes.Length - 1);
            Piece[] pieces = CachedMaps[mapIndex];
            if (pieces == null || pieces.Length == 0 || pieces[0].Mesh == null)
            {
                pieces = CreateScenery(mapIndex);
                CachedMaps[mapIndex] = pieces;
            }

            foreach (Piece piece in pieces)
            {
                var item = new GameObject(piece.Name);
                item.transform.SetParent(root, false);
                item.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
                var display = item.AddComponent<MeshRenderer>();
                display.sharedMaterial = piece.Material;
                bool foliage = piece.Paint == Paint.Bark || piece.Paint == Paint.Leaves ||
                    piece.Paint == Paint.LeavesLight || piece.Paint == Paint.LeavesShade || piece.Paint == Paint.Rock;
                display.shadowCastingMode = foliage ? ShadowCastingMode.On : ShadowCastingMode.Off;
                display.receiveShadows = piece.Material.shader == WorldArt3D.LitShader;
                display.lightProbeUsage = LightProbeUsage.Off;
                display.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private static Piece[] CreateScenery(int mapIndex)
        {
            var geometry = new Geometry();
            var random = new System.Random(2176 + mapIndex * 103);
            AddWater(geometry, random, mapIndex);
            AddRidge(geometry[Paint.Haze], 48, 11, 7.8f, 3.6f, 0.46f + mapIndex * 0.7f, 61);
            AddRidge(geometry[Paint.FarHill], 34, 10, 5.3f, 3.1f, 2.0f + mapIndex * 0.85f, 47);
            AddRidge(geometry[Paint.NearHill], FarBankDepth, FarBankThickness, FarBankHeight,
                FarBankVariation, FarBankPhase(mapIndex), FarBankHalfWidth);
            AddShore(geometry, mapIndex);
            AddDock(geometry);
            AddBackdrop(geometry, random, mapIndex);
            AddForeground(geometry, random, mapIndex);
            if (mapIndex == 0)
                AddLotusBeds(geometry, random);
            else if (mapIndex == 1)
                AddRiverShelter(geometry);
            return geometry.Bake(Palettes[mapIndex], mapIndex);
        }

        private static void AddWater(Geometry geometry, System.Random random, int mapIndex)
        {
            geometry[Paint.Water].Quad(
                new Vector3(-44, 0, -20), new Vector3(-44, 0, 78),
                new Vector3(44, 0, 78), new Vector3(44, 0, -20));

            for (int i = 0; i < 96; i++)
            {
                float x = Between(random, -1.85f, 26);
                float z = Between(random, -5.2f, 24);
                if (i % 3 == 0)
                    x = Between(random, -2, 9);
                if (i % 5 == 0)
                    z = Between(random, -3.8f, 7);

                float width = Between(random, 0.11f, 0.85f) * (z > 8 ? 1.6f : 1);
                if (mapIndex == 1)
                    width *= 1.3f;
                Draft layer = geometry[i % 4 == 0 ? Paint.Glint : Paint.Wake];
                float separation = Between(random, 0.016f, 0.052f);
                AddRipple(layer, x, z, width, separation);
                if (i % 9 == 0)
                    AddRipple(layer, x + width * 0.6f, z + 0.14f, width * 0.6f, separation);
            }
        }

        private static void AddRipple(Draft draft, float x, float z, float width, float depth)
        {
            const float level = 0.013f;
            draft.Quad(
                new Vector3(x - width * 0.55f, level, z),
                new Vector3(x - width * 0.25f, level, z + depth),
                new Vector3(x + width * 0.55f, level, z + depth * 0.2f),
                new Vector3(x + width * 0.2f, level, z - depth * 0.2f));
        }

        private static void AddRidge(Draft draft, float depth, float thickness, float baseHeight,
            float variation, float phase, float halfWidth)
        {
            for (int i = 0; i < RidgeSections; i++)
            {
                float next = i + 1;
                RidgePoints(i, out Vector3 toe, out Vector3 slope, out Vector3 crest, out Vector3 back);
                RidgePoints(next, out Vector3 nextToe, out Vector3 nextSlope, out Vector3 nextCrest, out Vector3 nextBack);
                draft.Quad(toe, slope, nextSlope, nextToe);
                draft.Quad(slope, crest, nextCrest, nextSlope);
                draft.Quad(crest, back, nextBack, nextCrest);
            }

            void RidgePoints(float step, out Vector3 toe, out Vector3 slope, out Vector3 crest, out Vector3 back)
            {
                float x = halfWidth * (step / RidgeSections * 2 - 1);
                RidgeProfile(step, phase, out float bend, out float silhouette);
                float height = baseHeight + variation * silhouette;
                toe = new Vector3(x, -0.45f, depth + bend);
                slope = new Vector3(x, height * 0.43f, depth + bend + thickness * 0.31f);
                crest = new Vector3(x, height, depth + bend + thickness * 0.78f);
                back = new Vector3(x, -0.65f, depth + bend + thickness * 1.65f);
            }
        }

        private static void RidgeProfile(float step, float phase, out float bend, out float silhouette)
        {
            bend = Mathf.Sin(step * 0.47f + phase) * 2.15f + Mathf.Sin(step * 0.20f + 0.3f) * 2.8f;
            silhouette = 0.53f + 0.28f * Mathf.Sin(step * 0.63f + phase) +
                0.26f * Mathf.Sin(step * 0.27f - phase * 0.45f) +
                0.11f * Mathf.Cos(step * 1.55f + phase);
        }

        private static float FarBankPhase(int mapIndex)
        {
            return 1.2f + mapIndex * 0.9f;
        }

        private static Vector3 FarBankPoint(float x, float along, int mapIndex)
        {
            float step = (x / FarBankHalfWidth + 1) * RidgeSections * 0.5f;
            int cell = Mathf.FloorToInt(step);
            RidgeProfile(cell, FarBankPhase(mapIndex), out float bend, out float silhouette);
            RidgeProfile(cell + 1, FarBankPhase(mapIndex), out float nextBend, out float nextSilhouette);
            float profile = FarBankHeight + FarBankVariation * Mathf.Lerp(silhouette, nextSilhouette, step - cell);
            float slope = Mathf.Lerp(0.43f, 1, (along - 0.31f) / 0.47f);
            return new Vector3(x, profile * slope - 0.24f,
                FarBankDepth + Mathf.Lerp(bend, nextBend, step - cell) + FarBankThickness * along);
        }

        private static float BankEdge(float z, int mapIndex)
        {
            return -2.48f + 0.31f * Mathf.Sin(z * 0.46f + mapIndex * 0.44f) +
                0.12f * Mathf.Sin(z * 0.95f);
        }

        internal static Vector3 ShorePosition(Vector2 position, int mapIndex)
        {
            int section = Mathf.FloorToInt(position.y);
            float edge = Mathf.Lerp(BankEdge(section, mapIndex), BankEdge(section + 1, mapIndex), position.y - section);
            float x = edge - position.x;
            bool onDock = position.y >= .065f && position.y <= 2.11f && x >= -4.43f;
            float height = position.x <= 1.08f
                ? Mathf.Lerp(.225f, .25f, (position.x - .56f) / .52f)
                : Mathf.Lerp(.25f, .42f + .1f * Mathf.Sin(position.y * .55f),
                    (position.x - 1.08f) / (14 + edge - 1.08f));
            return new Vector3(x, onDock ? .28f : height, position.y);
        }

        private static void AddShore(Geometry geometry, int mapIndex)
        {
            for (int section = -13; section < 26; section++)
            {
                float z = section;
                float nextZ = section + 1;
                Vector3 lip = BankPoint(z, 0, -0.16f);
                Vector3 nextLip = BankPoint(nextZ, 0, -0.16f);
                Vector3 shelf = BankPoint(z, -0.56f, 0.225f);
                Vector3 nextShelf = BankPoint(nextZ, -0.56f, 0.225f);
                Vector3 grass = BankPoint(z, -1.08f, 0.25f);
                Vector3 nextGrass = BankPoint(nextZ, -1.08f, 0.25f);
                Vector3 field = new Vector3(-14, 0.42f + 0.10f * Mathf.Sin(z * 0.55f), z);
                Vector3 nextField = new Vector3(-14, 0.42f + 0.10f * Mathf.Sin(nextZ * 0.55f), nextZ);
                geometry[Paint.Shore].Quad(shelf, nextShelf, nextLip, lip);
                geometry[Paint.GrassLight].Quad(grass, nextGrass, nextShelf, shelf);
                geometry[Paint.Grass].Quad(field, nextField, nextGrass, grass);
            }

            Vector3 BankPoint(float z, float offset, float height)
            {
                return new Vector3(BankEdge(z, mapIndex) + offset, height, z);
            }
        }

        private static void AddDock(Geometry geometry)
        {
            Draft structure = geometry[Paint.Timber];
            for (int side = 0; side < 2; side++)
            {
                float z = 0.23f + side * 1.64f;
                AddBox(structure, new Vector3(-4.36f, 0.07f, z - 0.06f), new Vector3(-1.84f, 0.195f, z + 0.06f));
                AddBox(structure, new Vector3(-2.07f, -0.28f, z - 0.08f), new Vector3(-1.9f, 0.178f, z + 0.10f));
                AddBox(structure, new Vector3(-3.84f, -0.18f, z - 0.08f), new Vector3(-3.66f, 0.183f, z + 0.1f));
            }

            for (int plank = 0; plank < 12; plank++)
            {
                float z = plank * 0.172f + 0.065f;
                Draft wood = geometry[plank % 4 == 1 || plank % 4 == 3 ? Paint.DeckLight : Paint.Deck];
                float end = -1.82f + (plank % 3) * 0.015f;
                AddBox(wood, new Vector3(-4.43f, 0.195f, z), new Vector3(end, 0.28f, z + 0.161f));
            }

            AddBox(structure, new Vector3(-1.985f, 0.263f, 0.07f), new Vector3(-1.87f, 0.49f, 0.19f));
            AddBox(structure, new Vector3(-1.985f, 0.263f, 1.97f), new Vector3(-1.87f, 0.49f, 2.09f));
            AddBox(geometry[Paint.DeckLight], new Vector3(-1.997f, 0.47f, 0.055f), new Vector3(-1.855f, 0.51f, 0.205f));
            AddBox(geometry[Paint.DeckLight], new Vector3(-1.997f, 0.47f, 1.955f), new Vector3(-1.855f, 0.51f, 2.105f));
        }

        private static void AddBackdrop(Geometry geometry, System.Random random, int mapIndex)
        {
            for (int i = 0; i < 45; i++)
            {
                float x = Between(random, -32, 33);
                Vector3 position = FarBankPoint(x, Between(random, 0.36f, 0.76f), mapIndex);
                float height = Between(random, 0.72f, 2.65f);
                if (mapIndex == 2)
                {
                    if (i < 15)
                        AddRock(geometry, random, position, new Vector3(height * 1.2f, height * 0.63f, height), 0.7f);
                    continue;
                }

                if (mapIndex == 3 && x > -10 && x < 14)
                    continue;

                AddTree(geometry, random, position, height, mapIndex != 4);
            }

            if (mapIndex == 2)
            {
                AddRock(geometry, random, new Vector3(13.9f, 0.45f, 19), new Vector3(5.1f, 2.3f, 3.2f), 0.79f);
                AddRock(geometry, random, new Vector3(18.2f, 0.2f, 21), new Vector3(4.4f, 3.1f, 3.5f), 0.8f);
            }

            if (mapIndex == 3)
                AddDam(geometry);

            if (mapIndex == 5)
            {
                for (int i = 0; i < 8; i++)
                {
                    float z = 17.6f + i * 0.38f;
                    float position = Between(random, -9, 16);
                    AddRipple(geometry[Paint.Glint], position, z, Between(random, 2, 7), 0.06f);
                }
            }
        }

        private static void AddDam(Geometry geometry)
        {
            const float left = -11;
            const float right = 13;
            const float front = 21;
            AddBox(geometry[Paint.Rock], new Vector3(left, -0.2f, front + 0.24f), new Vector3(right, 2.9f, front + 2.9f));
            AddBox(geometry[Paint.RockShade], new Vector3(left, 2.58f, front - 0.18f), new Vector3(right, 3.0f, front + 3.14f));
            AddBox(geometry[Paint.RockLight], new Vector3(left - 0.18f, 2.97f, front - 0.35f), new Vector3(right + 0.18f, 3.19f, front + 3.29f));

            for (int i = 0; i < 9; i++)
            {
                float x = left + i * 3.0f - 0.23f;
                AddBox(geometry[Paint.RockShade], new Vector3(x - 0.12f, -0.12f, front - 0.33f), new Vector3(x + 0.52f, 0.38f, front + 0.4f));
                AddBox(geometry[Paint.RockLight], new Vector3(x, 0.28f, front - 0.23f), new Vector3(x + 0.36f, 2.92f, front + 0.32f));
                if (i >= 8)
                    continue;

                Draft fascia = geometry[Paint.RockShade];
                float middle = x + 1.69f;
                AddBox(fascia, new Vector3(middle - 0.50f, 0.13f, front + 0.13f), new Vector3(middle + 0.5f, 1.92f, front + 0.31f));
                if (i < 2 || i > 5)
                    continue;
                Draft stream = geometry[i % 2 == 0 ? Paint.Spillway : Paint.Glint];
                stream.Quad(new Vector3(middle - 0.48f, 0.03f, front - 0.65f),
                    new Vector3(middle - 0.3f, 1.86f, front + 0.10f),
                    new Vector3(middle + 0.3f, 1.86f, front + 0.10f),
                    new Vector3(middle + 0.48f, 0.03f, front - 0.65f));
                AddRipple(geometry[Paint.Glint], middle, front - 0.88f, 1.22f, 0.14f);
            }
        }

        private static void AddForeground(Geometry geometry, System.Random random, int mapIndex)
        {
            bool coastal = mapIndex == 2;
            for (int i = 0; i < 35; i++)
            {
                float z = Between(random, -4.7f, 15.2f);
                float x = BankEdge(z, mapIndex) - Between(random, 0.22f, 0.86f);
                if (z > -0.5f && z < 3.0f)
                    continue;

                if (i % 3 == 0)
                {
                    float width = Between(random, 0.18f, 0.75f);
                    AddRock(geometry, random, new Vector3(x, 0.10f, z),
                        new Vector3(width, width * Between(random, 0.25f, 0.61f), width * 0.7f), 0.55f);
                }
                else
                {
                    int reeds = coastal ? 4 : 7;
                    AddReeds(geometry, random, new Vector3(x, 0.15f, z), reeds, coastal ? 0.45f : 0.78f);
                }
            }

            AddRock(geometry, random, new Vector3(-4.75f, 0.24f, -2.2f), new Vector3(1.12f, 0.65f, 0.92f), 0.61f);
            AddRock(geometry, random, new Vector3(-3.5f, 0.19f, -2.0f), new Vector3(0.65f, 0.31f, 0.55f), 0.52f);
            AddRock(geometry, random, new Vector3(6.45f, 0.05f, -2.16f), new Vector3(0.88f, 0.34f, 0.48f), 0.59f);
            AddRock(geometry, random, new Vector3(6.38f, 0.03f, -1.48f), new Vector3(0.52f, 0.23f, 0.38f), 0.52f);
            AddReeds(geometry, random, new Vector3(6.73f, 0.21f, -2.16f), 8, 0.58f);

            for (int i = 0; i < 10; i++)
            {
                float z = 3.2f + i * 1.45f + Between(random, -0.48f, 0.6f);
                float x = Between(random, -9.0f, -4.75f);
                float scale = Between(random, 1.16f, 2.85f);
                if (coastal)
                {
                    if (i % 3 == 0)
                        AddTree(geometry, random, new Vector3(x, 0.27f, z), scale * 0.84f, false);
                    else
                        AddReeds(geometry, random, new Vector3(x, 0.27f, z), 6, 0.48f);
                }
                else
                {
                    bool pine = mapIndex != 4 && (mapIndex != 0 || i % 3 != 1);
                    AddTree(geometry, random, new Vector3(x, 0.27f, z), scale, pine);
                }
            }

            int flowers = coastal ? 18 : 36;
            for (int i = 0; i < flowers; i++)
            {
                float z = Between(random, -3.8f, 8.9f);
                float x = BankEdge(z, mapIndex) - Between(random, 0.73f, 2.2f);
                if (z > -0.55f && z < 2.8f && x > -4.65f)
                    continue;

                AddFlower(geometry, random, new Vector3(x, 0.25f, z));
            }
        }

        private static void AddLotusBeds(Geometry geometry, System.Random random)
        {
            for (int group = 0; group < 3; group++)
            for (int index = 0; index < 12; index++)
            {
                float z = 4.25f + group * 3.5f + Between(random, -.85f, 1.25f);
                float x = BankEdge(z, 0) + Between(random, .12f, 1.6f);
                Vector3 center = new Vector3(x, .025f, z);
                float radius = Between(random, .12f, .33f);
                float angle = Between(random, 0, 6.28f);
                for (int edge = 1; edge < 9; edge++)
                {
                    float a = angle + edge * .66f;
                    float b = a + .66f;
                    Vector3 start = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                    Vector3 end = center + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
                    geometry[Paint.Lily].Tri(center, end, start);
                }
                if (index % 3 != 0) continue;
                Vector3 bloom = center + Vector3.up * .125f;
                AddFrustum(geometry[Paint.Reed], center, bloom, .014f, .012f, 5);
                for (int petal = 0; petal < 6; petal++)
                {
                    float a = angle + petal * Mathf.PI / 3;
                    var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var side = new Vector3(radial.z, 0, -radial.x);
                    geometry[Paint.Lotus].DoubleTri(bloom - side * .052f, bloom + side * .052f,
                        bloom + radial * .136f + Vector3.up * .09f);
                }
            }
        }

        private static void AddRiverShelter(Geometry geometry)
        {
            float x = -6.1f;
            float z = 7.9f;
            Draft timber = geometry[Paint.Timber];
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                Vector3 basePoint = new Vector3(x + i * .98f, .27f, z + j * .65f);
                AddBox(timber, basePoint - new Vector3(.07f, 0, .07f),
                    basePoint + new Vector3(.07f, 1.8f, .07f));
            }
            AddBox(geometry[Paint.Deck], new Vector3(x - 1.15f, .49f, z - .79f),
                new Vector3(x + 1.15f, .59f, z + .79f));
            Vector3 ridgeLeft = new Vector3(x - 1.26f, 2.48f, z);
            Vector3 ridgeRight = new Vector3(x + 1.26f, 2.48f, z);
            geometry[Paint.DeckLight].Quad(new Vector3(x - 1.26f, 1.96f, z - .94f),
                ridgeLeft, ridgeRight, new Vector3(x + 1.26f, 1.96f, z - .94f));
            geometry[Paint.Deck].Quad(ridgeLeft, new Vector3(x - 1.26f, 1.96f, z + .94f),
                new Vector3(x + 1.26f, 1.96f, z + .94f), ridgeRight);
        }

        private static void AddTree(Geometry geometry, System.Random random, Vector3 root, float height, bool evergreen)
        {
            float trunk = height * 0.055f;
            Vector3 lean = new Vector3(Between(random, -0.13f, 0.13f) * height, 0, Between(random, -0.09f, 0.09f) * height);
            Vector3 crown = root + Vector3.up * height * 0.60f + lean;
            AddFrustum(geometry[Paint.Bark], root, crown, trunk, trunk * 0.47f, 6);

            if (evergreen)
            {
                float crownWidth = height * Between(random, 0.25f, 0.34f);
                for (int layer = 0; layer < 3; layer++)
                {
                    float scale = 1 - layer * 0.20f;
                    Vector3 lower = root + lean * (0.4f + 0.3f * layer) + Vector3.up * height * (0.36f + 0.185f * layer);
                    Vector3 upper = lower + lean * 0.22f + Vector3.up * height * (0.44f - 0.043f * layer);
                    Paint paint = layer == 0 ? Paint.LeavesShade : layer == 1 ? Paint.Leaves : Paint.LeavesLight;
                    AddFrustum(geometry[paint], lower, upper, crownWidth * scale, crownWidth * 0.032f, 7);
                }
            }
            else
            {
                Vector3 core = new Vector3(height * 0.33f, height * 0.36f, height * 0.30f);
                AddFacetedShape(geometry, random, crown - Vector3.up * height * 0.02f, core, 0.76f,
                    Paint.Leaves, Paint.LeavesLight, Paint.LeavesShade);
                for (int cluster = 0; cluster < 3; cluster++)
                {
                    float angle = cluster * 2.091f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * height * 0.18f, height * 0.16f,
                        Mathf.Sin(angle) * height * 0.18f);
                    AddFacetedShape(geometry, random, crown + offset, core * 0.68f, 0.63f,
                        Paint.Leaves, Paint.LeavesLight, Paint.LeavesShade);
                }
            }
        }

        private static void AddReeds(Geometry geometry, System.Random random, Vector3 origin, int count, float height)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Between(random, 0, 6.2832f);
                Vector3 side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 bend = new Vector3(-side.z, 0, side.x);
                Vector3 start = origin + side * Between(random, -0.22f, 0.22f);
                Vector3 middle = start + Vector3.up * height * Between(random, 0.25f, 0.52f) + bend * 0.064f;
                Vector3 tip = start + Vector3.up * height * Between(random, 0.55f, 1.06f) + bend * height * 0.29f;
                float width = Between(random, 0.015f, 0.045f);
                Draft draft = geometry[i % 3 == 0 ? Paint.GrassLight : Paint.Reed];
                draft.DoubleTri(start - side * width, start + side * width, middle + side * width * 0.51f);
                draft.DoubleTri(start - side * width, middle + side * width * 0.51f, middle - side * width * 0.51f);
                draft.DoubleTri(middle - side * width * 0.51f, middle + side * width * 0.51f, tip);
            }
        }

        private static void AddFlower(Geometry geometry, System.Random random, Vector3 start)
        {
            float height = Between(random, 0.11f, 0.23f);
            Vector3 tip = start + Vector3.up * height;
            AddFrustum(geometry[Paint.GrassLight], start, tip, 0.009f, 0.006f, 4);
            Draft petals = geometry[Paint.Bloom];
            const float spread = 0.044f;
            petals.DoubleTri(tip + new Vector3(-spread, 0, 0), tip + new Vector3(spread, 0, 0.018f),
                tip + new Vector3(0, 0.05f, 0));
            petals.DoubleTri(tip + new Vector3(0, 0, -spread), tip + new Vector3(0.012f, 0, spread),
                tip + new Vector3(0, 0.05f, 0));
        }

        private static void AddRock(Geometry geometry, System.Random random, Vector3 center, Vector3 radii, float bevel)
        {
            AddFacetedShape(geometry, random, center, radii, bevel, Paint.Rock, Paint.RockLight, Paint.RockShade);
        }

        private static void AddFacetedShape(Geometry geometry, System.Random random, Vector3 center,
            Vector3 radii, float bevel, Paint main, Paint light, Paint shade)
        {
            const int sides = 7;
            var bottom = new Vector3[sides];
            var rim = new Vector3[sides];
            var roof = new Vector3[sides];
            float rotation = Between(random, 0, 6.2832f);
            for (int i = 0; i < sides; i++)
            {
                float angle = rotation + i * (6.2832f / sides);
                float scale = Between(random, 0.75f, 1.16f);
                Vector3 outward = new Vector3(Mathf.Cos(angle) * radii.x, 0, Mathf.Sin(angle) * radii.z);
                bottom[i] = center + outward * (scale * 0.74f) - Vector3.up * radii.y * 0.81f;
                rim[i] = center + outward * scale + Vector3.up * radii.y * Between(random, -0.15f, 0.18f);
                roof[i] = center + outward * (scale * bevel) + Vector3.up * radii.y * Between(random, 0.48f, 0.91f);
            }

            Vector3 peak = center + new Vector3(-radii.x * 0.14f, radii.y * 0.98f, radii.z * 0.09f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                geometry[i % 2 == 0 ? shade : main].Quad(bottom[i], rim[i], rim[next], bottom[next]);
                geometry[i % 3 == 0 ? light : main].Quad(rim[i], roof[i], roof[next], rim[next]);
                geometry[light].Tri(peak, roof[next], roof[i]);
            }
        }

        private static void AddFrustum(Draft draft, Vector3 bottom, Vector3 top, float lowerRadius, float upperRadius, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 6.2832f / sides;
                float following = (i + 1) * 6.2832f / sides;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 next = new Vector3(Mathf.Cos(following), 0, Mathf.Sin(following));
                Vector3 upper = top + direction * upperRadius;
                Vector3 upperNext = top + next * upperRadius;
                draft.Quad(bottom + direction * lowerRadius, upper, upperNext, bottom + next * lowerRadius);
                draft.Tri(top, upperNext, upper);
            }
        }

        private static void AddBox(Draft draft, Vector3 min, Vector3 max)
        {
            Vector3 a = new Vector3(min.x, min.y, min.z);
            Vector3 b = new Vector3(min.x, min.y, max.z);
            Vector3 c = new Vector3(max.x, min.y, max.z);
            Vector3 d = new Vector3(max.x, min.y, min.z);
            Vector3 e = new Vector3(min.x, max.y, min.z);
            Vector3 f = new Vector3(min.x, max.y, max.z);
            Vector3 g = new Vector3(max.x, max.y, max.z);
            Vector3 h = new Vector3(max.x, max.y, min.z);
            draft.Quad(e, f, g, h);
            draft.Quad(d, c, b, a);
            draft.Quad(a, e, h, d);
            draft.Quad(b, f, e, a);
            draft.Quad(c, g, f, b);
            draft.Quad(d, h, g, c);
        }

        private static float Between(System.Random random, float low, float high)
        {
            return low + (high - low) * (float)random.NextDouble();
        }

        private sealed class Geometry
        {
            private readonly Draft[] drafts = new Draft[Enum.GetValues(typeof(Paint)).Length];

            public Draft this[Paint paint]
            {
                get
                {
                    int slot = (int)paint;
                    if (drafts[slot] == null)
                        drafts[slot] = new Draft();

                    return drafts[slot];
                }
            }

            public Piece[] Bake(Palette palette, int mapIndex)
            {
                var pieces = new List<Piece>();
                for (int i = 0; i < drafts.Length; i++)
                {
                    Draft draft = drafts[i];
                    if (draft == null || draft.Count == 0)
                        continue;

                    Paint paint = (Paint)i;
                    string label = "Map " + (mapIndex + 1) + " · " + paint;
                    pieces.Add(new Piece
                    {
                        Name = label,
                        Mesh = draft.Bake(label, paint == Paint.Water),
                        Material = CreateMaterial(paint, palette, mapIndex),
                        Paint = paint
                    });
                }

                return pieces.ToArray();
            }
        }

        private static Material CreateMaterial(Paint paint, Palette palette, int mapIndex)
        {
            bool water = paint == Paint.Water;
            bool flat = paint == Paint.Haze || paint == Paint.FarHill || paint == Paint.Glint ||
                paint == Paint.Wake || paint == Paint.Spillway;
            Shader shader = water || flat ? WorldArt3D.FlatShader : WorldArt3D.LitShader;
            var material = new Material(shader) { name = "Shore palette · " + paint };
            if (water)
            {
                material.mainTexture = CreateWaterTexture(palette, mapIndex);
                material.SetFloat("_WaterMotion", .009f);
            }
            if (material.HasProperty("_Color"))
                material.color = water ? Color.white : palette[paint];
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0.07f);
                if (paint == Paint.Grass || paint == Paint.GrassLight || paint == Paint.Shore)
                    material.SetFloat("_SurfaceDetail", .8f);
                else if (paint == Paint.Deck || paint == Paint.DeckLight || paint == Paint.Timber)
                    material.SetFloat("_SurfaceDetail", .45f);
            }
            return material;
        }

        private static Texture2D CreateWaterTexture(Palette palette, int mapIndex)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            Color water = palette[Paint.Water];
            Color wake = palette[Paint.Wake];
            Color haze = palette[Paint.Haze];
            float movement = mapIndex == 1 ? 3.6f : 2.1f;
            for (int y = 0; y < size; y++)
            {
                float v = y / (size - 1f);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f);
                    float slant = Mathf.Sin(u * 24.0f + v * 18.0f) * 0.9f;
                    float billow = Mathf.Sin(v * 93.0f + slant * movement + mapIndex * 0.51f);
                    float calm = Mathf.Sin(v * 36.0f + u * 31.0f + Mathf.Sin(u * 37.0f) * 0.52f);
                    float caustic = Mathf.Clamp01(0.48f * billow + 0.24f * calm + 0.40f);
                    float shallows = Mathf.Clamp01(1 - Mathf.Abs(u - 0.467f) * 13) * (1 - v);
                    Color body = Color.Lerp(water * 0.83f, wake, 0.10f + v * 0.21f + caustic * 0.19f + shallows * 0.18f);
                    body = Color.Lerp(body, haze, v * v * 0.14f);
                    body.a = 1;
                    pixels[y * size + x] = body;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Painted water · " + (mapIndex + 1),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private sealed class Draft
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();

            public int Count => vertices.Count;

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int index = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                triangles.Add(index);
                triangles.Add(index + 1);
                triangles.Add(index + 2);
            }

            public void DoubleTri(Vector3 a, Vector3 b, Vector3 c)
            {
                Tri(a, b, c);
                Tri(c, b, a);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int index = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                triangles.Add(index);
                triangles.Add(index + 1);
                triangles.Add(index + 2);
                triangles.Add(index);
                triangles.Add(index + 2);
                triangles.Add(index + 3);
            }

            public Mesh Bake(string label, bool water)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                if (water)
                {
                    var uvs = new List<Vector2>(vertices.Count);
                    foreach (Vector3 vertex in vertices)
                        uvs.Add(new Vector2((vertex.x + 44) / 88, (vertex.z + 20) / 98));
                    mesh.SetUVs(0, uvs);
                }

                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
