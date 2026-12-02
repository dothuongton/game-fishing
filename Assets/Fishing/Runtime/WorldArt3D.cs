using UnityEngine;
using UnityEngine.Rendering;

namespace VanCan
{
    internal sealed class WorldArt3D
    {
        internal enum Stage { Lobby, Fishing, Character }

        private static Shader litShader;
        private static Shader flatShader;
        internal static Shader LitShader => litShader != null ? litShader : litShader = Resources.Load<Shader>("VanCanLit");
        internal static Shader FlatShader => flatShader != null ? flatShader : flatShader = Resources.Load<Shader>("VanCanFlat");

        private readonly Transform owner;
        private readonly Camera camera;
        private readonly Camera previewCamera;
        private readonly Light sunlight;
        private readonly Material sky;
        private readonly Material lineMaterial;
        private readonly Material floatRed;
        private readonly Material floatWhite;
        private readonly RenderTexture[] previews = new RenderTexture[6];
        private Transform lobby;
        private Transform vehicle;
        private Vector3 parkedAt;
        private float arrivedAt;
        private Transform waterWorld;
        private Transform characterStage;
        private FisherModel3D lobbyFisher;
        private FisherModel3D shoreFisher;
        private readonly FisherModel3D[] lakeFishers = new FisherModel3D[5];

        internal bool TryGetFloatScreenPosition(out Vector2 position)
        {
            position = Vector2.zero;
            if (bobber == null || !bobber.gameObject.activeInHierarchy) return false;
            Vector3 screen = camera.WorldToScreenPoint(bobber.position);
            position = screen;
            return screen.z > 0;
        }

        private void UpdateLakeFishers(int localSlot, LakeConnection.Peer[] peers, bool reducedMotion)
        {
            if (previousStage != Stage.Fishing || waterWorld == null) return;
            for (int slot = 0; slot < lakeFishers.Length; slot++)
            {
                LakeConnection.Peer peer = localSlot < 0 || slot == localSlot
                    ? null : System.Array.Find(peers, candidate => candidate.slot == slot);
                FisherModel3D fisher = lakeFishers[slot];
                if (peer == null)
                {
                    if (fisher != null) fisher.Root.gameObject.SetActive(false);
                    continue;
                }

                if (fisher == null)
                {
                    fisher = lakeFishers[slot] = FisherModel3D.Create(waterWorld);
                    fisher.Root.localRotation = Quaternion.Euler(0, 90, 0);
                }

                Vector2 position = peer.positioned ? new Vector2(peer.bank / 100f, peer.depth / 100f)
                    : new Vector2(.95f, SeatDepth(slot));
                fisher.Root.localPosition = FishingScenery3D.ShorePosition(position, displayedMap);
                fisher.Root.gameObject.SetActive(true);
                fisher.Pose(reducedMotion ? 0 : Time.unscaledTime, true, false, peer.state >= 2);
            }
        }

        private static float SeatDepth(int slot) => slot < 0 ? 1f : 1f + slot * 1.15f;

        private void ReleaseLakeFishers()
        {
            for (int slot = 0; slot < lakeFishers.Length; slot++)
            {
                lakeFishers[slot]?.Release();
                lakeFishers[slot] = null;
            }
        }
        private FisherModel3D profileFisher;
        private FishDisplay3D catchDisplay;
        private Transform bobber;
        private LineRenderer line;
        private LineRenderer wake;
        private Stage? previousStage;
        private int displayedMap = -1;
        private int nextPreview;
        private float castAt = -10;
        private bool previousCast;

        internal WorldArt3D(Transform parent, Camera mainCamera)
        {
            owner = parent;
            camera = mainCamera;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = .15f;
            camera.farClipPlane = 90;
            camera.allowHDR = false;
            camera.allowMSAA = true;

            previewCamera = new GameObject("Map preview camera").AddComponent<Camera>();
            previewCamera.transform.SetParent(owner, false);
            previewCamera.enabled = false;
            previewCamera.clearFlags = CameraClearFlags.Skybox;
            previewCamera.nearClipPlane = .15f;
            previewCamera.farClipPlane = 90;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;

            QualitySettings.shadowDistance = 24;
            QualitySettings.shadowCascades = 0;
            QualitySettings.antiAliasing = 2;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            sky = new Material(Resources.Load<Shader>("VanCanSky")) { name = "Van Can sky" };
            RenderSettings.skybox = sky;
            sunlight = MakeLight("Warm directional light");

            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            floatRed = MaterialFor(0xE34C3D, .33f);
            floatWhite = MaterialFor(0xF2E1BF, .44f);
        }

        internal Texture Preview(int map)
        {
            return map >= 0 && map < previews.Length ? previews[map] : null;
        }

        internal void Tick(Stage stage, int map, bool hadCast, bool striking, bool fighting, bool surging, int directionHint, int hookedFish, float tension, bool pulling, bool far,
            float distance, bool reducedMotion, int caughtFishIndex, int lakeSlot, LakeConnection.Peer[] lakePeers, Vector2 shorePosition, Vector2 shoreMotion)
        {
            bool stageChanged = previousStage != stage || (stage == Stage.Fishing && displayedMap != map);
            if (stageChanged)
            {
                SelectWorld(stage, map);
                previousStage = stage;
                previousCast = false;
            }

            float clock = reducedMotion ? 0 : Time.unscaledTime;
            Shader.SetGlobalFloat("_VanCanMotionTime", clock);
            if ((caughtFishIndex >= 0 || hookedFish >= 0) && catchDisplay == null) catchDisplay = new FishDisplay3D(owner);
            switch (stage)
            {
                case Stage.Lobby:
                    float rideTime = reducedMotion ? 0 : Time.unscaledTime - arrivedAt;
                    lobbyFisher.PoseDriving(rideTime);
                    LobbyScenery3D.Animate(lobby, rideTime, reducedMotion);
                    vehicle.localPosition = parkedAt + Vector3.up * (.015f * Mathf.Sin(rideTime * 13f));
                    break;
                case Stage.Character:
                    profileFisher.Pose(clock, false, false, false);
                    break;
                case Stage.Fishing:
                    shoreFisher.Root.localPosition = FishingScenery3D.ShorePosition(shorePosition, map);
                    var walking = shoreMotion.sqrMagnitude > .000001f;
                    var direction = new Vector3(-shoreMotion.x, 0, shoreMotion.y);
                    shoreFisher.Root.localRotation = walking ? Quaternion.LookRotation(direction) : Quaternion.Euler(0, 90, 0);
                    Vector3 follow = Vector3.forward * (shorePosition.y - 1);
                    SetCamera(camera, new Vector3(.67f, 2.90f, -6.50f) + follow,
                        new Vector3(.95f, 1.00f, 2.55f) + follow, 49f);
                    UpdateLakeFishers(lakeSlot, lakePeers, reducedMotion);
                    UpdateFishing(clock, hadCast, striking, fighting, surging, directionHint, tension, pulling, far, distance, reducedMotion, walking);
                    break;
            }
            if (hookedFish >= 0 && wake != null && wake.enabled)
                catchDisplay.ShowStruggling(hookedFish, bobber.position, clock, surging);
            else catchDisplay?.Show(camera, caughtFishIndex, clock);
        }

        internal void BuildNextPreview()
        {
            if (nextPreview >= previews.Length) return;
            int index = nextPreview++;
            Transform active = CurrentRoot();
            if (active != null) active.gameObject.SetActive(false);

            Transform previewRoot = World("Map preview");
            try
            {
                FishingScenery3D.Build(previewRoot, index);
                SetLighting(Stage.Fishing, index);
                SetCamera(previewCamera, PreviewPositions[index], PreviewTargets[index], 49);
                var image = new RenderTexture(480, 240, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Map preview " + index,
                    filterMode = FilterMode.Bilinear
                };
                previews[index] = image;
                previewCamera.targetTexture = image;
                previewCamera.Render();
            }
            finally
            {
                previewCamera.targetTexture = null;
                previewRoot.gameObject.SetActive(false);
                Object.Destroy(previewRoot.gameObject);
                if (active != null) active.gameObject.SetActive(true);
                SetLighting(previousStage ?? Stage.Lobby, displayedMap);
            }
        }

        internal void Release()
        {
            ReleaseLakeFishers();
            catchDisplay?.Release();
            lobbyFisher?.Release();
            profileFisher?.Release();
            shoreFisher?.Release();
            foreach (RenderTexture image in previews)
            {
                if (image == null) continue;
                image.Release();
                Object.Destroy(image);
            }
            if (RenderSettings.skybox == sky) RenderSettings.skybox = null;
            Object.Destroy(sky);
            Object.Destroy(lineMaterial);
            Object.Destroy(floatRed);
            Object.Destroy(floatWhite);
        }

        private void SelectWorld(Stage stage, int map)
        {
            if (lobby != null) lobby.gameObject.SetActive(false);
            if (waterWorld != null) waterWorld.gameObject.SetActive(false);
            if (characterStage != null) characterStage.gameObject.SetActive(false);
            SetLighting(stage, map);
            camera.clearFlags = stage == Stage.Lobby ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            if (stage == Stage.Lobby) camera.backgroundColor = Hue(0x85A9B2);

            switch (stage)
            {
                case Stage.Lobby:
                    if (lobby == null)
                    {
                        lobby = World("Lobby road");
                        Transform mount = LobbyScenery3D.Build(lobby);
                        vehicle = mount.parent;
                        parkedAt = vehicle.localPosition;
                        lobbyFisher = FisherModel3D.Create(mount);
                        lobbyFisher.Root.localRotation = Quaternion.Euler(0, 90, 0);
                    }
                    lobby.gameObject.SetActive(true);
                    arrivedAt = Time.unscaledTime;
                    SetCamera(camera, new Vector3(4.02f, 2.00f, -5.56f), new Vector3(1.26f, 1.08f, .25f), 33f);
                    break;
                case Stage.Character:
                    if (characterStage == null)
                    {
                        characterStage = World("Fisher profile");
                        profileFisher = FisherModel3D.Create(characterStage);
                        profileFisher.Root.rotation = Quaternion.Euler(0, 160, 0);
                        Primitive(PrimitiveType.Cylinder, characterStage, "Display plinth", new Vector3(0, -.085f, 0),
                            new Vector3(1.48f, .08f, 1.48f), floatRed);
                    }
                    characterStage.gameObject.SetActive(true);
                    SetCamera(camera, new Vector3(.7f, 1.65f, -4.8f), new Vector3(1.05f, .91f, 0), 41f);
                    break;
                case Stage.Fishing:
                    if (waterWorld == null || displayedMap != map)
                    {
                        if (waterWorld != null)
                        {
                            ReleaseLakeFishers();
                            shoreFisher.Release();
                            Object.Destroy(waterWorld.gameObject);
                        }
                        waterWorld = World("Fishing shore " + map);
                        FishingScenery3D.Build(waterWorld, map);
                        shoreFisher = FisherModel3D.Create(waterWorld);
                        shoreFisher.Root.localPosition = new Vector3(-3.25f, .28f, 1f);
                        shoreFisher.Root.localRotation = Quaternion.Euler(0, 90, 0);
                        bobber = new GameObject("Fishing float").transform;
                        bobber.SetParent(waterWorld, false);
                        Primitive(PrimitiveType.Sphere, bobber, "Float top", new Vector3(0, .033f, 0),
                            new Vector3(.14f, .11f, .14f), floatRed);
                        Primitive(PrimitiveType.Sphere, bobber, "Float base", new Vector3(0, -.01f, 0),
                            new Vector3(.137f, .065f, .137f), floatWhite);
                        Primitive(PrimitiveType.Cylinder, bobber, "Float stem", new Vector3(0, .102f, 0),
                            new Vector3(.035f, .045f, .035f), floatWhite);
                        line = new GameObject("Fishing line").AddComponent<LineRenderer>();
                        line.transform.SetParent(waterWorld, false);
                        line.useWorldSpace = true;
                        line.positionCount = 11;
                        line.startWidth = .019f;
                        line.endWidth = .012f;
                        line.sharedMaterial = lineMaterial;
                        line.startColor = new Color(.82f, .88f, .81f, .95f);
                        line.endColor = new Color(.98f, .92f, .71f, .8f);
                        line.shadowCastingMode = ShadowCastingMode.Off;
                        line.receiveShadows = false;
                        wake = new GameObject("Fish wake").AddComponent<LineRenderer>();
                        wake.transform.SetParent(waterWorld, false);
                        wake.loop = true;
                        wake.positionCount = 28;
                        wake.sharedMaterial = lineMaterial;
                        wake.shadowCastingMode = ShadowCastingMode.Off;
                        wake.receiveShadows = false;
                        displayedMap = map;
                    }
                    waterWorld.gameObject.SetActive(true);
                    SetCamera(camera, new Vector3(.67f, 2.90f, -6.50f), new Vector3(.95f, 1.00f, 2.55f), 49f);
                    break;
            }
        }

        private void UpdateFishing(float clock, bool hadCast, bool striking, bool fighting, bool surging, int directionHint, float tension, bool pulling, bool far, float distance, bool reducedMotion, bool walking)
        {
            if (hadCast && !previousCast) castAt = Time.unscaledTime;
            previousCast = hadCast;
            float castProgress = reducedMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - castAt) / .40f);
            shoreFisher.Pose(clock, !walking, hadCast && castProgress < 1, pulling || striking || surging, walking && !reducedMotion);
            bobber.gameObject.SetActive(hadCast);
            line.enabled = hadCast;
            bool danger = tension >= 80;
            line.startColor = danger ? Hue(0xFF5544) : new Color(.82f, .88f, .81f, .95f);
            line.endColor = danger ? Hue(0xFF7B56) : new Color(.98f, .92f, .71f, .8f);
            line.widthMultiplier = danger ? 1.5f : 1;
            wake.enabled = hadCast && (striking || fighting) && castProgress >= 1;
            if (!hadCast) return;

            float drift = reducedMotion ? 0 : Mathf.Sin(clock * (surging ? 14 : striking || fighting ? 8 : 2.1f));
            float sweep = fighting ? (surging ? .48f : .22f) : .08f;
            Vector3 target = new Vector3(Mathf.Lerp(-1.15f, far ? 7.4f : 5.55f, Mathf.Clamp01(distance / 88f)),
                .08f + drift * (surging ? .13f : striking || fighting ? .09f : .022f),
                shoreFisher.Root.localPosition.z + .58f + directionHint * .32f + drift * sweep);
            Vector3 source = shoreFisher.RodTip.position;
            Vector3 animated = Vector3.Lerp(source, target, castProgress);
            animated.y += Mathf.Sin(castProgress * Mathf.PI) * .57f;
            bobber.position = animated;
            if (wake.enabled)
            {
                float expansion = reducedMotion ? .45f : Mathf.Repeat(clock * (surging ? 2.5f : 1.6f), 1);
                float radius = .16f + expansion * (surging ? .74f : .42f);
                wake.widthMultiplier = surging ? .042f : .026f;
                wake.startColor = wake.endColor = new Color(.77f, .97f, .94f, 1 - expansion * .84f);
                for (int point = 0; point < wake.positionCount; point++)
                {
                    float angle = point * (2 * Mathf.PI / wake.positionCount);
                    wake.SetPosition(point, new Vector3(animated.x + Mathf.Cos(angle) * radius,
                        .032f, animated.z + Mathf.Sin(angle) * radius * .7f));
                }
            }
            for (int point = 0; point < line.positionCount; point++)
            {
                float t = point / (line.positionCount - 1f);
                Vector3 position = Vector3.Lerp(source, animated + Vector3.up * .13f, t);
                position.y -= (pulling || surging ? .05f : .23f) * Mathf.Sin(t * Mathf.PI);
                line.SetPosition(point, position);
            }
        }

        private void SetLighting(Stage stage, int index)
        {
            bool city = stage == Stage.Lobby;
            bool profile = stage == Stage.Character;
            int palette = city || profile ? 0 : Mathf.Clamp(index, 0, 5) + 1;
            sky.SetColor("_Top", Hue(Skies[palette, 0]));
            sky.SetColor("_Horizon", Hue(Skies[palette, 1]));
            sky.SetColor("_Ground", Hue(Skies[palette, 2]));
            sky.SetColor("_SunColor", Hue(Skies[palette, 3]));
            sky.SetFloat("_Night", profile ? 1 : 0);
            sky.SetVector("_SunDirection", new Vector4(.49f, .24f, .83f, 0));

            RenderSettings.fog = !profile;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hue(Skies[palette, 2]);
            RenderSettings.fogStartDistance = city ? 13 : 15;
            RenderSettings.fogEndDistance = city ? 53 : 58;
            RenderSettings.ambientSkyColor = Hue(city ? 0xA7B5D3 : 0xB9C9D3);
            RenderSettings.ambientEquatorColor = Hue(city ? 0x6D7C9A : 0x9AA9AA);
            RenderSettings.ambientGroundColor = Hue(city ? 0x514C64 : 0x69746C);
            sunlight.transform.rotation = Quaternion.Euler(city ? 39 : 47, city ? -28 : -37, 0);
            sunlight.color = Hue(city ? 0xFFD5A3 : 0xFFE3B4);
            sunlight.intensity = city ? 1.18f : 1.33f;
            sunlight.shadows = LightShadows.Hard;
            sunlight.shadowStrength = city ? .65f : .68f;
            sunlight.shadowBias = .07f;
            sunlight.shadowNormalBias = .36f;
            sunlight.shadowResolution = LightShadowResolution.Medium;
            RenderSettings.sun = sunlight;
            Shader.SetGlobalColor("_VanCanSkyLight", Hue(city ? 0x9CADD1 : 0xB4C7CD));
            Shader.SetGlobalColor("_VanCanGroundLight", Hue(city ? 0x5F6985 : 0x7F938A));
            Shader.SetGlobalColor("_VanCanFill", Hue(city ? 0x465D8A : 0x526E78));
            Vector3 fillDirection = new Vector3(.62f, .42f, .58f).normalized;
            Shader.SetGlobalVector("_VanCanFillDirection", fillDirection);
        }

        private Transform CurrentRoot()
        {
            switch (previousStage)
            {
                case Stage.Lobby: return lobby;
                case Stage.Fishing: return waterWorld;
                case Stage.Character: return characterStage;
                default: return null;
            }
        }

        private Transform World(string name)
        {
            var world = new GameObject(name).transform;
            world.SetParent(owner, false);
            return world;
        }

        private Light MakeLight(string name)
        {
            var light = World(name).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            return light;
        }

        private static void SetCamera(Camera view, Vector3 position, Vector3 aim, float fov)
        {
            view.orthographic = false;
            view.fieldOfView = fov;
            view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position, Vector3.up));
        }

        private static Material MaterialFor(int colour, float smoothness)
        {
            var material = new Material(WorldArt3D.LitShader);
            material.color = Hue(colour);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static void Primitive(PrimitiveType shape, Transform parent, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(shape);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(item.GetComponent<Collider>());
        }

        private static Color Hue(int h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);

        private static readonly Vector3[] PreviewPositions =
        {
            new Vector3(1.8f, 4.3f, -8.0f), new Vector3(-3.4f, 3.5f, -6.0f),
            new Vector3(5.8f, 3.3f, -6.3f), new Vector3(5.1f, 3.7f, -4.6f),
            new Vector3(-4.4f, 4.2f, -6.2f), new Vector3(2.4f, 2.9f, -6.6f)
        };

        private static readonly Vector3[] PreviewTargets =
        {
            new Vector3(-.3f, 1.3f, 4.4f), new Vector3(1.9f, 1.45f, 8.0f),
            new Vector3(9.6f, 1.50f, 11f), new Vector3(2.5f, 2.1f, 15f),
            new Vector3(-2.8f, 1.9f, 6f), new Vector3(1.4f, 2.1f, 9.7f)
        };

        private static readonly int[,] Skies =
        {
            { 0x448DC1, 0xC5D9D3, 0xAAC0B2, 0xFFF0C2 },
            { 0x5599B1, 0xE5C99C, 0xACC3BD, 0xFFE2A5 },
            { 0x478CAC, 0xD9DAC0, 0x95B6BC, 0xFFF1BF },
            { 0x639DAA, 0xF5D4A2, 0xCFBEA4, 0xFFE5AE },
            { 0x647B9C, 0xBDC9C7, 0x9DAEB8, 0xECE5CB },
            { 0x8782AB, 0xF1C79B, 0xC3A690, 0xFFD692 },
            { 0x716AAB, 0xEFC3AC, 0xBDACBB, 0xFFCD9A }
        };
    }
}
