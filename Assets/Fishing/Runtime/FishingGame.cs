using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace VanCan
{
    public sealed class FishingGame : MonoBehaviour
    {
        private enum View { Lobby, Maps, Prepare, Fishing, Result, Character, Rods, Inventory, Wallet, Settings }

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
        private Texture2D[] art;
        private Font font;
        private GUIStyle title, heading, body, small, number, label, center, cardTitle, buttonText;
        private AudioSource effectsSource, musicSource;
        private AudioClip tap, bite, success, ambient;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.simulateMouseWithTouches = true;
            options = ReadSave(SettingsKey, new Options());
            store = new OfflineProfileStore(Path.Combine(Application.persistentDataPath, "profile.json"));
            LoadPlayer();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            art = new Texture2D[FishingRules.Maps.Length + 1];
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
            if (options.Music && !musicSource.isPlaying) musicSource.Play();
            if (!options.Music) musicSource.Stop();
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
            if (art != null)
            {
                foreach (Texture2D texture in art)
                    if (texture != null) Destroy(texture);
            }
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
            musicSource.clip = ambient;
            if (options.Music) musicSource.Play();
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

            if (view != View.Fishing || round == null || round.IsFinished || resumeRequired) return;
            if (!Input.GetMouseButton(0)) holding = false;
            if (!Input.GetKey(KeyCode.Space)) keyboardHolding = false;
            if (!InModal && Input.GetKeyDown(KeyCode.Space))
            {
                if (round.Phase == RoundPhase.Strike) Strike();
                else if (round.Phase == RoundPhase.Fight) keyboardHolding = true;
            }
            if (!InModal && Input.GetKeyDown(KeyCode.E)) UseSkill();
            if (pendingSave != null) return;

            double remaining = Math.Min(Time.unscaledDeltaTime, 0.12);
            while (remaining > 0 && !round.IsFinished && pendingSave == null)
            {
                double step = Math.Min(remaining, 0.02);
                round.Tick(step, !InModal && (holding || keyboardHolding));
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
                if (options.Vibration && Application.isMobilePlatform) Handheld.Vibrate();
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

        private void OnGUI()
        {
            EnsureStyles();
            Matrix4x4 original = GUI.matrix;
            Color originalColor = GUI.color;
            GUI.color = Color.white;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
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

        private void DrawLobby()
        {
            Header("Câu Cá Vạn Cân", false);
            int level = FishingRules.LevelForXp(player.Xp);
            int start = FishingRules.ThresholdForLevel(level);
            int end = FishingRules.ThresholdForLevel(level + 1);
            string xp = end > start ? $"{Format(player.Xp - start)} / {Format(end - start)} XP" : "Cấp tối đa";

            Frame(new Rect(48, 145, 1504, 512), 24, Panel);
            GUI.BeginGroup(new Rect(50, 147, 1500, 508));
            Landscape(new Rect(0, 0, 1500, 508), 0);
            if (!options.ReducedMotion)
            {
                float shift = Mathf.Repeat(Time.unscaledTime * 34f, 1600);
                for (int index = 0; index < 5; index++)
                {
                    float offset = Mathf.Repeat(index * 350f - shift, 1600) - 80;
                    Fill(new Rect(offset, 464, 60, 4), ColorHex(0xA5855A));
                }
            }
            float travel = options.ReducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * 0.75f) * 74f;
            DrawFisher(1160 + travel, 453, 1.55f, false);
            Fill(new Rect(0, 0, 720, 508), new Color(0.018f, 0.052f, 0.083f, 0.79f));
            GUI.EndGroup();

            Text(new Rect(88, 185, 620, 34), "HỒ SƠ CÂU THỦ", label, Accent);
            Text(new Rect(88, 232, 630, 85), "Sẵn sàng đi câu", title);
            Text(new Rect(90, 340, 660, 44), $"Cấp {level}  •  {xp}", body);
            Bar(new Rect(92, 391, 375, 10), end > start ? (float)(player.Xp - start) / (end - start) : 1, Accent);
            Text(new Rect(90, 429, 650, 52), $"{Format(player.TotalKg)} kg đã bắt", heading);
            Text(new Rect(90, 481, 640, 49), $"Cần đang dùng  ·  {FishingRules.Rods[player.RodIndex].Name}", small, Muted);
            if (Action(new Rect(90, 552, 280, 62), "Đi câu cá", round == null ? Accent : PanelLight)) Go(View.Maps);
            if (round != null && Action(new Rect(389, 552, 290, 62),
                    round.IsFinished ? "Xem kết quả" : "Tiếp tục lượt", Accent))
                ContinueRound();

            LobbyTile(new Rect(48, 690, 360, 149), "Nhân vật", $"Cấp nhân vật {player.CharacterLevel}", View.Character);
            LobbyTile(new Rect(430, 690, 360, 149), "Cần câu", FishingRules.Rods[player.RodIndex].Name, View.Rods);
            LobbyTile(new Rect(812, 690, 360, 149), "Kho cá", $"{Format(InventoryCount())} con trong kho", View.Inventory);
            LobbyTile(new Rect(1194, 690, 358, 149), "Cài đặt", "Nhạc, âm thanh và rung", View.Settings);
        }

        private void LobbyTile(Rect bounds, string name, string subtitle, View destination)
        {
            if (Tile(bounds))
            {
                if (destination == View.Rods) { rodsBack = View.Lobby; rodIndex = player.RodIndex; }
                Go(destination);
            }
            Text(new Rect(bounds.x + 24, bounds.y + 23, bounds.width - 62, 48), name, heading);
            Text(new Rect(bounds.x + 25, bounds.y + 73, bounds.width - 52, 50), subtitle, small, Muted);
            Text(new Rect(bounds.xMax - 36, bounds.y + 22, 27, 48), "›", heading, Accent);
        }

        private void DrawMaps()
        {
            Header("Chọn điểm câu");
            int level = FishingRules.LevelForXp(player.Xp);
            Text(new Rect(51, 127, 1498, 39),
                $"Cấp tài khoản {level}  ·  {UnlockedCount()} / {FishingRules.Maps.Length} điểm câu đã mở", body, Muted);

            for (int index = 0; index < FishingRules.Maps.Length; index++)
            {
                FishingMap map = FishingRules.Maps[index];
                Rect tile = new Rect(48 + index % 3 * 507, 187 + index / 3 * 320, 490, 297);
                bool unlocked = FishingRules.IsUnlocked(player, index);
                bool selected = Tile(tile);
                GUI.BeginGroup(new Rect(tile.x + 3, tile.y + 3, tile.width - 6, 176));
                Landscape(new Rect(0, 0, tile.width - 6, 176), index + 1);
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
            Frame(new Rect(48, 146, 908, 653), 24, Panel);
            GUI.BeginGroup(new Rect(51, 149, 902, 443));
            Landscape(new Rect(0, 0, 902, 443), mapIndex + 1);
            GUI.EndGroup();
            Text(new Rect(79, 606, 850, 66), map.Name, title);
            Text(new Rect(82, 684, 829, 85), map.Description, body, Muted);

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
                rodIndex = player.RodIndex;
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
            string enter = energy ? "Vào điểm câu" : "Thiếu thể lực";
            if (round != null) enter = round.IsFinished ? "Xem kết quả trước" : "Tiếp tục lượt đang câu";
            if (Action(new Rect(1020, 715, 500, 58), enter, Accent, round != null || energy))
            {
                if (round == null) Go(View.Fishing);
                else ContinueRound();
            }
        }

        private void DrawFishing()
        {
            FishingMap map = FishingRules.Maps[mapIndex];
            Header(map.Name);
            Rect stage = new Rect(48, 135, 1504, 527);
            Frame(stage, 20, Panel);
            GUI.BeginGroup(new Rect(50, 137, 1500, 523));
            Landscape(new Rect(0, 0, 1500, 523), mapIndex + 1);
            float wave = options.ReducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * 4.2f) * 4;
            float bobber = round == null ? 700 : 380 + (float)round.Distance * 6f;
            DrawFisher(186, 451, 1.45f, true);
            Line(new Vector2(231, 350), new Vector2(382, 223), ColorHex(0x65442E), 5);
            if (round != null)
            {
                Line(new Vector2(382, 223), new Vector2(bobber, 399 + wave), White, 2);
                Fill(new Rect(bobber - 4, 390 + wave, 8, 17), Accent, 5);
                Fill(new Rect(bobber - 4, 399 + wave, 8, 8), Gold, 1);
                if (round.Phase == RoundPhase.Strike)
                    Fill(new Rect(bobber - 13, 381 + wave, 26, 3), Gold, 1);
            }
            GUI.EndGroup();

            if (round == null)
            {
                Frame(new Rect(48, 688, 1504, 143), 22, Panel);
                Text(new Rect(79, 712, 940, 47), "Chọn thời điểm thả", heading);
                Text(new Rect(80, 763, 940, 39), $"{(farCast ? "Xa bờ" : "Gần bờ")}  ·  {FishingRules.EnergyPerCast} thể lực mỗi lượt", body, Muted);
                if (Action(new Rect(1188, 731, 330, 65), "Thả câu", Accent, FishingRules.CanCast(player, mapIndex, farCast)))
                {
                    levelAtCast = FishingRules.LevelForXp(player.Xp);
                    round = FishingRules.Start(player, mapIndex, farCast, random);
                    if (round != null)
                    {
                        lastPhase = round.Phase;
                        SavePlayer(failureTitle: "Chưa lưu được lượt câu");
                    }
                    else Notice("Không thể thả câu. Kiểm tra thể lực và tầm cần.");
                }
                return;
            }

            Frame(new Rect(48, 688, 1504, 143), 22, Panel);
            bool fight = round.Phase == RoundPhase.Fight;
            bool striking = round.Phase == RoundPhase.Strike;

            if (fight)
            {
                Color tensionColor = round.Tension >= 80 ? Red : round.Tension >= 60 ? Gold : Accent;
                Gauge(new Rect(78, 715, 275, 96), "Độ căng", (float)round.Tension / 100f, tensionColor,
                    round.Tension >= 80 ? "Nguy hiểm" : $"{Mathf.RoundToInt((float)round.Tension)}%");
                Gauge(new Rect(380, 715, 245, 96), "Khoảng cách", (float)round.Distance / 100f, Accent, $"{Mathf.CeilToInt((float)round.Distance)}");
                Gauge(new Rect(652, 715, 245, 96), "Sức cá", (float)(round.Health / round.Fish.Hp), Gold, $"{Mathf.CeilToInt((float)round.Health)}");
                if (Action(new Rect(925, 741, 196, 61), "Kỹ năng", PanelLight, round.SkillAvailable))
                    UseSkill();
                HoldAction(new Rect(1145, 731, 373, 71), "Giữ để kéo");
                Fill(new Rect(51, 150, 266, 90), new Color(0.025f, 0.08f, 0.1f, 0.84f), 15);
                Text(new Rect(72, 159, 225, 36), $"{Mathf.CeilToInt((float)round.TimeLeft)} giây còn lại", body);
                Text(new Rect(72, 196, 225, 32), "Nhả để giảm căng", small, Muted);
            }
            else
            {
                Text(new Rect(79, 712, 830, 47), striking ? "Cá cắn câu!" : "Chờ cá cắn", heading, striking ? Gold : White);
                Text(new Rect(80, 763, 940, 39), striking
                    ? "Giật cần ngay khi phao chìm"
                    : "Quan sát phao trên mặt nước", body, Muted);
                if (Action(new Rect(1188, 731, 330, 65), striking ? "Giật cần" : "Chờ cá cắn", striking ? Gold : PanelLight, striking))
                    Strike();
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
            Frame(new Rect(222, 156, 1156, 654), 24, Panel);
            GUI.BeginGroup(new Rect(225, 159, 1150, 294));
            Landscape(new Rect(0, 0, 1150, 294), mapIndex + 1);
            if (won) DrawFish(575, 149, 2.75f, Gold);
            GUI.EndGroup();
            string outcome = won ? "BẮT THÀNH CÔNG" : "LƯỢT CÂU KẾT THÚC";
            int levelNow = FishingRules.LevelForXp(player.Xp);
            if (won && levelNow > levelAtCast)
            {
                outcome = $"LÊN CẤP {levelNow}";
                foreach (FishingMap map in FishingRules.Maps)
                    if (map.Level > levelAtCast && map.Level <= levelNow) outcome += $"  ·  Đã mở {map.Name}";
            }
            Text(new Rect(269, 475, 1062, 43), outcome, label, won ? Accent : Gold);
            Text(new Rect(267, 531, 1065, 70), won ? round.Fish.Name : "Chưa bắt được cá", title);
            Text(new Rect(271, 608, 1062, 53), won
                ? $"{Format(round.Fish.Kg)} kg  ·  +{Format(round.XpGained)} XP  ·  Cá đã vào kho"
                : (string.IsNullOrEmpty(round.Reason) ? "Hãy thử lại ở lượt sau." : round.Reason), body, Muted);
            if (Action(new Rect(269, 702, 254, 62), "Về sảnh", PanelLight)) LeaveResult(View.Lobby);
            if (Action(new Rect(545, 702, 254, 62), "Đổi điểm câu", PanelLight)) LeaveResult(View.Maps);
            if (Action(new Rect(1020, 702, 311, 62), "Câu tiếp", Accent, player.Energy >= FishingRules.EnergyPerCast))
                LeaveResult(View.Fishing);
        }

        private void DrawCharacter()
        {
            Header("Nhân vật");
            Frame(new Rect(48, 148, 680, 653), 24, Panel);
            GUI.BeginGroup(new Rect(51, 151, 674, 428));
            Landscape(new Rect(0, 0, 674, 428), 0);
            DrawFisher(332, 381, 2.55f, false);
            GUI.EndGroup();
            Text(new Rect(84, 609, 607, 70), "Câu thủ ven sông", title);
            Text(new Rect(87, 690, 607, 51), "Đang trang bị", body, Accent);

            Frame(new Rect(761, 148, 791, 653), 24, Panel);
            Text(new Rect(796, 188, 715, 62), $"Cấp nhân vật {player.CharacterLevel}", heading);
            Text(new Rect(796, 265, 715, 97), "Tăng sức kéo sau mỗi cấp nhân vật.\nCấp tài khoản quyết định điểm câu có thể vào.", body, Muted);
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

        private void DrawRods()
        {
            Header("Cần câu");
            for (int index = 0; index < FishingRules.Rods.Length; index++)
            {
                FishingRod rod = FishingRules.Rods[index];
                Rect tile = new Rect(48 + index % 2 * 419, 150 + index / 2 * 227, 403, 205);
                if (Tile(tile, rodIndex == index)) rodIndex = index;
                DrawRod(tile.x + 26, tile.y + 22, index, 1);
                Text(new Rect(tile.x + 25, tile.y + 102, tile.width - 50, 40), rod.Name, cardTitle);
                string state = RodState(index);
                Text(new Rect(tile.x + 25, tile.y + 149, tile.width - 50, 32), state, small, index == player.RodIndex ? Accent : Muted);
            }

            FishingRod active = FishingRules.Rods[rodIndex];
            bool owned = player.OwnedRods[rodIndex];
            bool equipped = player.RodIndex == rodIndex;
            int level = FishingRules.LevelForXp(player.Xp);
            Frame(new Rect(908, 150, 644, 659), 22, Panel);
            DrawRod(1005, 195, rodIndex, 2.35f);
            Text(new Rect(944, 407, 573, 66), active.Name, title);
            Text(new Rect(944, 494, 573, 104),
                $"Lực kéo {active.Pull}  ·  Làm cá mệt {active.Damage}\nTầm thả {active.Range}  ·  Yêu cầu cấp {active.Level}", body, Muted);

            string action = equipped ? "Đang trang bị" : owned ? "Trang bị" : $"Mua và trang bị  ·  {Format(active.Price)} xu";
            bool canAct = !equipped && (owned || level >= active.Level && player.Coins >= active.Price);
            if (!canAct && !owned)
                Text(new Rect(944, 625, 573, 38), level < active.Level ? $"Mở khi đạt cấp tài khoản {active.Level}" : "Chưa đủ xu", body, Gold);
            if (Action(new Rect(944, 710, 573, 58), action, Accent, canAct))
            {
                if (FishingRules.BuyOrEquipRod(player, rodIndex))
                {
                    SavePlayer(() => Notice("Đã trang bị cần câu"));
                }
            }
        }

        private string RodState(int index)
        {
            if (index == player.RodIndex) return "Đang trang bị";
            if (player.OwnedRods[index]) return "Đã sở hữu";
            FishingRod rod = FishingRules.Rods[index];
            return FishingRules.LevelForXp(player.Xp) < rod.Level ? $"Mở ở cấp {rod.Level}" : $"{Format(rod.Price)} xu";
        }

        private void DrawInventory()
        {
            Header("Kho cá");
            if (Action(new Rect(48, 142, 204, 48), "Đang có", !showCollection ? Accent : PanelLight))
            {
                showCollection = false;
                inventoryScroll = Vector2.zero;
            }
            if (Action(new Rect(269, 142, 204, 48), "Bộ sưu tập", showCollection ? Accent : PanelLight))
            {
                showCollection = true;
                inventoryScroll = Vector2.zero;
            }
            long total = InventoryCount();
            Text(new Rect(511, 142, 630, 48), $"{Format(total)} con trong kho", body, Muted);
            if (Action(new Rect(1250, 142, 302, 48), "Bán toàn bộ kho", Gold, total > 0))
                sellAllDialog = true;

            int count = 0;
            for (int index = 0; index < FishingRules.Fish.Length; index++)
                if (showCollection || player.Inventory[index] > 0) count++;

            if (count == 0)
            {
                Frame(new Rect(48, 224, 1504, 377), 24, Panel);
                Text(new Rect(88, 285, 1300, 75), "Kho cá đang trống", title);
                Text(new Rect(90, 372, 1298, 55), "Cá bắt được sẽ xuất hiện ở đây để bán lấy xu.", body, Muted);
                if (Action(new Rect(90, 479, 276, 61), "Chọn điểm câu", Accent)) Go(View.Maps);
            }
            else
            {
                inventoryScroll = GUI.BeginScrollView(new Rect(48, 222, 1504, 603), inventoryScroll,
                    new Rect(0, 0, 1485, Mathf.Max(600, Mathf.CeilToInt(count / 3f) * 195)));
                int displayed = 0;
                for (int index = 0; index < FishingRules.Fish.Length; index++)
                {
                    if (!showCollection && player.Inventory[index] == 0) continue;
                    FishDef fish = FishingRules.Fish[index];
                    Rect tile = new Rect(displayed % 3 * 499, displayed / 3 * 195, 481, 178);
                    displayed++;
                    Frame(tile, 16, Panel);
                    bool seen = player.SeenFish[index] || player.Inventory[index] > 0;
                    DrawFish(tile.x + 65, tile.y + 89, 1.05f, seen ? FishColor(index) : Border);
                    Text(new Rect(tile.x + 125, tile.y + 17, 334, 44), seen ? fish.Name : "Cá chưa khám phá", cardTitle);
                    if (!seen) continue;
                    Text(new Rect(tile.x + 125, tile.y + 63, 326, 33),
                        $"{Format(fish.Kg)} kg  ·  Kho {Format(player.Inventory[index])}", small, Muted);
                    Text(new Rect(tile.x + 125, tile.y + 108, 203, 42), $"{Format(fish.Price)} xu/con", small, Gold);
                    if (Action(new Rect(tile.x + 348, tile.y + 102, 109, 53), "Bán", PanelLight, player.Inventory[index] > 0))
                    {
                        sellIndex = index;
                        quantity = 1;
                    }
                }
                GUI.EndScrollView();
            }
            if ((sellAllDialog || sellIndex >= 0) && pendingSave == null) DrawSaleDialog();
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
            if (abandonDialog) { abandonDialog = false; return; }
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
                case View.Wallet: Go(walletBack); return;
                case View.Result: LeaveResult(View.Maps); return;
                default: Go(View.Lobby); return;
            }
        }

        private void Go(View destination)
        {
            view = destination;
            holding = false;
            keyboardHolding = false;
            notice = null;
            if (destination == View.Inventory)
            {
                showCollection = false;
                inventoryScroll = Vector2.zero;
            }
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
            get { return loadFailed || pendingSave != null || abandonDialog || sellAllDialog || sellIndex >= 0 || (view == View.Fishing && resumeRequired); }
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

        private void HoldAction(Rect rect, string caption)
        {
            Event evt = Event.current;
            if (!InModal && evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
            {
                holding = true;
                evt.Use();
            }
            if (evt.type == EventType.MouseUp && evt.button == 0 && holding)
            {
                holding = false;
                evt.Use();
            }
            bool playing = holding || keyboardHolding;
            Fill(rect, playing ? Gold : Accent, 15);
            Text(rect, caption, buttonText, Ink);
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

        private void Landscape(Rect rect, int index)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (art[index] == null) art[index] = CreateLandscape(index);
            GUI.DrawTexture(rect, art[index], ScaleMode.ScaleAndCrop);
        }

        private static readonly int[,] LandscapeColors =
        {
            { 0x112538, 0x627479, 0x1D3950, 0x263950, 0x38404B, 0x213340, 0xFFCC86 },
            { 0x3D7286, 0xE5BD8C, 0x537B78, 0x305E54, 0x4A998F, 0x486643, 0xFFE2A7 },
            { 0x2B587E, 0x9ED2BF, 0x4E827E, 0x315B5D, 0x408DA0, 0x435C34, 0xF1DE91 },
            { 0x437391, 0xEEC190, 0x5F8491, 0xBD9172, 0x3F899B, 0xC29063, 0xFFD9A0 },
            { 0x21435D, 0xA9B7BB, 0x587687, 0x2D4A61, 0x467E92, 0x526970, 0xBDD8D1 },
            { 0x644861, 0xE6A475, 0xAD756F, 0x7D615B, 0x64818A, 0x9F684A, 0xFFCD8D },
            { 0x244E75, 0xF1B296, 0x737C95, 0x4A5F7D, 0x3D779F, 0x465A6D, 0xFFDF9A },
        };

        private static Texture2D CreateLandscape(int index)
        {
            const int width = 600;
            const int height = 280;
            Color32[] pixels = new Color32[width * height];
            System.Random scenery = new System.Random(190 + index * 73);

            Color sky = ColorHex(LandscapeColors[index, 0]);
            Color horizon = ColorHex(LandscapeColors[index, 1]);
            Color farHill = ColorHex(LandscapeColors[index, 2]);
            Color nearHill = ColorHex(LandscapeColors[index, 3]);
            Color water = ColorHex(LandscapeColors[index, 4]);
            Color ground = ColorHex(LandscapeColors[index, 5]);
            Color sun = ColorHex(LandscapeColors[index, 6]);

            for (int row = 0; row < height; row++)
            {
                float blend = Mathf.Clamp01(row / 185f);
                Color32 color = Color.Lerp(sky, horizon, blend * blend);
                for (int column = 0; column < width; column++)
                    pixels[(height - row - 1) * width + column] = color;
            }

            int sunX = index == 0 ? 483 : 436 + ((index * 29) % 67);
            int sunY = index == 0 ? 62 : 75 - (index % 3) * 7;
            PaintEllipse(pixels, width, height, sunX, sunY, 38, 38, Color.Lerp(sun, horizon, 0.5f));
            PaintEllipse(pixels, width, height, sunX, sunY, 29, 29, sun);
            for (int i = 0; i < 20; i++)
            {
                int cloudX = scenery.Next(width);
                int cloudY = scenery.Next(34, 137);
                PaintEllipse(pixels, width, height, cloudX, cloudY,
                    scenery.Next(12, 49), scenery.Next(1, 4), Color.Lerp(horizon, sky, 0.43f + 0.29f * (float)scenery.NextDouble()));
            }

            for (int column = 0; column < width; column++)
            {
                int farTop = 142 + Mathf.RoundToInt(20 * Mathf.Sin(column / 63f + index) + 8 * Mathf.Sin(column / 24f));
                int nearTop = 168 + Mathf.RoundToInt(13 * Mathf.Sin(column / 71f + index * 1.5f) + 5 * Mathf.Sin(column / 33f));
                for (int row = farTop; row < height; row++)
                    pixels[(height - row - 1) * width + column] = row < nearTop ? (Color32)farHill : (Color32)nearHill;
            }

            if (index == 0)
            {
                PaintTown(pixels, width, height, scenery, ground);
            }
            else
            {
                int shoreline = index == 4 ? 173 : 181;
                for (int row = shoreline; row < height; row++)
                {
                    float depth = (row - shoreline) / (float)(height - shoreline);
                    Color32 currentWater = Color.Lerp(water, Color.Lerp(sky, nearHill, 0.35f), depth * 0.64f);
                    for (int col = 0; col < width; col++)
                    {
                        float bank = 31 + depth * depth * (index == 3 ? 329f : 239f) + 11 * Mathf.Sin(row / 25f + index);
                        pixels[(height - row - 1) * width + col] = col < bank ? (Color32)ground : currentWater;
                    }
                }

                for (int i = 0; i < 180; i++)
                {
                    int waveY = scenery.Next(shoreline + 1, height);
                    float depth = (waveY - shoreline) / (float)(height - shoreline);
                    int waveX = scenery.Next(55 + Mathf.RoundToInt(depth * depth * 310f), width);
                    Color ripple = Color.Lerp(water, (Mathf.Abs(waveX - sunX) < 70 ? sun : horizon),
                        (float)scenery.NextDouble() * 0.41f);
                    PaintEllipse(pixels, width, height, waveX, waveY, scenery.Next(2, 19), 0, ripple);
                }

                if (index == 4)
                {
                    PaintRect(pixels, width, height, 6, 158, 272, 13, ground);
                    for (int i = 28; i < 258; i += 20)
                    {
                        PaintRect(pixels, width, height, i, 171, 9, 21, nearHill);
                        PaintRect(pixels, width, height, i + 9, 175, 3, 14, horizon);
                    }
                }

                for (int i = 0; i < 40; i++)
                {
                    int x = scenery.Next(0, 133);
                    int y = scenery.Next(229, 288);
                    int bank = 30 + Mathf.RoundToInt(Mathf.Pow((y - shoreline) / (float)(height - shoreline), 2) * 220);
                    if (x > bank) continue;
                    Color brush = Color.Lerp(ground, i % 4 == 0 ? sun : nearHill, (float)scenery.NextDouble() * 0.72f);
                    PaintEllipse(pixels, width, height, x, y, scenery.Next(7, 22), scenery.Next(2, 9), brush);
                }

                if (index != 3 && index != 4)
                {
                    Color leaves = index == 5 ? ColorHex(0xBB6348) : Color.Lerp(nearHill, ground, 0.8f);
                    for (int tree = 0; tree < 7; tree++)
                    {
                        int x = scenery.Next(-8, 72);
                        int y = scenery.Next(108, 218);
                        PaintRect(pixels, width, height, x - 3, y + 5, 7, 43, ground);
                        PaintEllipse(pixels, width, height, x, y, 14, 19, leaves);
                        PaintEllipse(pixels, width, height, x + 9, y + 10, 11, 14, Color.Lerp(leaves, sun, 0.17f));
                    }
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "VanCan landscape " + index;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void PaintTown(Color32[] pixels, int width, int height, System.Random scenery, Color ground)
        {
            Color facade = ColorHex(0x334654);
            for (int x = 0; x < width; x += scenery.Next(28, 54))
            {
                int buildingHeight = scenery.Next(34, 86);
                PaintRect(pixels, width, height, x, 207 - buildingHeight, 42, buildingHeight, Color.Lerp(facade, ground, scenery.Next(0, 6) * 0.12f));
                for (int column = 0; column < 4; column++)
                for (int row = 0; row < buildingHeight - 8; row += 13)
                    if (scenery.Next(0, 5) > 1)
                        PaintRect(pixels, width, height, x + 5 + column * 9, 212 - buildingHeight + row, 3, 6,
                            ColorHex(scenery.Next(0, 2) == 0 ? 0xBF9764 : 0x775D55));
            }

            PaintRect(pixels, width, height, 0, 203, width, 10, ColorHex(0x766C60));
            PaintRect(pixels, width, height, 0, 214, width, height - 214, ground);
            for (int x = 24; x < width; x += 125)
            {
                PaintRect(pixels, width, height, x, 146, 3, 66, ColorHex(0x223340));
                PaintRect(pixels, width, height, x, 146, 15, 3, ColorHex(0x223340));
                PaintEllipse(pixels, width, height, x + 16, 150, 6, 3, ColorHex(0xFFD797));
            }
            for (int x = 30; x < width; x += 48)
                PaintRect(pixels, width, height, x, 254, 28, 2, ColorHex(0xBD986D));
        }

        private static void PaintRect(Color32[] pixels, int width, int height, int x, int y, int sizeX, int sizeY, Color32 color)
        {
            for (int row = Mathf.Max(0, y); row < Mathf.Min(height, y + sizeY); row++)
            for (int column = Mathf.Max(0, x); column < Mathf.Min(width, x + sizeX); column++)
                pixels[(height - row - 1) * width + column] = color;
        }

        private static void PaintEllipse(Color32[] pixels, int width, int height, int x, int y, int radiusX, int radiusY, Color32 color)
        {
            for (int row = -radiusY; row <= radiusY; row++)
            {
                float normalized = radiusY == 0 ? 0 : (float)row / radiusY;
                int spread = Mathf.RoundToInt(radiusX * Mathf.Sqrt(1 - normalized * normalized));
                PaintRect(pixels, width, height, x - spread, y + row, spread * 2 + 1, 1, color);
            }
        }

        private static void DrawFisher(float x, float y, float scale, bool fishing)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color boot = ColorHex(0x191F2A);
            Color pants = ColorHex(0x354458);
            Color coat = ColorHex(0xBB6C49);
            Color skin = ColorHex(0xEEB98C);
            Color hat = ColorHex(0xE1AC58);

            Ellipse(x, y + 5 * scale, 116 * scale, 18 * scale, new Color(0.035f, 0.07f, 0.085f, 0.5f));
            if (!fishing)
            {
                Ellipse(x - 63 * scale, y - 8 * scale, 37 * scale, 37 * scale, boot);
                Ellipse(x + 69 * scale, y - 8 * scale, 37 * scale, 37 * scale, boot);
                Ellipse(x - 63 * scale, y - 8 * scale, 14 * scale, 14 * scale, Muted);
                Ellipse(x + 69 * scale, y - 8 * scale, 14 * scale, 14 * scale, Muted);
                Fill(new Rect(x - 80 * scale, y - 42 * scale, 165 * scale, 25 * scale), ColorHex(0x2E776C), 10 * scale);
                Line(new Vector2(x + 65 * scale, y - 25 * scale), new Vector2(x + 54 * scale, y - 83 * scale), Accent, 6 * scale);
            }
            Fill(new Rect(x - 25 * scale, y - 67 * scale, 45 * scale, 53 * scale), pants, 11 * scale);
            Fill(new Rect(x - 29 * scale, y - 24 * scale, 24 * scale, 23 * scale), boot, 6 * scale);
            Fill(new Rect(x + 6 * scale, y - 24 * scale, 24 * scale, 23 * scale), boot, 6 * scale);
            Fill(new Rect(x - 33 * scale, y - 116 * scale, 64 * scale, 64 * scale), coat, 18 * scale);
            Fill(new Rect(x - 25 * scale, y - 113 * scale, 14 * scale, 55 * scale), ColorHex(0x77483B), 5 * scale);
            Line(new Vector2(x + 18 * scale, y - 101 * scale), new Vector2(x + 49 * scale, y - 83 * scale), coat, 15 * scale);
            Ellipse(x + 52 * scale, y - 83 * scale, 17 * scale, 17 * scale, skin);
            Ellipse(x + 6 * scale, y - 138 * scale, 43 * scale, 48 * scale, skin);
            Ellipse(x + 20 * scale, y - 140 * scale, 4 * scale, 6 * scale, boot);
            Ellipse(x - 2 * scale, y - 162 * scale, 49 * scale, 30 * scale, hat);
            Fill(new Rect(x - 36 * scale, y - 160 * scale, 72 * scale, 8 * scale), ColorHex(0x8B5B3D), 4 * scale);
        }

        private static readonly int[] FishColors = { 0x52BBD1, 0xDC9288, 0xE0B75E, 0x62C6A8, 0xA3B5E2, 0xDA9BC9 };

        private static Color FishColor(int index)
        {
            return ColorHex(FishColors[index % FishColors.Length]);
        }

        private static void DrawFish(float x, float y, float scale, Color color)
        {
            Line(new Vector2(x - 28 * scale, y), new Vector2(x - 50 * scale, y - 18 * scale), color, 11 * scale);
            Line(new Vector2(x - 28 * scale, y), new Vector2(x - 50 * scale, y + 18 * scale), color, 11 * scale);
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
