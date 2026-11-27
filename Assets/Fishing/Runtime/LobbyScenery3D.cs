using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanCan
{
    internal static class LobbyScenery3D
    {
        private enum Finish
        {
            Road, RoadShoulder, RoadPaint, Timber, Steel, Rubber, Teal, TealLight,
            TealDark, Saddle, Amber, Headlamp, FishTop, FishSide, FishBelly, FishStripe, FishScale, FishFin, FishEye, Rope
        }

        private static readonly ConditionalWeakTable<Transform, RoadMotion> MotionByRoot =
            new ConditionalWeakTable<Transform, RoadMotion>();

        public static Transform Build(Transform root)
        {
            Dictionary<Finish, Material> materials = CreateMaterials();
            var motion = new RoadMotion();
            MotionByRoot.Add(root, motion);

            var baseMesh = new Geometry(AddGroup(root, "Road surface"), materials);
            baseMesh.Box(Finish.Road, 0, -0.082f, -1.65f, 76f, 0.16f, 9f);
            baseMesh.CreateRenderers(receiveShadows: true, castShadows: false);

            BuildLoop(root, "Road markings", materials, 26f, 3.3f, motion, DrawRoadside);

            Transform vehicle = AddGroup(root, "Teal motor trike");
            vehicle.localPosition = new Vector3(2.25f, 0f, 0.24f);
            vehicle.localRotation = Quaternion.Euler(0, -5f, 0);
            var chassis = new Geometry(vehicle, materials);
            BuildMotorTrike(chassis);
            chassis.CreateRenderers(receiveShadows: true, castShadows: true);
            MakeWheel(vehicle, materials, motion, new Vector3(1.07f, 0.345f, 0), 0.345f, 0.13f);
            MakeWheel(vehicle, materials, motion, new Vector3(-0.96f, 0.32f, -0.42f), 0.32f, 0.19f);
            MakeWheel(vehicle, materials, motion, new Vector3(-0.96f, 0.32f, 0.42f), 0.32f, 0.19f);

            Transform rider = AddGroup(vehicle, "Rider anchor above footrests");
            rider.localPosition = new Vector3(0.26f, 0.20f, 0);
            return rider;
        }

        public static void Animate(Transform root, float elapsed, bool reducedMotion)
        {
            if (!MotionByRoot.TryGetValue(root, out RoadMotion motion)) return;
            float seconds = reducedMotion ? 0 : Mathf.Max(0, elapsed);
            foreach (RoadLayer layer in motion.Layers)
            {
                float offset = -Mathf.Repeat(seconds * layer.Speed, layer.Length);
                for (int i = 0; i < layer.Sections.Length; i++)
                    layer.Sections[i].localPosition = new Vector3((i - 1) * layer.Length + offset, 0, 0);
            }
            float angle = Mathf.Repeat(-seconds * 535f, 360);
            foreach (Transform wheel in motion.Wheels)
                wheel.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private static Transform AddGroup(Transform parent, string label)
        {
            var group = new GameObject(label);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private sealed class RoadMotion
        {
            internal readonly List<RoadLayer> Layers = new List<RoadLayer>(4);
            internal readonly List<Transform> Wheels = new List<Transform>(3);
        }

        private sealed class RoadLayer
        {
            internal readonly Transform[] Sections = new Transform[3];
            internal readonly float Length;
            internal readonly float Speed;

            internal RoadLayer(float length, float speed)
            {
                Length = length;
                Speed = speed;
            }
        }

        private static void BuildLoop(Transform parent, string name, Dictionary<Finish, Material> materials, float length,
            float speed, RoadMotion motion, System.Action<Geometry, float> draw)
        {
            Transform group = AddGroup(parent, name);
            var layer = new RoadLayer(length, speed);
            Transform section = AddGroup(group, "Center tile");
            var geometry = new Geometry(section, materials);
            draw(geometry, length);
            geometry.CreateRenderers(receiveShadows: true, castShadows: false);
            for (int i = 0; i < layer.Sections.Length; i++)
            {
                layer.Sections[i] = i == 1 ? section : UnityEngine.Object.Instantiate(section, group);
                layer.Sections[i].localPosition = Vector3.right * ((i - 1) * length);
            }
            motion.Layers.Add(layer);
        }

        private static void DrawRoadside(Geometry mesh, float length)
        {
            mesh.Box(Finish.RoadPaint, 0, 0.005f, 2.42f, length, 0.009f, 0.042f);
            mesh.Box(Finish.RoadShoulder, 0, 0.005f, 2.65f, length, 0.013f, 0.36f);
            int segmentCount = Mathf.RoundToInt(length / 2f);
            for (int index = 0; index < segmentCount; index++)
            {
                float x = -length * .5f + 1f + index * 2f;
                mesh.Box(Finish.RoadPaint, x, 0.004f, -1.66f, 1.04f, 0.01f, 0.067f);
            }
        }

        private static void BuildMotorTrike(Geometry mesh)
        {
            // Keep the step-through between the saddle and handlebars open for the seated rider.
            Vector3 saddlePost = new Vector3(0.205f, 0.735f, 0);
            Vector3 backbone = new Vector3(0.56f, 0.39f, 0);
            Vector3 headset = new Vector3(0.785f, 0.86f, 0);
            mesh.Cylinder(Finish.TealDark, saddlePost, new Vector3(0.08f, 0.36f, 0), 0.084f, 0.078f, 10);
            mesh.Cylinder(Finish.Teal, new Vector3(0.08f, 0.36f, 0), backbone, 0.084f, 0.085f, 10);
            mesh.Cylinder(Finish.Teal, backbone, headset, 0.085f, 0.071f, 10);
            mesh.Cylinder(Finish.TealLight, new Vector3(0.1f, 0.414f, -0.062f), new Vector3(0.61f, 0.437f, -0.062f),
                0.026f, 0.035f, 8);
            mesh.BevelBox(Finish.Steel, new Vector3(0.315f, 0.475f, 0), 0.34f, 0.22f, 0.32f, 0.045f);
            mesh.BevelBox(Finish.TealDark, new Vector3(0.265f, 0.545f, 0), 0.39f, 0.23f, 0.29f, 0.050f);
            for (int vent = 0; vent < 4; vent++)
                mesh.Box(Finish.Steel, 0.256f, 0.503f + vent * 0.031f, -0.151f, 0.19f, 0.010f, 0.026f);

            mesh.BevelBox(Finish.Teal, new Vector3(0.146f, 0.727f, 0), 0.42f, 0.15f, 0.31f, 0.048f);
            mesh.BevelBox(Finish.Saddle, new Vector3(0.23f, 0.806f, 0), 0.46f, 0.088f, 0.306f, 0.036f);
            mesh.Box(Finish.Amber, 0.23f, 0.791f, -0.157f, 0.33f, 0.017f, 0.025f);
            mesh.Cylinder(Finish.Steel, headset, new Vector3(0.840f, 1.117f, 0), 0.034f, 0.034f, 10);
            mesh.BevelBox(Finish.Teal, new Vector3(0.81f, 0.907f, 0), 0.21f, 0.19f, 0.28f, 0.048f);
            mesh.BevelBox(Finish.TealLight, new Vector3(0.815f, 0.971f, 0), 0.20f, 0.087f, 0.29f, 0.033f);
            mesh.Cylinder(Finish.Steel, new Vector3(0.923f, 0.944f, 0), new Vector3(0.968f, 0.953f, 0),
                0.104f, 0.091f, 14);
            mesh.Cylinder(Finish.Headlamp, new Vector3(0.963f, 0.951f, 0), new Vector3(0.987f, 0.955f, 0),
                0.079f, 0.072f, 14);

            for (int side = -1; side <= 1; side += 2)
            {
                float sign = side;
                mesh.Cylinder(Finish.Steel, new Vector3(0.785f, 0.814f, side * 0.087f),
                    new Vector3(1.07f, 0.345f, side * 0.085f), 0.036f, 0.025f, 10);
                mesh.Cylinder(Finish.TealDark, new Vector3(0.919f, 0.596f, side * 0.095f),
                    new Vector3(1.07f, 0.345f, side * 0.095f), 0.040f, 0.045f, 8);
                mesh.Cylinder(Finish.Steel, new Vector3(0.840f, 1.117f, 0),
                    new Vector3(0.859f, 1.120f, side * 0.205f), 0.019f, 0.018f, 8);
                mesh.Cylinder(Finish.Saddle, new Vector3(0.859f, 1.115f, side * 0.202f),
                    new Vector3(0.842f, 1.105f, side * 0.327f), 0.034f, 0.033f, 9);
                mesh.Cylinder(Finish.Steel, new Vector3(0.37f, 0.365f, sign * 0.13f),
                    new Vector3(0.37f, 0.365f, sign * 0.325f), 0.023f, 0.021f, 8);
                mesh.Cylinder(Finish.Rubber, new Vector3(0.37f, 0.365f, sign * 0.265f),
                    new Vector3(0.37f, 0.365f, sign * 0.365f), 0.032f, 0.032f, 8);
                mesh.Cylinder(Finish.TealDark, new Vector3(-0.14f, 0.41f, side * 0.16f),
                    new Vector3(-0.96f, 0.32f, side * 0.42f), 0.073f, 0.047f, 8);
                DrawFender(mesh, -0.96f, 0.323f, side * 0.425f, 0.35f, 0.225f, Finish.TealDark);
            }

            DrawFender(mesh, 1.07f, 0.345f, 0, 0.369f, 0.177f, Finish.Teal);
            mesh.Cylinder(Finish.Steel, new Vector3(0.86f, 1.13f, 0.188f), new Vector3(0.793f, 1.325f, 0.245f),
                0.014f, 0.014f, 7);
            mesh.Blob(Finish.Steel, new Vector3(0.787f, 1.344f, 0.245f), new Vector3(0.065f, 0.040f, 0.025f), 10, 4);

            mesh.BevelBox(Finish.TealDark, new Vector3(-0.94f, 0.57f, 0), 1.51f, 0.14f, 0.91f, 0.044f);
            mesh.BevelBox(Finish.Timber, new Vector3(-0.94f, 0.661f, 0), 1.56f, 0.10f, 0.88f, 0.028f);
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 0.395f;
                mesh.Cylinder(Finish.Steel, new Vector3(-1.73f, 0.758f, z), new Vector3(-0.18f, 0.758f, z),
                    0.023f, 0.023f, 8);
                for (int post = 0; post < 3; post++)
                {
                    float x = -1.65f + post * 0.68f;
                    mesh.Cylinder(Finish.Steel, new Vector3(x, 0.636f, z), new Vector3(x, 0.758f, z),
                        0.023f, 0.023f, 8);
                }
                mesh.BevelBox(Finish.Amber, new Vector3(-1.72f, 0.579f, side * 0.34f), 0.060f, 0.11f, 0.12f, 0.016f);
            }

            DrawRackFish(mesh);
        }

        private static void DrawFender(Geometry mesh, float x, float y, float z, float radius, float depth, Finish finish)
        {
            const int segments = 13;
            for (int index = 0; index < segments; index++)
            {
                float first = Mathf.Lerp(0.27f, 2.91f, index / (float)segments);
                float second = Mathf.Lerp(0.27f, 2.91f, (index + 1) / (float)segments);
                var a = new Vector3(x + radius * Mathf.Cos(first), y + radius * Mathf.Sin(first), z);
                var b = new Vector3(x + radius * Mathf.Cos(second), y + radius * Mathf.Sin(second), z);
                Vector3 half = Vector3.forward * (depth * 0.5f);
                mesh.Quad(finish, a - half, a + half, b + half, b - half, doubleSided: true);
                float brace = 0.029f;
                Vector3 leftA = new Vector3(Mathf.Cos(first), Mathf.Sin(first), 0) * brace;
                Vector3 leftB = new Vector3(Mathf.Cos(second), Mathf.Sin(second), 0) * brace;
                mesh.Quad(finish, a - half, b - half, b - half - leftB, a - half - leftA, doubleSided: true);
                mesh.Quad(finish, b + half, a + half, a + half - leftA, b + half - leftB, doubleSided: true);
            }
        }

        private static void MakeWheel(Transform vehicle, Dictionary<Finish, Material> materials, RoadMotion motion,
            Vector3 center, float radius, float width)
        {
            Transform wheel = AddGroup(vehicle, "Spoked wheel");
            wheel.localPosition = center;
            motion.Wheels.Add(wheel);
            var mesh = new Geometry(wheel, materials);
            float half = width * 0.5f;
            const int sides = 20;
            float inside = radius * 0.76f;
            mesh.Ring(Finish.Rubber, Vector3.zero, Vector3.forward, radius, inside, width, sides);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 normal = Vector3.forward * side;
                mesh.Ring(Finish.Steel, normal * (half - 0.023f), normal, inside * 1.03f, inside * 0.87f, 0.035f, sides);
                mesh.Ring(Finish.TealDark, normal * (half - 0.030f), normal, radius * 0.97f, radius * 0.92f, 0.014f, sides);
            }
            mesh.Cylinder(Finish.Steel, Vector3.back * (half + 0.02f), Vector3.forward * (half + 0.02f), 0.065f, 0.065f, 11);
            for (int spoke = 0; spoke < 12; spoke++)
            {
                float theta = Mathf.PI * spoke / 6f;
                Vector3 end = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0) * (inside * 0.91f);
                Vector3 start = new Vector3(Mathf.Cos(theta + 0.3f), Mathf.Sin(theta + 0.3f), 0) * 0.050f;
                start.z = (spoke % 2 == 0 ? -1 : 1) * half * 0.6f;
                mesh.Cylinder(Finish.Steel, start, end, 0.0075f, 0.0065f, 5);
            }
            mesh.CreateRenderers(receiveShadows: true, castShadows: true);
        }

        private readonly struct FishRing
        {
            internal readonly float X;
            internal readonly float Y;
            internal readonly float Height;
            internal readonly float Depth;

            internal FishRing(float x, float y, float height, float depth)
            {
                X = x;
                Y = y;
                Height = height;
                Depth = depth;
            }
        }

        private static void DrawRackFish(Geometry mesh)
        {
            // The large original river fish is modeled in volume and strapped across the rack.
            const float z = -0.195f;
            var rings = new[]
            {
                new FishRing(-2.02f, 0.92f, 0.035f, 0.028f),
                new FishRing(-1.86f, 0.916f, 0.064f, 0.045f),
                new FishRing(-1.59f, 1.00f, 0.2f, 0.135f),
                new FishRing(-1.29f, 1.10f, 0.32f, 0.23f),
                new FishRing(-0.99f, 1.13f, 0.35f, 0.26f),
                new FishRing(-0.74f, 1.12f, 0.28f, 0.24f),
                new FishRing(-0.53f, 1.10f, 0.20f, 0.185f),
                new FishRing(-0.37f, 1.058f, 0.082f, 0.094f),
                new FishRing(-0.32f, 1.059f, 0.040f, 0.046f)
            };
            const int radial = 28;
            for (int row = 0; row < rings.Length - 1; row++)
            {
                FishRing back = rings[row];
                FishRing front = rings[row + 1];
                for (int slice = 0; slice < radial; slice++)
                {
                    float angleA = slice * Mathf.PI * 2f / radial;
                    float angleB = (slice + 1) * Mathf.PI * 2f / radial;
                    float side = Mathf.Cos((angleA + angleB) * 0.5f);
                    Finish finish = side > 0.49f ? Finish.FishTop : side < -0.53f ? Finish.FishBelly : Finish.FishSide;
                    mesh.Quad(finish, FishPoint(back, angleA, z), FishPoint(back, angleB, z),
                        FishPoint(front, angleB, z), FishPoint(front, angleA, z));
                }
            }
            FishRing muzzle = rings[rings.Length - 1];
            mesh.Blob(Finish.FishSide, new Vector3(muzzle.X, muzzle.Y, z), new Vector3(0.044f, 0.047f, 0.055f), 10, 4);

            // Scalloped rows sit just above the curved flank.
            for (int ring = 2; ring <= 5; ring++)
            for (int column = 0; column < 3; column++)
            for (int row = 0; row < 8; row++)
            {
                float fraction = column / 3f + ((row + ring) % 2) * .11f;
                FishRing start = BlendFishRing(rings[ring], rings[ring + 1], fraction);
                FishRing end = BlendFishRing(rings[ring], rings[ring + 1], Mathf.Min(1f, fraction + .28f));
                float angle = 3.84f + row * .285f;
                Vector3 left = FishPoint(start, angle - .135f, z, 1.006f);
                Vector3 right = FishPoint(start, angle + .135f, z, 1.006f);
                Vector3 lip = FishPoint(end, angle, z, 1.025f);
                mesh.Quad((row + column) % 3 == 0 ? Finish.FishBelly : Finish.FishScale,
                    left, lip, right, FishPoint(start, angle, z, 1.013f), doubleSided: true);
            }

            var tailBase = new Vector3(-1.87f, 0.924f, z);
            DrawFin(mesh, tailBase, new Vector3(-2.35f, 1.35f, z + 0.021f),
                new Vector3(-2.12f, 0.933f, z), new Vector3(-2.36f, 0.56f, z - 0.026f));
            DrawFin(mesh, new Vector3(-1.53f, 1.10f, z), new Vector3(-1.36f, 1.34f, z),
                new Vector3(-1.09f, 1.58f, z + 0.015f), new Vector3(-0.92f, 1.29f, z));
            DrawFin(mesh, new Vector3(-1.1f, 0.921f, z - 0.128f), new Vector3(-0.86f, 0.98f, z - 0.178f),
                new Vector3(-1.12f, 0.75f, z - 0.365f), new Vector3(-1.34f, 0.82f, z - 0.261f));

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 iris = new Vector3(-0.515f, 1.19f, z + side * 0.165f);
                mesh.Blob(Finish.FishEye, iris, new Vector3(0.055f, 0.049f, 0.025f), 11, 4);
                mesh.Blob(Finish.FishStripe, iris + new Vector3(0.009f, 0, side * 0.018f),
                    new Vector3(0.028f, 0.029f, 0.013f), 10, 4);
                mesh.Blob(Finish.Headlamp, iris + new Vector3(0.020f, 0.013f, side * 0.025f),
                    new Vector3(0.009f, 0.009f, 0.006f), 6, 3);
                var lip = new Vector3(-0.338f, 1.029f, z + side * 0.044f);
                mesh.Cylinder(Finish.FishStripe, lip, new Vector3(-0.434f, 1.023f, z + side * 0.113f),
                    0.009f, 0.009f, 5);
            }

            StrapFish(mesh, rings[3], z);
            StrapFish(mesh, BlendFishRing(rings[4], rings[5], 0.48f), z);
        }

        private static void DrawFin(Geometry mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 crease = (a + b + c + d) * 0.25f + Vector3.back * 0.024f;
            mesh.Quad(Finish.FishFin, a, b, c, crease, doubleSided: true);
            mesh.Quad(Finish.FishTop, a, crease, c, d, doubleSided: true);
        }

        private static void StrapFish(Geometry mesh, FishRing ring, float z)
        {
            Vector3 previous = new Vector3(ring.X, 0.728f, -0.402f);
            for (int i = 0; i <= 12; i++)
            {
                float turn = Mathf.Lerp(4.12f, 8.7f, i / 12f);
                Vector3 next = FishPoint(ring, turn, z, 1.062f);
                mesh.Cylinder(Finish.Rope, previous, next, 0.0145f, 0.0145f, 6);
                previous = next;
            }
            mesh.Cylinder(Finish.Rope, previous, new Vector3(ring.X, 0.729f, 0.35f), 0.0145f, 0.0145f, 6);
        }

        private static FishRing BlendFishRing(FishRing a, FishRing b, float t)
            => new FishRing(Mathf.Lerp(a.X, b.X, t), Mathf.Lerp(a.Y, b.Y, t),
                Mathf.Lerp(a.Height, b.Height, t), Mathf.Lerp(a.Depth, b.Depth, t));

        private static Vector3 FishPoint(FishRing ring, float angle, float z, float scale = 1)
            => new Vector3(ring.X, ring.Y + Mathf.Cos(angle) * ring.Height * scale, z + Mathf.Sin(angle) * ring.Depth * scale);

        private static Dictionary<Finish, Material> CreateMaterials()
        {
            Shader shader = WorldArt3D.LitShader;
            var materials = new Dictionary<Finish, Material>();
            AddMaterial(materials, shader, Finish.Road, 0x59616A, 0.31f);
            AddMaterial(materials, shader, Finish.RoadShoulder, 0x9C9F9F, 0.12f);
            AddMaterial(materials, shader, Finish.RoadPaint, 0xF3E8CB, 0.17f);
            AddMaterial(materials, shader, Finish.Timber, 0x896047, 0.19f);
            AddMaterial(materials, shader, Finish.Steel, 0xC0C6BD, 0.53f);
            AddMaterial(materials, shader, Finish.Rubber, 0x373A3A, 0.19f);
            AddMaterial(materials, shader, Finish.Teal, 0x48A59B, 0.49f);
            AddMaterial(materials, shader, Finish.TealLight, 0x75C2A9, 0.53f);
            AddMaterial(materials, shader, Finish.TealDark, 0x365C5C, 0.38f);
            AddMaterial(materials, shader, Finish.Saddle, 0x6F4634, 0.20f);
            AddMaterial(materials, shader, Finish.Amber, 0xCB7646, 0.26f);
            AddMaterial(materials, shader, Finish.Headlamp, 0xF5E2A8, 0.43f, 0.16f);
            AddMaterial(materials, shader, Finish.FishTop, 0x536C58, .40f);
            AddMaterial(materials, shader, Finish.FishSide, 0xC3A666, .47f);
            AddMaterial(materials, shader, Finish.FishBelly, 0xF2D698, .37f);
            AddMaterial(materials, shader, Finish.FishStripe, 0x433625, .26f);
            AddMaterial(materials, shader, Finish.FishScale, 0xD7B674, .49f);
            AddMaterial(materials, shader, Finish.FishFin, 0xB95930, .34f);
            AddMaterial(materials, shader, Finish.FishEye, 0xF6CD71, .47f);
            AddMaterial(materials, shader, Finish.Rope, 0xDBC48E, .17f);
            return materials;
        }

        private static void AddMaterial(Dictionary<Finish, Material> materials, Shader shader, Finish finish, int hex,
            float smoothness, float emission = 0)
        {
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            var material = new Material(shader) { name = "Delta road · " + finish, color = color };
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (emission > 0 && material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", color * emission);
            materials.Add(finish, material);
        }
        private sealed class Geometry
        {
            private readonly Transform root;
            private readonly Dictionary<Finish, Material> materials;
            private readonly Dictionary<Finish, Surface> surfaces = new Dictionary<Finish, Surface>();

            internal Geometry(Transform root, Dictionary<Finish, Material> materials)
            {
                this.root = root;
                this.materials = materials;
            }

            internal void CreateRenderers(bool receiveShadows, bool castShadows)
            {
                foreach (KeyValuePair<Finish, Surface> surface in surfaces)
                {
                    Transform piece = AddGroup(root, surface.Key.ToString());
                    var geometry = new Mesh { name = root.name + " · " + surface.Key };
                    if (surface.Value.Vertices.Count > ushort.MaxValue) geometry.indexFormat = IndexFormat.UInt32;
                    geometry.SetVertices(surface.Value.Vertices);
                    geometry.SetTriangles(surface.Value.Triangles, 0, false);
                    geometry.RecalculateNormals();
                    geometry.RecalculateBounds();
                    geometry.UploadMeshData(true);

                    piece.gameObject.AddComponent<MeshFilter>().sharedMesh = geometry;
                    MeshRenderer renderer = piece.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials[surface.Key];
                    renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    renderer.receiveShadows = receiveShadows;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }

            private Surface SurfaceFor(Finish finish)
            {
                if (!surfaces.TryGetValue(finish, out Surface surface))
                {
                    surface = new Surface();
                    surfaces.Add(finish, surface);
                }
                return surface;
            }

            internal void Quad(Finish finish, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool doubleSided = false)
            {
                Surface surface = SurfaceFor(finish);
                surface.Quad(a, b, c, d);
                if (doubleSided) surface.Quad(d, c, b, a);
            }

            internal void Box(Finish finish, float x, float y, float z, float width, float height, float depth)
            {
                float left = x - width * 0.5f;
                float right = x + width * 0.5f;
                float low = y - height * 0.5f;
                float high = y + height * 0.5f;
                float near = z - depth * 0.5f;
                float far = z + depth * 0.5f;

                var a = new Vector3(left, low, near);
                var b = new Vector3(left, high, near);
                var c = new Vector3(right, high, near);
                var d = new Vector3(right, low, near);
                var e = new Vector3(left, low, far);
                var f = new Vector3(left, high, far);
                var g = new Vector3(right, high, far);
                var h = new Vector3(right, low, far);
                Surface surface = SurfaceFor(finish);
                surface.Quad(a, b, c, d);
                surface.Quad(h, g, f, e);
                surface.Quad(e, f, b, a);
                surface.Quad(d, c, g, h);
                surface.Quad(b, f, g, c);
                surface.Quad(e, a, d, h);
            }

            internal void BevelBox(Finish finish, Vector3 center, float width, float height, float depth, float bevel)
            {
                float halfWidth = width * 0.5f;
                float halfHeight = height * 0.5f;
                bevel = Mathf.Min(bevel, Mathf.Min(halfWidth, halfHeight) - 0.001f);
                var path = new[]
                {
                    new Vector2(-halfWidth + bevel, -halfHeight), new Vector2(halfWidth - bevel, -halfHeight),
                    new Vector2(halfWidth, -halfHeight + bevel), new Vector2(halfWidth, halfHeight - bevel),
                    new Vector2(halfWidth - bevel, halfHeight), new Vector2(-halfWidth + bevel, halfHeight),
                    new Vector2(-halfWidth, halfHeight - bevel), new Vector2(-halfWidth, -halfHeight + bevel)
                };
                float halfDepth = depth * 0.5f;
                Vector3 front = center - Vector3.forward * halfDepth;
                Vector3 back = center + Vector3.forward * halfDepth;
                Surface surface = SurfaceFor(finish);
                for (int index = 0; index < path.Length; index++)
                {
                    Vector3 a = path[index];
                    Vector3 b = path[(index + 1) % path.Length];
                    surface.Triangle(front, front + b, front + a);
                    surface.Triangle(back, back + a, back + b);
                    surface.Quad(front + a, front + b, back + b, back + a);
                }
            }

            internal void Cylinder(Finish finish, Vector3 from, Vector3 to, float radiusFrom, float radiusTo, int sides)
            {
                Vector3 axis = (to - from).normalized;
                Vector3 tangent = Vector3.Cross(Mathf.Abs(axis.y) > 0.85f ? Vector3.forward : Vector3.up, axis).normalized;
                Vector3 bitangent = Vector3.Cross(axis, tangent);
                Surface surface = SurfaceFor(finish);
                for (int index = 0; index < sides; index++)
                {
                    Vector3 current = Radial(index, sides, tangent, bitangent);
                    Vector3 next = Radial(index + 1, sides, tangent, bitangent);
                    Vector3 a = from + radiusFrom * current;
                    Vector3 b = from + radiusFrom * next;
                    Vector3 c = to + radiusTo * next;
                    Vector3 d = to + radiusTo * current;
                    surface.Quad(a, b, c, d);
                    surface.Triangle(from, b, a);
                    surface.Triangle(to, d, c);
                }
            }

            internal void Ring(Finish finish, Vector3 center, Vector3 normal, float outerRadius, float innerRadius, float depth, int sides)
            {
                Vector3 axis = normal.normalized;
                Vector3 tangent = Vector3.Cross(Mathf.Abs(axis.y) > 0.85f ? Vector3.forward : Vector3.up, axis).normalized;
                Vector3 bitangent = Vector3.Cross(axis, tangent);
                Vector3 front = center + axis * (depth * 0.5f);
                Vector3 back = center - axis * (depth * 0.5f);
                Surface surface = SurfaceFor(finish);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 radial = Radial(i, sides, tangent, bitangent);
                    Vector3 next = Radial(i + 1, sides, tangent, bitangent);
                    surface.Quad(front + radial * innerRadius, front + radial * outerRadius,
                        front + next * outerRadius, front + next * innerRadius);
                    surface.Quad(back + radial * outerRadius, back + next * outerRadius,
                        front + next * outerRadius, front + radial * outerRadius);
                    surface.Quad(back + next * innerRadius, back + radial * innerRadius,
                        front + radial * innerRadius, front + next * innerRadius);
                    surface.Quad(back + next * innerRadius, back + next * outerRadius,
                        back + radial * outerRadius, back + radial * innerRadius);
                }
            }

            internal void Blob(Finish finish, Vector3 center, Vector3 radii, int sides, int rows)
            {
                Surface surface = SurfaceFor(finish);
                for (int row = 0; row < rows; row++)
                {
                    float low = -Mathf.PI * 0.5f + row * Mathf.PI / rows;
                    float high = -Mathf.PI * 0.5f + (row + 1) * Mathf.PI / rows;
                    for (int slice = 0; slice < sides; slice++)
                    {
                        float turnFrom = 2f * Mathf.PI * slice / sides;
                        float turnTo = 2f * Mathf.PI * (slice + 1) / sides;
                        Vector3 a = center + EllipsoidPoint(radii, low, turnFrom);
                        Vector3 b = center + EllipsoidPoint(radii, high, turnFrom);
                        Vector3 c = center + EllipsoidPoint(radii, high, turnTo);
                        Vector3 d = center + EllipsoidPoint(radii, low, turnTo);
                        if (row == 0) surface.Triangle(a, b, c);
                        else if (row == rows - 1) surface.Triangle(a, b, d);
                        else surface.Quad(a, b, c, d);
                    }
                }
            }

            private static Vector3 Radial(int index, int sides, Vector3 tangent, Vector3 bitangent)
            {
                float angle = index * Mathf.PI * 2f / sides;
                return Mathf.Cos(angle) * tangent + Mathf.Sin(angle) * bitangent;
            }

            private static Vector3 EllipsoidPoint(Vector3 radii, float pitch, float yaw)
            {
                float width = Mathf.Cos(pitch);
                return new Vector3(radii.x * width * Mathf.Cos(yaw), radii.y * Mathf.Sin(pitch), radii.z * width * Mathf.Sin(yaw));
            }

            private sealed class Surface
            {
                internal readonly List<Vector3> Vertices = new List<Vector3>();
                internal readonly List<int> Triangles = new List<int>();

                internal void Triangle(Vector3 a, Vector3 b, Vector3 c)
                {
                    int start = Vertices.Count;
                    Vertices.Add(a);
                    Vertices.Add(b);
                    Vertices.Add(c);
                    Triangles.Add(start);
                    Triangles.Add(start + 1);
                    Triangles.Add(start + 2);
                }

                internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int start = Vertices.Count;
                    Vertices.Add(a);
                    Vertices.Add(b);
                    Vertices.Add(c);
                    Vertices.Add(d);
                    Triangles.Add(start);
                    Triangles.Add(start + 1);
                    Triangles.Add(start + 2);
                    Triangles.Add(start);
                    Triangles.Add(start + 2);
                    Triangles.Add(start + 3);
                }
            }
        }
    }
}
