using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame : MonoBehaviour
    {
        private enum View { Lobby, Maps, Prepare, Fishing, Result, Character, Rods, Inventory, FishDetail, Wallet, Settings }

        private const string SaveKey = "VanCan.LocalProfile.v1";
        private const string SettingsKey = "VanCan.LocalSettings.v1";
        private const float Width = 1600f;
        private const float Height = 900f;

        private static readonly Color Ink = ColorHex(0x091A27);
        private static readonly Color Panel = ColorHex(0x102B3B);
        private static readonly Color PanelLight = ColorHex(0x17394B);
        private static readonly Color Border = ColorHex(0x285065);
        private static readonly Color White = ColorHex(0xF1F7F5);
        private static readonly Color Muted = ColorHex(0xAAC5CE);
        private static readonly Color Accent = ColorHex(0x65E6BD);
        private static readonly Color Gold = ColorHex(0xFFCE75);
        private static readonly Color Red = ColorHex(0xFF8D82);
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        private static readonly string[] Biomes =
        {
            "Nước lặng", "Dòng sông", "Ven biển", "Dòng xiết", "Lá mùa thu", "Nước sâu"
        };

        [Serializable]
        private class Options
        {
            public bool Music = true;
            public bool Sound = true;
            public bool Vibration = true;
            public bool ReducedMotion;
        }

        private readonly System.Random random = new System.Random();
        private PlayerState player;
        private OfflineProfileStore store;
        private OfflineProfile pendingSave;
        private Action afterWrite;
        private string backupDate;
        private string writeTitle;
        private bool loadFailed;
        private bool backupAvailable;
        private bool confirmBackup;
        private bool resumeRequired;
        private bool focused = true;
        private bool inBackground;
        private bool clockSuspended;
        private bool clockNeedsCheckpoint;
        private bool keyboardHolding;
        private double fightSinceCheckpoint;
        private Options options;
        private View view;
        private View rodsBack = View.Lobby;
        private View walletBack = View.Lobby;
        private FishingRound round;
        private RoundPhase lastPhase;
        private int mapIndex;
        private int levelAtCast;
        private int rodIndex;
        private bool farCast;
        private bool holding;
        private bool abandonDialog;
        private bool sellAllDialog;
        private bool showCollection;
        private int sellIndex = -1;
        private int quantity = 1;
        private Vector2 inventoryScroll;
        private string notice;
        private float noticeUntil;
        private float nextEnergyUpdate;
        private WorldArt3D world;
        private Font font;
        private GUIStyle title, heading, body, small, number, label, center, cardTitle, buttonText;
        private AudioSource effectsSource, musicSource;
        private AudioClip tap, bite, success, ambient, lobbyMusic;
        private Texture2D lobbyIconAtlas, lobbyShade;
        private float lobbyGutter;
        private GUIStyle lobbyTitle, lobbyMenuTitle, lobbyButtonTitle;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.simulateMouseWithTouches = true;
            options = ReadSave(SettingsKey, new Options());
            store = new OfflineProfileStore(Path.Combine(Application.persistentDataPath, "profile.json"));
            LoadPlayer();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            world = new WorldArt3D(transform, Camera.main);
            lobbyIconAtlas = Resources.Load<Texture2D>("LobbyHud");
            lobbyShade = CreateLobbyShade();
            SetupAudio();
        }

        private static T ReadSave<T>(string key, T fallback) where T : class
        {
            try
            {
                string data = PlayerPrefs.GetString(key, "");
                return string.IsNullOrEmpty(data) ? fallback : JsonUtility.FromJson<T>(data) ?? fallback;
            }
            catch (ArgumentException)
            {
                return fallback;
            }
        }

        private void LoadPlayer()
        {
            loadFailed = false;
            backupAvailable = false;
            confirmBackup = false;
            try
            {
                OfflineProfile saved = store.Load();
                if (saved == null)
                {
                    string legacy = PlayerPrefs.GetString(SaveKey, "");
                    PlayerState initial = string.IsNullOrEmpty(legacy)
                        ? new PlayerState()
                        : JsonUtility.FromJson<PlayerState>(legacy);
                    if (initial == null) throw new InvalidDataException("Legacy profile is empty.");
                    initial.Normalize();
                    ApplyProfile(new OfflineProfile { Player = initial });
                    SavePlayer();
                }
                else
                {
                    ApplyProfile(saved);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Không đọc được hồ sơ câu cá. {error.Message}");
                loadFailed = true;
                try
                {
                    OfflineProfile backup = store.LoadBackup();
                    if (backup != null)
                    {
                        if (backup.Round != null) FishingRound.Restore(backup.Player, backup.Round);
                        backupDate = new DateTime(backup.SavedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("g", Vietnamese);
                        backupAvailable = true;
                    }
                }
                catch (Exception backupError)
                {
                    backupAvailable = false;
                    Debug.LogWarning($"Không đọc được hồ sơ dự phòng. {backupError.Message}");
                }
            }
        }

        private void ApplyProfile(OfflineProfile saved)
        {
            if (saved.Player == null) throw new InvalidDataException("Profile has no player.");
            FishingRound restored = saved.Round != null ? FishingRound.Restore(saved.Player, saved.Round) : null;
            player = saved.Player;
            round = !saved.ResultSeen ? restored : null;
            if (round != null)
            {
                mapIndex = round.MapIndex;
                farCast = round.FarCast;
                lastPhase = round.Phase;
                levelAtCast = FishingRules.LevelForXp(Math.Max(0, player.Xp - round.XpGained));
            }
            resumeRequired = round != null && !round.IsFinished;
            fightSinceCheckpoint = 0;
            FishingRules.RefreshEnergy(player);
            clockSuspended = !focused || inBackground;
            if (clockSuspended) FishingRules.PauseEnergyClock(player);
            view = View.Lobby;
        }

        private void SavePlayer(Action onSaved = null, string failureTitle = "Chưa lưu được tiến trình")
        {
            if (pendingSave != null || loadFailed || player == null) return;
            if (!clockSuspended) FishingRules.RefreshEnergy(player);
            pendingSave = new OfflineProfile
            {
                Player = SnapshotPlayer(),
                Round = round?.CreateCheckpoint()
            };
            writeTitle = failureTitle;
            afterWrite = onSaved;
            RetrySave();
        }

        private void RetrySave()
        {
            if (pendingSave == null) return;
            try
            {
                store.Save(pendingSave);
            }
            catch (Exception error)
            {
                holding = false;
                keyboardHolding = false;
                if (view == View.Fishing && round != null && !round.IsFinished) resumeRequired = true;
                Debug.LogWarning($"Không ghi được hồ sơ câu cá. {error.Message}");
                return;
            }

            pendingSave = null;
            fightSinceCheckpoint = 0;
            Action saved = afterWrite;
            afterWrite = null;
            saved?.Invoke();
            if (!clockNeedsCheckpoint) return;
            clockNeedsCheckpoint = false;
            SavePlayer();
        }

        private PlayerState SnapshotPlayer()
        {
            return JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(player));
        }

        private void SaveOptions()
        {
            PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(options));
            PlayerPrefs.Save();
            UpdateMusic();
        }

        private void OnApplicationPause(bool paused)
        {
            inBackground = paused;
            ApplyLifecycle();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            ApplyLifecycle();
        }

        private void OnApplicationQuit()
        {
            if (pendingSave != null) RetrySave();
            else if (player != null && !loadFailed) SavePlayer();
        }

        private void ApplyLifecycle()
        {
            if (player == null || loadFailed) return;
            bool inactive = !focused || inBackground;
            if (inactive == clockSuspended) return;
            clockSuspended = inactive;
            if (inactive)
            {
                holding = false;
                keyboardHolding = false;
                abandonDialog = false;
                if (round != null && !round.IsFinished) resumeRequired = true;
                FishingRules.PauseEnergyClock(player);
            }
            else
            {
                FishingRules.ResumeEnergyClock(player);
            }

            if (pendingSave == null) SavePlayer();
            else clockNeedsCheckpoint = true;
        }

        private void OnDestroy()
        {
            lake?.Dispose();
            world?.Release();
            if (lobbyShade != null) Destroy(lobbyShade);
            foreach (AudioClip clip in new[] { tap, bite, success, ambient })
                if (clip != null) Destroy(clip);
        }

        private void SetupAudio()
        {
            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.32f;

            tap = MakeTone("Tap", 0.12f, 440f, 660f);
            bite = MakeTone("Bite", 0.32f, 640f, 970f);
            success = MakeTone("Catch", 0.65f, 330f, 660f);

            const int sampleRate = 16000;
            float[] samples = new float[sampleRate * 8];
            double[] notes = { 146.75, 220.0, 293.625, 329.625 };
            for (int index = 0; index < samples.Length; index++)
            {
                double time = (double)index / sampleRate;
                double swell = 0.54 + 0.24 * Math.Sin(time * Math.PI / 4);
                foreach (double note in notes)
                    samples[index] += (float)(0.032 * swell * Math.Sin(time * note * 2 * Math.PI));
            }
            ambient = AudioClip.Create("Bến Sông", samples.Length, 1, sampleRate, false);
            ambient.SetData(samples, 0);
            lobbyMusic = Resources.Load<AudioClip>("LobbyMusic");
            UpdateMusic();
        }

        private void UpdateMusic()
        {
            AudioClip desired = view == View.Prepare || view == View.Fishing || view == View.Result
                ? ambient : lobbyMusic ?? ambient;
            if (musicSource.clip != desired)
            {
                musicSource.Stop();
                musicSource.clip = desired;
                musicSource.volume = desired == lobbyMusic ? .34f : .32f;
            }
            if (options.Music && focused && !inBackground)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else if (musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        private static AudioClip MakeTone(string name, float duration, float low, float high)
        {
            const int sampleRate = 16000;
            float[] samples = new float[(int)(sampleRate * duration)];
            for (int index = 0; index < samples.Length; index++)
            {
                float progress = (float)index / samples.Length;
                float amplitude = Mathf.Min(progress * 18f, 1f) * Mathf.Pow(1f - progress, 2);
                float frequency = progress < 0.42f ? low : high;
                samples[index] = Mathf.Sin(2 * Mathf.PI * index * frequency / sampleRate) * amplitude * 0.22f;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip)
        {
            if (options.Sound) effectsSource.PlayOneShot(clip);
        }

        private void Update()
        {
            if (loadFailed || pendingSave != null || player == null || !focused || inBackground) return;
            if (Time.unscaledTime >= nextEnergyUpdate)
            {
                nextEnergyUpdate = Time.unscaledTime + 1f;
                int energy = player.Energy;
                FishingRules.RefreshEnergy(player);
                if (energy != player.Energy)
                {
                    SavePlayer();
                    if (pendingSave != null) return;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape)) Back();

            UpdateLake();
            UpdateShoreMovement();
            if (view != View.Fishing || round == null || round.IsFinished || resumeRequired) return;
            if (!Input.GetMouseButton(0)) holding = false;
            if (!Input.GetKey(KeyCode.Space)) keyboardHolding = false;
            if (!InModal && !lakePanel && Input.GetKeyDown(KeyCode.Space))
            {
                if (round.Phase == RoundPhase.Strike) Strike();
                else if (round.Phase == RoundPhase.Fight) keyboardHolding = true;
            }
            if (!InModal && !lakePanel)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) PullSide(-1);
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) PullSide(1);
                if (pendingSave != null || round.IsFinished) return;
                if (Input.GetKeyDown(KeyCode.Alpha1)) UseTechnique(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) UseTechnique(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) UseTechnique(2);
                else if (Input.GetKeyDown(KeyCode.E)) UseSkill();
            }
            if (pendingSave != null) return;

            double remaining = Math.Min(Time.unscaledDeltaTime, 0.12);
            while (remaining > 0 && !round.IsFinished && pendingSave == null)
            {
                double step = Math.Min(remaining, 0.02);
                int before = Mathf.CeilToInt((float)round.Health);
                round.Tick(step, !InModal && !lakePanel && (holding || keyboardHolding));
                RecordDamage(before);
                remaining -= step;
                if (round.IsFinished)
                {
                    CompleteRound();
                    return;
                }

                if (round.Phase != lastPhase) CommitPhase();
                else if (round.Phase == RoundPhase.Fight)
                {
                    fightSinceCheckpoint += step;
                    if (fightSinceCheckpoint >= 1.0) SavePlayer();
                }
            }
        }

        private void Strike()
        {
            if (round == null || round.Phase != RoundPhase.Strike) return;
            round.Strike();
            if (round.Phase != lastPhase) CommitPhase();
        }

        private void UseSkill()
        {
            if (round == null || !round.SkillAvailable) return;
            round.UseSkill();
            SavePlayer(failureTitle: "Chưa lưu được kỹ năng");
        }

        private void CommitPhase()
        {
            SavePlayer(() =>
            {
                lastPhase = round.Phase;
                if (round.Phase != RoundPhase.Strike) return;
                Play(bite);
#if UNITY_ANDROID || UNITY_IOS
                if (options.Vibration) Handheld.Vibrate();
#endif
            });
        }

        private void CompleteRound()
        {
            holding = false;
            abandonDialog = false;
            resumeRequired = false;
            SavePlayer(() =>
            {
                if (round.Phase == RoundPhase.Won) Play(success);
                lakePanel = false;
                view = View.Result;
            }, "Chưa lưu được kết quả");
        }

        private void ContinueRound()
        {
            if (round == null || !focused || inBackground) return;
            mapIndex = round.MapIndex;
            farCast = round.FarCast;
            if (round.IsFinished)
            {
                Go(View.Result);
                return;
            }
            holding = false;
            keyboardHolding = false;
            resumeRequired = false;
            Go(View.Fishing);
        }

        private void LeaveResult(View destination)
        {
            holding = false;
            if (!clockSuspended) FishingRules.RefreshEnergy(player);
            pendingSave = new OfflineProfile
            {
                Player = SnapshotPlayer(),
                Round = round.CreateCheckpoint(),
                ResultSeen = true
            };
            writeTitle = "Chưa lưu được trạng thái đã xem";
            afterWrite = () =>
            {
                round = null;
                Go(destination);
            };
            RetrySave();
        }

        private void LateUpdate()
        {
            UpdateMusic();
            WorldArt3D.Stage stage = view == View.Character ? WorldArt3D.Stage.Character
                : view == View.Fishing || view == View.Prepare || view == View.Result
                    ? WorldArt3D.Stage.Fishing : WorldArt3D.Stage.Lobby;
            bool inWater = view == View.Fishing && round != null && !round.IsFinished;
            int displayedCatch = view == View.Result && round != null && round.Phase == RoundPhase.Won
                ? round.FishIndex : -1;
            bool fighting = inWater && round.Phase == RoundPhase.Fight;
            world.Tick(stage, mapIndex, inWater, inWater && round.Phase == RoundPhase.Strike, fighting,
                fighting && round.FishSurging, fighting ? round.RequiredDirection : 0,
                fighting ? round.FishIndex : -1, fighting ? (float)round.Tension : 0,
                inWater && !InModal && !lakePanel && (holding || keyboardHolding), farCast,
                inWater ? (float)round.Distance : 0, options.ReducedMotion, displayedCatch, lakeSlot, lakePeers, shorePosition, shoreMotion);
            if ((view == View.Maps || view == View.FishDetail) && Time.frameCount % 4 == 0)
                world.BuildNextPreview();
            else if (view == View.Lobby && !InModal && Time.frameCount % 48 == 0)
                world.BuildNextPreview();
        }

        private void OnGUI()
        {
            EnsureStyles();
            Matrix4x4 original = GUI.matrix;
            Color originalColor = GUI.color;
            GUI.color = Color.white;
            bool showcase = view == View.Lobby || view == View.Prepare || view == View.Fishing ||
                view == View.Character || view == View.Result;
            Fill(new Rect(0, 0, Screen.width, Screen.height), showcase
                ? new Color(.027f, .058f, .09f, .06f) : new Color(.025f, .051f, .08f, .90f));
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            lobbyGutter = Mathf.Max(0f, (safe.width / scale - Width) * .5f);
            float x = safe.x + (safe.width - Width * scale) / 2f;
            float y = Screen.height - safe.yMax + (safe.height - Height * scale) / 2f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            int drawnView = (int)view;

            if (!loadFailed && player != null)
            switch (view)
            {
                case View.Lobby: DrawLobby(); break;
                case View.Maps: DrawMaps(); break;
                case View.Prepare: DrawPrepare(); break;
                case View.Fishing: DrawFishing(); break;
                case View.Result: DrawResult(); break;
                case View.Character: DrawCharacter(); break;
                case View.Rods: DrawRods(); break;
                case View.Inventory: DrawInventory(); break;
                case View.FishDetail: DrawFishDetail(); break;
                case View.Wallet: DrawWallet(); break;
                case View.Settings: DrawSettings(); break;
            }

            if (loadFailed) DrawLoadError();
            else if (pendingSave != null) DrawSaveError();
            else if (view == View.Fishing && resumeRequired) DrawResume();

            if (!InModal && drawnView == (int)view && !string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeUntil)
            {
                Frame(new Rect(472, 798, 656, 58), 16, Ink);
                Text(new Rect(492, 798, 616, 58), notice, center);
            }
            GUI.matrix = original;
            GUI.color = originalColor;
        }

        private void DrawLoadError()
        {
            drawingModal = true;
            Dim();
            Frame(new Rect(435, 247, 730, 410), 24, PanelLight);
            Text(new Rect(481, 279, 638, 64), confirmBackup ? "Dùng bản sao hồ sơ?" : "Chưa đọc được hồ sơ", heading);
            Text(new Rect(481, 360, 638, 106), confirmBackup
                ? $"Bản sao lưu lúc {backupDate} sẽ được dùng. Có thể mất tiến trình mới hơn."
                : "Tệp hiện tại được giữ lại. Thử đọc lại hoặc kiểm tra bản sao đã xác thực.", body, Muted);
            if (confirmBackup)
            {
                if (Action(new Rect(481, 544, 240, 63), "Hủy", Panel)) confirmBackup = false;
                if (Action(new Rect(751, 544, 368, 63), "Dùng bản sao", Accent))
                {
                    try
                    {
                        store.RestoreBackup();
                        LoadPlayer();
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning($"Chưa khôi phục được hồ sơ. {error.Message}");
                        confirmBackup = false;
                    }
                }
            }
            else
            {
                if (Action(new Rect(481, 544, 240, 63), "Thử lại", Accent)) LoadPlayer();
                if (backupAvailable && Action(new Rect(751, 544, 368, 63), "Chọn bản sao", Panel))
                    confirmBackup = true;
            }
            drawingModal = false;
        }

        private void DrawSaveError()
        {
            drawingModal = true;
            Dim();
            Frame(new Rect(435, 270, 730, 365), 24, PanelLight);
            Text(new Rect(481, 304, 638, 73), writeTitle, heading);
            Text(new Rect(481, 392, 638, 112), "Tiến trình đang tạm dừng. Kiểm tra dung lượng thiết bị rồi thử lưu lại.", body, Muted);
            if (Action(new Rect(481, 527, 255, 63), "Thử lại", Accent)) RetrySave();
            drawingModal = false;
        }

        private void DrawResume()
        {
            drawingModal = true;
            Dim();
            Frame(new Rect(468, 291, 664, 306), 24, PanelLight);
            Text(new Rect(502, 323, 596, 63), "Lượt câu đang tạm dừng", heading);
            Text(new Rect(502, 396, 596, 53), "Tiếp tục khi bạn sẵn sàng.", body, Muted);
            if (Action(new Rect(502, 492, 270, 62), "Tiếp tục", Accent, focused && !inBackground)) ContinueRound();
            if (Action(new Rect(793, 492, 303, 62), "Về sảnh", Panel)) Go(View.Lobby);
            drawingModal = false;
        }

        private static readonly Color LobbyInk = new Color(.035f, .100f, .13f, .86f);
        private static readonly Color LobbyCream = ColorHex(0xFFE6B2);
        private static readonly Color LobbyMint = ColorHex(0xCCEDB1);

        private void DrawLobby()
        {
            float left = 48 - lobbyGutter;
            float right = 1552 + lobbyGutter;
            if (lakePanel)
            {
                if (Action(new Rect(1256, 117, 263, 52), "Đóng chat", PanelLight)) lakePanel = false;
                DrawLakePanel();
                return;
            }
            if (Action(new Rect(right - 263, 117, 263, 52), "Tin nhắn", PanelLight))
                lakePanel = true;
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(-lobbyGutter - 48, 0, 650, Height), lobbyShade);

            int level = FishingRules.LevelForXp(player.Xp);
            int start = FishingRules.ThresholdForLevel(level);
            int end = FishingRules.ThresholdForLevel(level + 1);
            Text(new Rect(left, 38, 580, 106), "Câu Cá Vạn Cân", lobbyTitle, LobbyCream);
            Fill(new Rect(left + 20, 144, 161, 3), LobbyCream, 1);
            string xp = end > start ? $"{Format(player.Xp - start)}/{Format(end - start)} XP" : "Tối đa";
            Text(new Rect(left + 20, 158, 385, 38), $"Cấp {level}   ·   {xp}", body, LobbyCream);
            Bar(new Rect(left + 21, 204, 320, 12),
                end > start ? (float)(player.Xp - start) / (end - start) : 1, LobbyMint);
            Text(new Rect(left + 20, 225, 390, 38), $"{Format(player.TotalKg)} kg đã bắt", body, LobbyCream);

            Rect toolbar = new Rect(right - 515, 38, 515, 65);
            Fill(toolbar, LobbyInk, 17);
            Text(new Rect(toolbar.x + 8, toolbar.y, 242, 65),
                $"Thể lực {player.Energy}/{FishingRules.MaxEnergy}", center, LobbyMint);
            Fill(new Rect(toolbar.x + 253, 52, 2, 37), LobbyCream);
            Rect coins = new Rect(toolbar.x + 259, toolbar.y, 175, 65);
            Text(coins, $"{Format(player.Coins)} xu", center, LobbyCream);
            if (LobbyClick(coins))
            {
                walletBack = View.Lobby;
                Go(View.Wallet);
                return;
            }
            Fill(new Rect(right - 77, 52, 2, 37), LobbyCream);
            Rect settings = new Rect(right - 73, toolbar.y, 73, 65);
            DrawSettingsIcon(settings.center);
            if (LobbyClick(settings))
            {
                Go(View.Settings);
                return;
            }

            if (LobbyMenu(new Rect(left, 282, 340, 104), 0, "Nhân vật", $"Cấp {player.CharacterLevel}", View.Character))
                return;
            if (LobbyMenu(new Rect(left, 405, 340, 104), 1, "Cần câu", FishingRules.Rods[player.RodIndex].Name, View.Rods))
                return;
            if (LobbyMenu(new Rect(left, 528, 340, 104), 2, "Kho cá", $"{Format(InventoryCount())} con trong kho", View.Inventory))
                return;

            bool canClaim = FishingRules.CheckInDay(DateTime.UtcNow) > player.LastCheckInDay;
            if (Action(new Rect(left, 657, 340, 59), canClaim ? "Điểm danh · +250 xu" : "Đã điểm danh hôm nay",
                PanelLight, canClaim) && FishingRules.ClaimCheckIn(player, DateTime.UtcNow))
                SavePlayer(() => Notice("Đã nhận 250 xu điểm danh"));

            Rect departure = new Rect(right - 418, 737, 418, 112);
            Text(new Rect(departure.x, 687, departure.width, 40),
                $"Đã mở {UnlockedCount()}/{FishingRules.Maps.Length} điểm câu", center, LobbyCream);
            if (lobbyIconAtlas != null)
                DrawLobbySprite(departure, 3);
            else
                Frame(departure, 36, ColorHex(0xA43B22), LobbyCream);
            Text(departure, "Đi câu cá", lobbyButtonTitle, LobbyCream);
            if (LobbyClick(departure))
            {
                Go(View.Maps);
                return;
            }

            if (round != null && Action(new Rect(right - 330, 620, 330, 53),
                    round.IsFinished ? "Xem kết quả" : "Tiếp tục lượt", LobbyInk, true, LobbyCream))
                ContinueRound();
        }

        private bool LobbyMenu(Rect item, int icon, string name, string subtitle, View destination)
        {
            if (!InModal && item.Contains(Event.current.mousePosition))
                Fill(item, LobbyInk, 10);
            Rect iconRect = new Rect(item.x + 1, item.y + 4, 117, 95);
            if (lobbyIconAtlas != null)
                DrawLobbySprite(iconRect, icon);
            Fill(new Rect(item.x + 129, item.y + 12, 1, 78), LobbyCream);
            Text(new Rect(item.x + 149, item.y + 7, 185, 48), name, lobbyMenuTitle, LobbyCream);
            Text(new Rect(item.x + 151, item.y + 56, 184, 35), subtitle, small, LobbyCream);
            if (!LobbyClick(item)) return false;

            if (destination == View.Rods)
            {
                rodsBack = View.Lobby;
                SelectRodsTab(player.RodIndex);
            }
            Go(destination);
            return true;
        }

        private bool LobbyClick(Rect rect)
        {
            if (InModal || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            Play(tap);
            return true;
        }

        private static Texture2D CreateLobbyShade()
        {
            const int size = 64;
            var blend = new Texture2D(size, 1, TextureFormat.RGBA32, false)
            {
                name = "Lobby HUD contrast",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int x = 0; x < size; x++)
                blend.SetPixel(x, 0, new Color(.018f, .084f, .125f, Mathf.SmoothStep(.91f, 0f, x / (size - 1f))));
            blend.Apply(false, true);
            return blend;
        }

        private void DrawLobbySprite(Rect rect, int icon)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect region = LobbySpriteRegions[icon];
            float aspect = region.width * lobbyIconAtlas.width / (region.height * lobbyIconAtlas.height);
            float width = Mathf.Min(rect.width, rect.height * aspect);
            float height = width / aspect;
            GUI.DrawTextureWithTexCoords(
                new Rect(rect.center.x - width / 2, rect.center.y - height / 2, width, height),
                lobbyIconAtlas, region, true);
        }

        private static readonly Rect[] LobbySpriteRegions =
        {
            LobbySprite(36, 385, 378, 632), LobbySprite(419, 369, 716, 631),
            LobbySprite(777, 376, 1075, 639), LobbySprite(1117, 443, 1530, 575)
        };

        private static Rect LobbySprite(int left, int top, int right, int bottom)
        {
            return new Rect(left / 1536f, (1024 - bottom) / 1024f,
                (right - left) / 1536f, (bottom - top) / 1024f);
        }

        private static void DrawSettingsIcon(Vector2 middle)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int tooth = 0; tooth < 8; tooth++)
            {
                float angle = tooth * Mathf.PI / 4f;
                Vector2 tip = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 17;
                Fill(new Rect(tip.x - 4, tip.y - 4, 8, 8), LobbyCream, 1);
            }
            Ellipse(middle.x, middle.y, 31, 31, LobbyCream);
            Ellipse(middle.x, middle.y, 12, 12, LobbyInk);
        }

        private void DrawMaps()
        {
            Header("Chọn điểm câu");
            int level = FishingRules.LevelForXp(player.Xp);
            Text(new Rect(51, 127, 1498, 39),
                $"Cấp hồ sơ {level}  ·  {UnlockedCount()} / {FishingRules.Maps.Length} điểm câu đã mở", body, Muted);

            for (int index = 0; index < FishingRules.Maps.Length; index++)
            {
                FishingMap map = FishingRules.Maps[index];
                Rect tile = new Rect(48 + index % 3 * 507, 187 + index / 3 * 320, 490, 297);
                bool unlocked = FishingRules.IsUnlocked(player, index);
                bool selected = Tile(tile);
                GUI.BeginGroup(new Rect(tile.x + 3, tile.y + 3, tile.width - 6, 176));
                MapPreview(new Rect(0, 0, tile.width - 6, 176), index);
                if (!unlocked) Fill(new Rect(0, 0, tile.width - 6, 176), new Color(0, 0.03f, 0.06f, 0.38f));
                GUI.EndGroup();
                Text(new Rect(tile.x + 22, tile.y + 187, tile.width - 44, 46), map.Name, heading);
                Text(new Rect(tile.x + 22, tile.y + 234, tile.width - 44, 36),
                    unlocked ? $"Đã mở  ·  {Biomes[index]}" : $"Mở ở cấp {map.Level}  ·  {Biomes[index]}", small, unlocked ? Accent : Gold);
                if (!selected) continue;
                mapIndex = index;
                farCast = false;
                Go(View.Prepare);
            }
        }

        private void DrawPrepare()
        {
            FishingMap map = FishingRules.Maps[mapIndex];
            FishingRod rod = FishingRules.Rods[player.RodIndex];
            bool unlocked = FishingRules.IsUnlocked(player, mapIndex);
            Header("Chi tiết điểm câu");
            Frame(new Rect(48, 508, 885, 305), 24, new Color(.025f, .075f, .101f, .91f));
            Text(new Rect(79, 527, 818, 66), map.Name, title);
            Text(new Rect(82, 597, 816, 62), map.Description, body, Muted);
            Fill(new Rect(81, 667, 820, 1), Border);
            Text(new Rect(82, 676, 813, 33), farCast ? "CÁ CÓ THỂ GẶP · XA BỜ" : "CÁ CÓ THỂ GẶP · GẦN BỜ", label, Accent);
            DrawMapCatchPreview();

            Frame(new Rect(988, 146, 564, 653), 22, Panel);
            Text(new Rect(1020, 173, 500, 59), unlocked ? "Chuẩn bị chuyến câu" : $"Mở ở cấp {map.Level}", heading, unlocked ? White : Gold);
            Text(new Rect(1020, 237, 495, 75), unlocked
                ? $"+{map.Xp} XP mỗi lần bắt thành công\n{FishingRules.EnergyPerCast} thể lực mỗi lượt thả"
                : $"Cấp hiện tại {FishingRules.LevelForXp(player.Xp)}. Tích XP ở các điểm câu đã mở.", body, Muted);
            if (!unlocked)
            {
                if (Action(new Rect(1020, 699, 500, 61), "Xem điểm câu khác", Accent)) Go(View.Maps);
                return;
            }

            Fill(new Rect(1020, 332, 500, 1), Border);
            Text(new Rect(1020, 359, 500, 31), "CẦN ĐANG TRANG BỊ", label, Muted);
            Text(new Rect(1020, 399, 500, 44), rod.Name, heading);
            if (Action(new Rect(1020, 460, 235, 50), "Đổi cần", PanelLight))
            {
                rodsBack = View.Prepare;
                SelectRodsTab(player.RodIndex);
                Go(View.Rods);
            }

            bool hasFarRange = rod.Range >= map.FarRange;
            if (!hasFarRange) farCast = false;
            Text(new Rect(1020, 537, 500, 34), "VỊ TRÍ THẢ", label, Muted);
            if (Action(new Rect(1020, 589, 236, 56), "Gần bờ", !farCast ? Accent : PanelLight)) farCast = false;
            if (Action(new Rect(1272, 589, 248, 56), "Xa bờ", farCast ? Accent : PanelLight, hasFarRange)) farCast = true;
            if (!hasFarRange)
                Text(new Rect(1020, 649, 500, 34), $"Tầm thả {map.FarRange} để câu xa bờ", small, Muted);
            bool energy = player.Energy >= FishingRules.EnergyPerCast;
            string enter = energy ? "Vào điểm câu" : "Vào hồ · Chưa đủ thể lực";
            if (round != null) enter = round.IsFinished ? "Xem kết quả trước" : "Tiếp tục lượt đang câu";
            if (Action(new Rect(1020, 715, 500, 58), enter, Accent))
            {
                if (round == null) Go(View.Fishing);
                else ContinueRound();
            }
        }

        private void DrawMapCatchPreview()
        {
            int firstFish = mapIndex * 4 + (farCast ? 1 : 0);
            for (int slot = 0; slot < 3; slot++)
            {
                int fishIndex = firstFish + slot;
                FishDef fish = FishingRules.Fish[fishIndex];
                float x = 80 + slot * 276;
                bool known = player.SeenFish[fishIndex] || player.Inventory[fishIndex] > 0;
                Fill(new Rect(x, 718, 262, 71), Panel, 10);
                DrawFish(x + 40, 754, .54f, known ? FishColor(fishIndex) : Border);
                Text(new Rect(x + 72, 721, 183, 35), known ? fish.Name : "Chưa khám phá", small);
                if (known)
                    Text(new Rect(x + 72, 756, 183, 27), $"{Format(fish.Kg)} kg", small, Muted);
            }
        }

        private void DrawFishing()
        {
            FishingMap map = FishingRules.Maps[mapIndex];
            Header(map.Name);
            DrawLakeEntry();
            if (lakePanel)
            {
                DrawLakePanel();
                return;
            }

            if (round == null)
            {
                DrawShoreJoystick();
                DrawCastMeter();
                return;
            }

            bool fight = round.Phase == RoundPhase.Fight;
            bool striking = round.Phase == RoundPhase.Strike;

            if (fight)
            {
                Frame(new Rect(437, 698, 570, 122), 20, Panel);
                Color tensionColor = round.Tension >= 80 ? Red : round.Tension >= 60 ? Gold : Accent;
                Gauge(new Rect(454, 708, 240, 96), "Độ căng", (float)round.Tension / 100f, tensionColor,
                    $"{Mathf.RoundToInt((float)round.Tension)}%");
                double meters = System.Math.Ceiling(round.Distance * 10) / 10;
                Gauge(new Rect(727, 708, 254, 96), "Cách bờ", (float)(round.Distance / round.MaxCastDistance), Accent,
                    $"{meters.ToString("0.0", Vietnamese)} m");
                int direction = round.RequiredDirection;
                if (RoundAction(new Rect(104, 693, 116, 116), "← Trái", direction < 0 ? Gold : PanelLight, direction != 0))
                    PullSide(-1);
                if (RoundAction(new Rect(241, 693, 116, 116), "Phải →", direction > 0 ? Gold : PanelLight, direction != 0))
                    PullSide(1);
                HoldRoundAction(MainFishingAction, "Kéo dây");
                DrawFightStatus();
            }
            else
            {
                Frame(new Rect(444, 730, 650, 75), 18, Panel);
                Text(new Rect(456, 735, 626, 64), striking ? "Cá cắn câu!" : "Chờ cá cắn", center, striking ? Gold : White);
                if (RoundAction(MainFishingAction, striking ? "Giật cần" : "Thu cần", striking ? Gold : Accent))
                {
                    if (striking) Strike();
                    else abandonDialog = true;
                }
            }

            if (abandonDialog && pendingSave == null && !resumeRequired)
            {
                drawingModal = true;
                Dim();
                Frame(new Rect(468, 291, 664, 306), 24, PanelLight);
                Text(new Rect(502, 323, 596, 63), "Dừng lượt câu?", heading);
                Text(new Rect(502, 396, 596, 53), $"Lượt này đã dùng {FishingRules.EnergyPerCast} thể lực.", body, Muted);
                if (Action(new Rect(502, 492, 270, 62), "Tiếp tục", Accent)) abandonDialog = false;
                if (Action(new Rect(793, 492, 303, 62), "Dừng lượt", Panel, true, Red))
                {
                    round.Abandon();
                    CompleteRound();
                }
                drawingModal = false;
            }
        }

        private void Gauge(Rect bounds, string name, float fraction, Color color, string value)
        {
            Text(new Rect(bounds.x, bounds.y, bounds.width, 32), name, small, Muted);
            Text(new Rect(bounds.x, bounds.y + 35, bounds.width, 29), value, body, color);
            Bar(new Rect(bounds.x, bounds.y + 77, bounds.width, 8), fraction, color);
        }

        private void DrawResult()
        {
            Header("Kết quả lượt câu");
            if (round == null)
            {
                Go(View.Maps);
                return;
            }

            bool won = round.Phase == RoundPhase.Won;
            Frame(new Rect(48, 249, 1000, 545), 28, new Color(.023f, .069f, .092f, .93f));
            string outcome = won ? "BẮT THÀNH CÔNG" : "LƯỢT CÂU KẾT THÚC";
            int levelNow = FishingRules.LevelForXp(player.Xp);
            if (won && levelNow > levelAtCast)
            {
                outcome = $"LÊN CẤP {levelNow}";
                foreach (FishingMap map in FishingRules.Maps)
                    if (map.Level > levelAtCast && map.Level <= levelNow) outcome += $"  ·  Đã mở {map.Name}";
            }
            Text(new Rect(85, 334, 926, 90), outcome, label, won ? Accent : Gold);
            Text(new Rect(85, 435, 926, 70), won ? round.Fish.Name : "Chưa bắt được cá", title);
            Text(new Rect(85, 536, 926, 70), won
                ? $"{Format(round.Fish.Kg)} kg  ·  +{Format(round.XpGained)} XP  ·  Cá đã vào kho"
                : (string.IsNullOrEmpty(round.Reason) ? "Hãy thử lại ở lượt sau." : round.Reason), body, Muted);
            if (Action(new Rect(85, 682, 243, 64), "Về sảnh", PanelLight)) LeaveResult(View.Lobby);
            if (Action(new Rect(345, 682, 279, 64), "Đổi điểm câu", PanelLight)) LeaveResult(View.Maps);
            if (Action(new Rect(649, 682, 362, 64), "Câu tiếp", Accent, player.Energy >= FishingRules.EnergyPerCast))
                LeaveResult(View.Fishing);
        }

        private void DrawCharacter()
        {
            Header("Nhân vật");
            Frame(new Rect(48, 669, 680, 130), 20, new Color(.025f, .075f, .101f, .88f));
            Text(new Rect(84, 678, 607, 66), "Câu thủ ven sông", heading);
            Text(new Rect(87, 744, 607, 40), "Đang trang bị", small, Accent);

            Frame(new Rect(761, 148, 791, 653), 24, Panel);
            Text(new Rect(796, 188, 715, 62), $"Cấp nhân vật {player.CharacterLevel}", heading);
            Text(new Rect(796, 265, 715, 97), "Tăng sức kéo sau mỗi cấp nhân vật.\nCấp hồ sơ quyết định điểm câu có thể vào.", body, Muted);
            Fill(new Rect(796, 389, 715, 1), Border);
            Text(new Rect(796, 420, 715, 52), "Giữ dây", heading);
            Text(new Rect(796, 477, 715, 78), "Kỹ năng hỗ trợ khi kéo cá. Dùng một lần mỗi lượt.", body, Muted);
            Text(new Rect(796, 565, 715, 49), player.CharacterLevel >= 7 ? "Đã mở kỹ năng" : "Mở ở cấp nhân vật 7", body, Accent);
            long cost = FishingRules.CharacterUpgradePrice(player.CharacterLevel);
            bool canUpgrade = cost > 0 && player.Coins >= cost;
            if (Action(new Rect(796, 701, 715, 61), cost > 0 ? $"Nâng cấp  ·  {Format(cost)} xu" : "Đã đạt cấp tối đa", Accent, canUpgrade))
            {
                if (FishingRules.UpgradeCharacter(player))
                {
                    SavePlayer(() => Notice($"Nhân vật lên cấp {player.CharacterLevel}"));
                }
            }
        }

        private void DrawSaleDialog()
        {
            drawingModal = true;
            Dim();
            Frame(new Rect(466, 250, 668, 400), 24, PanelLight);
            FishDef fish = sellAllDialog ? null : FishingRules.Fish[sellIndex];
            Text(new Rect(502, 282, 590, 66), sellAllDialog ? "Bán toàn bộ kho?" : "Bán cá", heading);
            Text(new Rect(502, 359, 590, 45), sellAllDialog ? $"{Format(InventoryCount())} con trong mọi nhóm" : fish.Name, body, Muted);
            if (!sellAllDialog)
            {
                if (Action(new Rect(504, 425, 73, 50), "−", Panel, quantity > 1)) quantity--;
                Text(new Rect(583, 427, 88, 47), Format(quantity), center);
                if (Action(new Rect(678, 425, 73, 50), "+", Panel, quantity < player.Inventory[sellIndex])) quantity++;
                if (Action(new Rect(777, 425, 146, 50), "Tất cả", Panel)) quantity = player.Inventory[sellIndex];
            }
            long value = sellAllDialog ? InventoryValue() : fish.Price * quantity;
            Text(new Rect(502, 483, 590, 49), $"Nhận {Format(value)} xu", heading, Gold);
            if (Action(new Rect(502, 557, 247, 62), "Hủy", Panel)) CloseSale();
            if (Action(new Rect(773, 557, 323, 62), "Xác nhận bán", Accent, value > 0))
            {
                long amount = sellAllDialog ? FishingRules.SellAll(player) : FishingRules.Sell(player, sellIndex, quantity);
                SavePlayer(() =>
                {
                    CloseSale();
                    if (amount > 0) Notice($"+{Format(amount)} xu");
                }, "Chưa lưu được giao dịch bán cá");
            }
            drawingModal = false;
        }

        private void CloseSale()
        {
            sellIndex = -1;
            sellAllDialog = false;
        }

        private void DrawWallet()
        {
            Header("Ví xu");
            Frame(new Rect(48, 147, 727, 330), 24, Panel);
            Frame(new Rect(802, 147, 750, 330), 24, Panel);
            Text(new Rect(83, 195, 655, 49), "SỐ DƯ HIỆN TẠI", label, Muted);
            Text(new Rect(83, 262, 655, 93), Format(player.Coins), number, Gold);
            Text(new Rect(85, 369, 655, 51), "xu có thể sử dụng", body, Muted);
            Text(new Rect(838, 195, 675, 49), "THỐNG KÊ BÁN CÁ", label, Muted);
            Text(new Rect(838, 262, 675, 93), Format(player.TotalEarned), number);
            Text(new Rect(840, 369, 673, 51), "xu đã nhận từ bán cá", body, Muted);
            Text(new Rect(51, 527, 1500, 64), "Bán cá trong kho để nhận xu.", heading);
            if (Action(new Rect(50, 630, 278, 62), "Mở kho cá", Accent)) Go(View.Inventory);
        }

        private void DrawSettings()
        {
            Header("Cài đặt");
            Frame(new Rect(296, 142, 1008, 666), 24, Panel);
            ToggleSetting(183, "Nhạc", "Nhạc nền khi chơi", ref options.Music);
            ToggleSetting(307, "Hiệu ứng âm thanh", "Âm báo cá cắn, nút bấm và bắt cá", ref options.Sound);
            ToggleSetting(431, "Rung", "Tín hiệu rung khi cá cắn trên thiết bị hỗ trợ", ref options.Vibration);
            ToggleSetting(555, "Giảm chuyển động", "Giảm chuyển động nền và phao", ref options.ReducedMotion);
            if (Action(new Rect(330, 712, 340, 56), "Đặt lại cài đặt", PanelLight))
            {
                options = new Options();
                SaveOptions();
                Notice("Đã đặt lại cài đặt");
            }
        }

        private void ToggleSetting(float y, string name, string description, ref bool value)
        {
            Text(new Rect(330, y, 720, 50), name, heading);
            Text(new Rect(331, y + 50, 700, 35), description, small, Muted);
            if (Action(new Rect(1116, y + 17, 150, 54), value ? "Bật" : "Tắt", value ? Accent : PanelLight))
            {
                value = !value;
                SaveOptions();
            }
            Fill(new Rect(330, y + 102, 936, 1), Border);
        }

        private void Header(string name, bool back = true)
        {
            if (back && Action(new Rect(48, 45, 136, 54), "‹  Quay lại", PanelLight)) Back();
            float textX = back ? 208 : 48;
            Text(new Rect(textX, 32, 850, 78), name, heading);
            Fill(new Rect(48, 116, 1504, 1), Border);

            Rect energy = new Rect(1126, 45, 179, 54);
            Frame(energy, 13, Panel);
            Text(energy, $"Thể lực {player.Energy}/{FishingRules.MaxEnergy}", center, Accent);
            Rect coins = new Rect(1320, 45, 232, 54);
            if (view == View.Wallet || view == View.Fishing || view == View.Result)
            {
                Frame(coins, 13, Panel);
                Text(coins, $"{Format(player.Coins)} xu", center, Gold);
            }
            else if (Action(coins, $"{Format(player.Coins)} xu  ›", Panel, true, Gold))
            {
                walletBack = view;
                Go(View.Wallet);
            }
        }

        private void Back()
        {
            if (loadFailed || pendingSave != null || (view == View.Fishing && resumeRequired)) return;
            if (sellAllDialog || sellIndex >= 0) { CloseSale(); return; }
            if (GearConfirmationOpen) { CloseGearConfirmation(); return; }
            if (abandonDialog) { abandonDialog = false; return; }
            if (lakePanel) { lakePanel = false; return; }
            if (view == View.Fishing && aimingCast) { aimingCast = false; return; }
            switch (view)
            {
                case View.Lobby: return;
                case View.Prepare: Go(View.Maps); return;
                case View.Fishing:
                    holding = false;
                    keyboardHolding = false;
                    if (round == null) Go(View.Prepare);
                    else if (!round.IsFinished) abandonDialog = true;
                    return;
                case View.Rods: Go(rodsBack); return;
                case View.FishDetail: BackToFishCatalog(); return;
                case View.Wallet: Go(walletBack); return;
                case View.Result: LeaveResult(View.Maps); return;
                default: Go(View.Lobby); return;
            }
        }

        private void Go(View destination)
        {
            if (destination != view) lakePanel = false;
            if (destination == View.Prepare || destination == View.Lobby) shorePosition = new Vector2(.95f, 1);
            aimingCast = false;
            shoreMotion = Vector2.zero;
            joystickFinger = NoJoystick;
            if (destination != View.Fishing && destination != View.Result) LeaveLake();
            view = destination;
            castClock = Time.unscaledTime;
            holding = false;
            keyboardHolding = false;
            notice = null;
            if (destination == View.Inventory) ResetFishCatalog();
        }

        private void Notice(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + 2.8f;
        }

        private long InventoryCount()
        {
            long total = 0;
            foreach (int amount in player.Inventory) total += amount;
            return total;
        }

        private long InventoryValue()
        {
            long result = 0;
            for (int index = 0; index < player.Inventory.Length; index++)
                result += FishingRules.Fish[index].Price * player.Inventory[index];
            return result;
        }

        private int UnlockedCount()
        {
            int count = 0;
            for (int index = 0; index < FishingRules.Maps.Length; index++)
                if (FishingRules.IsUnlocked(player, index)) count++;
            return count;
        }

        private void EnsureStyles()
        {
            if (title != null) return;
            title = Style(58, FontStyle.Bold);
            heading = Style(37, FontStyle.Bold);
            cardTitle = Style(28, FontStyle.Bold);
            body = Style(28, FontStyle.Normal);
            small = Style(23, FontStyle.Normal);
            label = Style(21, FontStyle.Bold);
            number = Style(66, FontStyle.Bold);
            center = Style(23, FontStyle.Bold, TextAnchor.MiddleCenter);
            buttonText = Style(25, FontStyle.Bold, TextAnchor.MiddleCenter);
            lobbyTitle = Style(61, FontStyle.BoldAndItalic);
            lobbyMenuTitle = Style(32, FontStyle.BoldAndItalic);
            lobbyButtonTitle = Style(44, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter);
        }

        private GUIStyle Style(int size, FontStyle style, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            GUIStyle result = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = size,
                fontStyle = style,
                alignment = alignment,
                padding = new RectOffset(),
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            result.normal.textColor = Color.white;
            return result;
        }

        private static void Text(Rect rect, string value, GUIStyle style, Color? color = null)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color ?? White;
            GUI.Label(rect, value, style);
            GUI.contentColor = previous;
        }

        private bool InModal
        {
            get { return loadFailed || pendingSave != null || abandonDialog || GearConfirmationOpen || sellAllDialog || sellIndex >= 0 || (view == View.Fishing && resumeRequired); }
        }

        private bool drawingModal;

        private bool Tile(Rect rect, bool active = false)
        {
            bool hovered = !InModal && rect.Contains(Event.current.mousePosition);
            Frame(rect, 19, hovered ? PanelLight : Panel, active ? Accent : Border);
            if (InModal || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            Play(tap);
            return true;
        }

        private bool Action(Rect rect, string caption, Color background, bool enabled = true, Color? foreground = null)
        {
            bool canClick = enabled && (!InModal || drawingModal);
            bool hovered = canClick && rect.Contains(Event.current.mousePosition);
            Color color = enabled ? background : PanelLight;
            Fill(rect, hovered ? Color.Lerp(color, White, 0.14f) : color, 12);
            Color textColor = foreground ?? (color == Accent || color == Gold ? Ink : White);
            Text(rect, caption, buttonText, enabled ? textColor : Muted);
            if (!canClick || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            Play(tap);
            return true;
        }

        private static void Frame(Rect rect, float radius, Color color, Color? outline = null)
        {
            Fill(rect, outline ?? Border, radius);
            Fill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), color, Mathf.Max(radius - 2, 0));
        }

        private static void Bar(Rect rect, float amount, Color fill)
        {
            Fill(rect, Ink, rect.height * 0.5f);
            float width = Mathf.Clamp01(amount) * rect.width;
            if (width > 0) Fill(new Rect(rect.x, rect.y, width, rect.height), fill, Mathf.Min(width, rect.height) * 0.5f);
        }

        private static void Dim()
        {
            Fill(new Rect(0, 0, Width, Height), new Color(0, 0, 0, 0.76f));
        }

        private static void Fill(Rect rect, Color color, float radius = 0)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        private static void Line(Vector2 start, Vector2 end, Color color, float width)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 delta = end - start;
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            Fill(new Rect(start.x, start.y - width * 0.5f, delta.magnitude, width), color, width * 0.5f);
            GUI.matrix = previous;
        }

        private static void Ellipse(float x, float y, float width, float height, Color color)
        {
            Fill(new Rect(x - width * 0.5f, y - height * 0.5f, width, height), color, Mathf.Min(width, height) * 0.5f);
        }

        private static Color ColorHex(int value)
        {
            return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        }

        private static string Format(long value)
        {
            return value.ToString("N0", Vietnamese);
        }

        private void MapPreview(Rect rect, int index)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture preview = world.Preview(index);
            if (preview != null) GUI.DrawTexture(rect, preview, ScaleMode.ScaleAndCrop);
            else Fill(rect, PanelLight);
        }

        private static readonly int[] FishColors = { 0x52BBD1, 0xDC9288, 0xE0B75E, 0x62C6A8, 0xA3B5E2, 0xDA9BC9 };

        private static Color FishColor(int index)
        {
            return ColorHex(FishColors[index % FishColors.Length]);
        }

        private static void DrawFish(float x, float y, float scale, Color color)
        {
            float tail = x - 42 * scale;
            Ellipse(tail, y - 8 * scale, 25 * scale, 16 * scale, color);
            Ellipse(tail, y + 8 * scale, 25 * scale, 16 * scale, color);
            Ellipse(x, y, 74 * scale, 42 * scale, color);
            Ellipse(x + 3 * scale, y + 8 * scale, 53 * scale, 17 * scale, Color.Lerp(color, White, 0.26f));
            Ellipse(x + 19 * scale, y - 5 * scale, 8 * scale, 8 * scale, Ink);
            Ellipse(x + 20 * scale, y - 6 * scale, 2 * scale, 2 * scale, White);
            for (int i = 0; i < 3; i++)
                Ellipse(x - (6 + i * 8) * scale, y - 5 * scale, 3 * scale, 8 * scale, Color.Lerp(color, Ink, 0.33f));
        }

        private static void DrawRod(float x, float y, int index, float scale)
        {
            Vector2 start = new Vector2(x, y + 58 * scale);
            Vector2 end = new Vector2(x + 166 * scale, y);
            Line(start, end, FishColor(index), 5 * scale);
            Line(start, Vector2.Lerp(start, end, 0.23f), Gold, 8 * scale);
            Ellipse(x + 44 * scale, y + 48 * scale, 16 * scale, 16 * scale, Muted);
            Ellipse(x + 44 * scale, y + 48 * scale, 8 * scale, 8 * scale, Panel);
            Line(end, end + new Vector2(0, 28 * scale), Muted, 1.3f * scale);
        }
    }
}
