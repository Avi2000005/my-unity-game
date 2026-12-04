using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Echoes.Painterly
{
    /// <summary>
    /// Renders the complete Starting Screen faithfully matching the reference design:
    /// - Level selection cards (Grey Village, Frozen Forest, Empty Ocean) with Unlocked/Locked states & Stars
    /// - Color Collection indicator & World Color bar
    /// - Settings popup with live Music & SFX sliders
    /// - Mute & Fullscreen quick controls
    /// - Quit game functionality
    /// </summary>
    public sealed class MainMenuManager : MonoBehaviour
    {
        [SerializeField] private Texture2D _bgTexture;
        [SerializeField] private Texture2D _level1Cover;
        [SerializeField] private Texture2D _level2Cover;
        [SerializeField] private Texture2D _level3Cover;

        private VideoPlayer _videoPlayer;
        private RenderTexture _videoRT;

        private Texture2D _panelTex;
        private Texture2D _cardTex;
        private Texture2D _lockedCardTex;
        private Texture2D _goldTex;
        private Texture2D _blueTex;
        private Texture2D _greenTex;
        private Texture2D _redTex;

        public Texture2D BackgroundTexture
        {
            get => _bgTexture;
            set => _bgTexture = value;
        }

        public Texture2D Level1Cover { get => _level1Cover; set => _level1Cover = value; }
        public Texture2D Level2Cover { get => _level2Cover; set => _level2Cover = value; }
        public Texture2D Level3Cover { get => _level3Cover; set => _level3Cover = value; }

        private GUIStyle _mainTitleStyle;
        private GUIStyle _subTitleStyle;
        private GUIStyle _navBtnStyle;
        private GUIStyle _navBtnActiveStyle;
        private GUIStyle _cardTitleStyle;
        private GUIStyle _cardSubStyle;
        private GUIStyle _playBtnStyle;
        private GUIStyle _lockedBtnStyle;
        private GUIStyle _settingsHeaderStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallBadgeStyle;
        private GUIStyle _iconBtnStyle;

        private bool _showSettings = false;
        private bool _stylesReady = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            if (SceneManager.GetActiveScene().name.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase))
            {
                if (Camera.main == null && Object.FindAnyObjectByType<Camera>() == null)
                {
                    GameObject camObj = new GameObject("Main Camera");
                    Camera cam = camObj.AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
                    cam.tag = "MainCamera";
                    camObj.AddComponent<AudioListener>();
                }

                if (Object.FindAnyObjectByType<MainMenuManager>() == null)
                {
                    GameObject go = new GameObject("MainMenuController");
                    go.AddComponent<MainMenuManager>();
                }
            }
        }

        private void Awake()
        {
            // Restore normal time scale
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SetupVideoBackground();
            LoadBackground();
            LoadLevelCovers();
            PlayMainMenuMusic();
            GameSaveManager.ApplyAudio();
        }

        private void PlayMainMenuMusic()
        {
            try
            {
                AudioSource src = GetComponent<AudioSource>();
                if (src == null) src = gameObject.AddComponent<AudioSource>();
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                AudioClip clip = Resources.Load<AudioClip>("Audio/Music/bgm_main_menu");
                if (clip != null)
                {
                    src.clip = clip;
                    src.volume = GameSaveManager.IsMuted ? 0f : GameSaveManager.MusicVolume * 0.45f;
                    if (!src.isPlaying) src.Play();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Echoes] Could not play main menu music: " + ex.Message);
            }
        }

        private void SetupVideoBackground()
        {
            try
            {
                _videoPlayer = GetComponent<VideoPlayer>();
                if (_videoPlayer == null)
                {
                    _videoPlayer = gameObject.AddComponent<VideoPlayer>();
                }

                _videoPlayer.playOnAwake = false;
                _videoPlayer.isLooping = true;
                _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                // Requirement 1: without voice
                _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

                int w = Mathf.Max(1280, Screen.width);
                int h = Mathf.Max(720, Screen.height);
                if (_videoRT == null || _videoRT.width != w || _videoRT.height != h)
                {
                    if (_videoRT != null)
                    {
                        _videoRT.Release();
                        Destroy(_videoRT);
                    }
                    _videoRT = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                    _videoRT.Create();
                }

                _videoPlayer.targetTexture = _videoRT;

                // Priority 1: StreamingAssets (always shipped with builds)
                string videoPath = Path.Combine(Application.streamingAssetsPath, "MainMenuVideo.mp4");
                if (!File.Exists(videoPath))
                {
                    videoPath = Path.Combine(Application.dataPath, "StreamingAssets", "MainMenuVideo.mp4");
                }
                if (!File.Exists(videoPath))
                {
                    videoPath = Path.Combine(Application.dataPath, "UI", "MainMenuVideo.mp4");
                }
                if (!File.Exists(videoPath))
                {
                    videoPath = @"C:\Users\chate\Downloads\gemini_generated_video_5d259c07_gwr_video_mvp_gwr_video_mvp.mp4";
                }

                if (File.Exists(videoPath))
                {
                    _videoPlayer.source = VideoSource.Url;
                    _videoPlayer.url = videoPath;
                    _videoPlayer.Play();
                }
                else
                {
                    Debug.LogWarning("[Echoes] MainMenuVideo.mp4 not found on disk: " + videoPath);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Echoes] Could not setup background video: " + ex.Message);
            }
        }

        private void LoadLevelCovers()
        {
            // Level 1: village.png
            if (_level1Cover == null)
            {
                _level1Cover = Resources.Load<Texture2D>("UI/village");
                if (_level1Cover == null) _level1Cover = LoadTexFromFile("village.png");
            }

            // Level 2: forest.png
            if (_level2Cover == null)
            {
                _level2Cover = Resources.Load<Texture2D>("UI/forest");
                if (_level2Cover == null) _level2Cover = LoadTexFromFile("forest.png");
            }

            // Level 3: ocean.png
            if (_level3Cover == null)
            {
                _level3Cover = Resources.Load<Texture2D>("UI/ocean");
                if (_level3Cover == null) _level3Cover = LoadTexFromFile("ocean.png");
            }
        }

        private Texture2D LoadTexFromFile(string filename)
        {
            try
            {
                string p = Path.Combine(Application.dataPath, "UI", filename);
                if (!File.Exists(p)) p = Path.Combine(Application.dataPath, "Resources", "UI", filename);
                if (!File.Exists(p)) p = Path.Combine(@"C:\Users\chate\Downloads", filename);

                if (File.Exists(p))
                {
                    byte[] bytes = File.ReadAllBytes(p);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.LoadImage(bytes);
                    return tex;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[Echoes] Failed to load cover {filename}: {ex.Message}");
            }
            return null;
        }

        private void OnDestroy()
        {
            if (_videoRT != null)
            {
                _videoRT.Release();
                Destroy(_videoRT);
                _videoRT = null;
            }
        }

        private void LoadBackground()
        {
            // If already assigned via Inspector / scene serialization, background is ready immediately
            if (_bgTexture != null)
                return;

            // 1. Try loading from Resources (packaged automatically into builds)
            _bgTexture = Resources.Load<Texture2D>("UI/MainMenuBg");
            if (_bgTexture == null)
                _bgTexture = Resources.Load<Texture2D>("MainMenuBg");
            if (_bgTexture == null)
                _bgTexture = Resources.Load<Texture2D>("UI/MainMenuReferenceBg");
            if (_bgTexture == null)
                _bgTexture = Resources.Load<Texture2D>("MainMenuReferenceBg");

            if (_bgTexture != null)
                return;

            // 2. Direct file loading fallback (Editor, unpacked build directories, or streaming assets)
            try
            {
                string path = Path.Combine(Application.dataPath, "UI", "MainMenuBg.jpg");
                if (!File.Exists(path))
                    path = Path.Combine(Application.dataPath, "UI", "MainMenuReferenceBg.jpg");
                if (!File.Exists(path) && !string.IsNullOrEmpty(Application.streamingAssetsPath))
                    path = Path.Combine(Application.streamingAssetsPath, "MainMenuBg.jpg");
                if (!File.Exists(path) && !string.IsNullOrEmpty(Application.streamingAssetsPath))
                    path = Path.Combine(Application.streamingAssetsPath, "UI", "MainMenuBg.jpg");

                if (File.Exists(path))
                {
                    byte[] data = File.ReadAllBytes(path);
                    _bgTexture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                    _bgTexture.LoadImage(data);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Echoes] Could not load background art: " + ex.Message);
            }
        }

        private Texture2D MakeSolidTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void InitStyles()
        {
            if (_panelTex == null)
            {
                _panelTex = MakeSolidTex(new Color(0.13f, 0.16f, 0.22f, 0.92f));
                _cardTex = MakeSolidTex(new Color(0.96f, 0.91f, 0.78f, 0.95f)); // Warm parchment
                _lockedCardTex = MakeSolidTex(new Color(0.20f, 0.22f, 0.25f, 0.88f)); // Dark stone
                _goldTex = MakeSolidTex(new Color(0.85f, 0.65f, 0.15f, 1f));
                _blueTex = MakeSolidTex(new Color(0.18f, 0.45f, 0.80f, 1f));
                _greenTex = MakeSolidTex(new Color(0.16f, 0.58f, 0.25f, 1f));
                _redTex = MakeSolidTex(new Color(0.85f, 0.22f, 0.20f, 1f));
            }

            if (!_stylesReady)
            {
                _mainTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 36,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _mainTitleStyle.normal.textColor = new Color(0.95f, 0.35f, 0.15f);

                _subTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Italic,
                    alignment = TextAnchor.MiddleCenter
                };
                _subTitleStyle.normal.textColor = new Color(1f, 0.9f, 0.7f);

                // Left Nav button styles
                _navBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _navBtnStyle.normal.background = MakeSolidTex(new Color(0.86f, 0.70f, 0.45f, 0.95f));
                _navBtnStyle.normal.textColor = new Color(0.18f, 0.10f, 0.05f);
                _navBtnStyle.hover.background = MakeSolidTex(new Color(0.95f, 0.82f, 0.55f, 1f));
                _navBtnStyle.hover.textColor = Color.black;

                _navBtnActiveStyle = new GUIStyle(_navBtnStyle);
                _navBtnActiveStyle.normal.background = MakeSolidTex(new Color(0.15f, 0.45f, 0.75f, 0.95f));
                _navBtnActiveStyle.normal.textColor = Color.white;

                // Card text styles
                _cardTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _cardTitleStyle.normal.textColor = new Color(0.18f, 0.12f, 0.08f);

                _cardSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter
                };
                _cardSubStyle.normal.textColor = new Color(0.35f, 0.28f, 0.20f);

                // Play & Locked buttons
                _playBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _playBtnStyle.normal.background = _greenTex;
                _playBtnStyle.normal.textColor = Color.white;
                _playBtnStyle.hover.background = MakeSolidTex(new Color(0.22f, 0.75f, 0.32f, 1f));

                _lockedBtnStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _lockedBtnStyle.normal.background = MakeSolidTex(new Color(0.25f, 0.25f, 0.28f, 0.9f));
                _lockedBtnStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);

                _settingsHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _settingsHeaderStyle.normal.textColor = new Color(0.18f, 0.10f, 0.05f);

                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _labelStyle.normal.textColor = new Color(0.22f, 0.15f, 0.08f);

                _smallBadgeStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _smallBadgeStyle.normal.background = _blueTex;
                _smallBadgeStyle.normal.textColor = Color.white;

                _iconBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter
                };
                _iconBtnStyle.normal.background = MakeSolidTex(new Color(0.1f, 0.1f, 0.15f, 0.75f));
                _iconBtnStyle.normal.textColor = Color.white;

                _stylesReady = true;
            }
        }

        private void OnGUI()
        {
            InitStyles();

            // 1. Draw Fullscreen Background (Video first without voice, fallback to static image)
            if (_videoRT != null && _videoPlayer != null && (_videoPlayer.isPlaying || _videoPlayer.isPrepared))
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _videoRT, ScaleMode.ScaleAndCrop);
            }
            else if (_bgTexture != null)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _bgTexture, ScaleMode.ScaleAndCrop);
            }
            else
            {
                // Fallback elegant fantasy gradient
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _panelTex);
            }

            // Top-right Quick Controls (Settings, Volume/Mute, Fullscreen)
            DrawTopRightBar();

            // 2. Title Banner — hidden when background has title embedded in artwork
            // DrawHeaderTitle();

            // 3. Left Navigation Menu (Levels, Settings, Quit)
            DrawLeftNavigation();

            // 4. Center Level Cards (Grey Village, Frozen Forest, Empty Ocean)
            DrawLevelSelectionCards();

            // 5. Bottom Color Collection & World Color Progress Bar
            DrawBottomProgressPanel();

            // 6. Right Settings Panel (Toggleable)
            if (_showSettings)
            {
                DrawSettingsPanel();
            }

            // 7. Developer / Testing Shortcuts Bar (Bottom Left)
            DrawDevToolbar();
        }

        private void DrawTopRightBar()
        {
            float btnW = 54f;
            float btnH = 34f;
            float pad = 16f;
            float spacing = 8f;

            // Fullscreen toggle
            Rect fsRect = new Rect(Screen.width - btnW - pad, pad, btnW, btnH);
            if (GUI.Button(fsRect, Screen.fullScreen ? "WIN" : "FULL", _iconBtnStyle))
            {
                Screen.fullScreen = !Screen.fullScreen;
            }

            // Mute / Volume toggle
            float muteW = 62f;
            Rect muteRect = new Rect(fsRect.x - muteW - spacing, pad, muteW, btnH);
            if (GUI.Button(muteRect, GameSaveManager.IsMuted ? "MUTE" : "VOL", _iconBtnStyle))
            {
                GameSaveManager.IsMuted = !GameSaveManager.IsMuted;
            }

            // Settings toggle button
            float setW = 52f;
            Rect settingsRect = new Rect(muteRect.x - setW - spacing, pad, setW, btnH);
            if (GUI.Button(settingsRect, "SET", _iconBtnStyle))
            {
                _showSettings = !_showSettings;
            }
        }

        private void DrawHeaderTitle()
        {
            float topY = 25f;
            float w = 650f;
            float x = (Screen.width - w) * 0.5f;

            // Stylized title dropshadow + text
            Rect titleShadow = new Rect(x + 2, topY + 2, w, 44);
            Color oldCol = _mainTitleStyle.normal.textColor;
            _mainTitleStyle.normal.textColor = new Color(0.1f, 0.05f, 0.05f, 0.85f);
            GUI.Label(titleShadow, "ECHOES OF THE FORGOTTEN PAINTER", _mainTitleStyle);

            _mainTitleStyle.normal.textColor = new Color(0.98f, 0.40f, 0.15f);
            GUI.Label(new Rect(x, topY, w, 44), "ECHOES OF THE FORGOTTEN PAINTER", _mainTitleStyle);
            _mainTitleStyle.normal.textColor = oldCol;

            // Subtitle banner
            GUI.Label(new Rect(x, topY + 44, w, 28), "— A Color Restoration Adventure —", _subTitleStyle);
        }

        private void DrawLeftNavigation()
        {
            float navX = Screen.width * 0.05f;
            float navY = Screen.height * 0.38f;
            float btnW = 160f;
            float btnH = 46f;
            float spacing = 16f;

            // Levels Tab
            if (GUI.Button(new Rect(navX, navY, btnW, btnH), "Levels", !_showSettings ? _navBtnActiveStyle : _navBtnStyle))
            {
                _showSettings = false;
            }

            // Settings Tab
            if (GUI.Button(new Rect(navX, navY + btnH + spacing, btnW, btnH), "Settings", _showSettings ? _navBtnActiveStyle : _navBtnStyle))
            {
                _showSettings = !_showSettings;
            }

            // Quit Tab
            if (GUI.Button(new Rect(navX, navY + (btnH + spacing) * 2, btnW, btnH), "Quit", _navBtnStyle))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        private void DrawLevelSelectionCards()
        {
            float cardW = 200f;
            float cardH = 290f;
            float spacing = 24f;
            float totalW = (cardW * 3) + (spacing * 2);

            // Shift slightly left if settings panel is open
            float startX = _showSettings ? (Screen.width * 0.42f - totalW * 0.5f) : ((Screen.width - totalW) * 0.5f);
            float cardY = Screen.height * 0.28f;

            // Card 1: Grey Village (SampleScene)
            DrawCard(1, "Level 1", "Grey Village", "SampleScene", new Rect(startX, cardY, cardW, cardH), false, _level1Cover);

            // Card 2: Frozen Forest (Level2)
            DrawCard(2, "Level 2", "Frozen Forest", "Level2", new Rect(startX + cardW + spacing, cardY, cardW, cardH), false, _level2Cover);

            // Card 3: Empty Ocean (Level3)
            DrawCard(3, "Level 3", "Empty Ocean", "Level3", new Rect(startX + (cardW + spacing) * 2, cardY, cardW, cardH), true, _level3Cover);
        }

        private void DrawCard(int levelNum, string title, string sub, string sceneName, Rect r, bool isNew, Texture2D coverTex)
        {
            bool unlocked = GameSaveManager.IsLevelUnlocked(levelNum);

            // Card background
            GUI.DrawTexture(r, unlocked ? _cardTex : _lockedCardTex);

            // Card outer border
            Color borderColor = unlocked ? (levelNum == 3 ? new Color(0.2f, 0.6f, 1f) : new Color(0.95f, 0.75f, 0.2f)) : new Color(0.35f, 0.35f, 0.4f);
            DrawBorder(r, borderColor, 3f);

            // "NEW!" badge on Level 3
            if (isNew)
            {
                GUI.Label(new Rect(r.xMax - 64f, r.y + 6f, 58f, 22f), "NEW!", _smallBadgeStyle);
            }

            // Inner thumbnail cover image
            Rect thumbRect = new Rect(r.x + 12f, r.y + 14f, r.width - 24f, 120f);
            if (coverTex != null)
            {
                Color prevCol = GUI.color;
                if (!unlocked)
                {
                    GUI.color = new Color(0.45f, 0.45f, 0.45f, 0.8f);
                }
                GUI.DrawTexture(thumbRect, coverTex, ScaleMode.ScaleAndCrop);
                GUI.color = prevCol;
            }
            else
            {
                Color thumbCol = unlocked ? new Color(0.18f, 0.24f, 0.35f, 0.3f) : new Color(0.1f, 0.1f, 0.12f, 0.7f);
                GUI.DrawTexture(thumbRect, MakeSolidTex(thumbCol));
            }
            DrawBorder(thumbRect, new Color(0.4f, 0.3f, 0.2f, 0.5f), 1f);

            // Level text inside card
            GUI.Label(new Rect(r.x, r.y + 142f, r.width, 22f), title, _cardTitleStyle);
            GUI.Label(new Rect(r.x, r.y + 164f, r.width, 20f), sub, _cardSubStyle);

            // Star rating display
            string stars = unlocked ? "★ ★ ★" : "☆ ☆ ☆";
            GUIStyle starStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            starStyle.normal.textColor = unlocked ? new Color(0.85f, 0.55f, 0.10f) : new Color(0.5f, 0.5f, 0.5f);
            GUI.Label(new Rect(r.x, r.y + 188f, r.width, 24f), stars, starStyle);

            // Play / Locked Action button
            float btnW = r.width - 32f;
            float btnH = 38f;
            Rect btnRect = new Rect(r.x + 16f, r.y + r.height - btnH - 16f, btnW, btnH);

            if (unlocked)
            {
                if (GUI.Button(btnRect, "▶  Play", _playBtnStyle))
                {
                    LoadTargetScene(sceneName);
                }
            }
            else
            {
                GUI.Box(btnRect, "Locked", _lockedBtnStyle);
            }
        }

        private void LoadTargetScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private void DrawBottomProgressPanel()
        {
            float panelW = 460f;
            float panelH = 92f;
            float panelX = (Screen.width - panelW) * 0.5f;
            float panelY = Screen.height - panelH - 24f;

            Rect trayRect = new Rect(panelX, panelY, panelW, panelH);
            GUI.DrawTexture(trayRect, _panelTex);
            DrawBorder(trayRect, new Color(0.75f, 0.55f, 0.25f), 2f);

            // Header title
            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            headerStyle.normal.textColor = new Color(0.9f, 0.85f, 0.7f);
            GUI.Label(new Rect(panelX, panelY + 4f, panelW, 20f), "— Color Collection —", headerStyle);

            // 3 Color Droplets
            float dropY = panelY + 24f;
            float colW = panelW / 3f;

            // Red Droplet
            DrawDropIndicator(new Rect(panelX, dropY, colW, 36f), "Red (1/1)", new Color(0.95f, 0.25f, 0.25f));

            // Green Droplet
            DrawDropIndicator(new Rect(panelX + colW, dropY, colW, 36f), "Green (1/1)", new Color(0.25f, 0.85f, 0.35f));

            // Blue Droplet
            DrawDropIndicator(new Rect(panelX + colW * 2f, dropY, colW, 36f), "Blue (1/1)", new Color(0.25f, 0.65f, 1f));

            // World Color Progress Bar
            float barW = 340f;
            float barH = 12f;
            float barX = panelX + (panelW - barW) * 0.5f;
            float barY = panelY + 66f;

            int progressPercent = Mathf.Clamp(GameSaveManager.HighestUnlockedLevel * 33 + 4, 33, 100);

            GUIStyle barLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            barLabelStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(panelX + 10, barY - 4f, 80f, 18f), "World Color:", barLabelStyle);

            // Bar background
            Rect barRect = new Rect(barX + 30f, barY, barW - 60f, barH);
            GUI.DrawTexture(barRect, MakeSolidTex(new Color(0.1f, 0.1f, 0.1f, 0.9f)));

            // Bar fill
            float fillW = (barRect.width * progressPercent) / 100f;
            GUI.DrawTexture(new Rect(barRect.x, barRect.y, fillW, barRect.height), _goldTex);
            DrawBorder(barRect, new Color(0.4f, 0.4f, 0.4f), 1f);

            GUI.Label(new Rect(barRect.xMax + 8f, barY - 4f, 40f, 18f), $"{progressPercent}%", barLabelStyle);
        }

        private void DrawDropIndicator(Rect r, string label, Color color)
        {
            GUIStyle dropStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            dropStyle.normal.textColor = color;
            GUI.Label(r, "● " + label, dropStyle);
        }

        private void DrawSettingsPanel()
        {
            float modalW = 270f;
            float modalH = 320f;
            float modalX = Screen.width - modalW - 24f;
            float modalY = Screen.height * 0.28f;

            Rect r = new Rect(modalX, modalY, modalW, modalH);
            GUI.DrawTexture(r, _cardTex);
            DrawBorder(r, new Color(0.6f, 0.45f, 0.25f), 2f);

            // Close 'X' button
            if (GUI.Button(new Rect(r.xMax - 32f, r.y + 10f, 22f, 22f), "X", GUI.skin.button))
            {
                _showSettings = false;
            }

            GUILayout.BeginArea(new Rect(modalX + 20, modalY + 16, modalW - 40, modalH - 32));

            GUILayout.Label("Settings", _settingsHeaderStyle);
            GUILayout.Space(16);

            GUILayout.Label($"Music: {Mathf.RoundToInt(GameSaveManager.MusicVolume * 100)}%", _labelStyle);
            float newMus = GUILayout.HorizontalSlider(GameSaveManager.MusicVolume, 0f, 1f);
            if (Mathf.Abs(newMus - GameSaveManager.MusicVolume) > 0.01f)
            {
                GameSaveManager.MusicVolume = newMus;
            }
            GUILayout.Space(14);

            GUILayout.Label($"Voice / SFX: {Mathf.RoundToInt(GameSaveManager.SFXVolume * 100)}%", _labelStyle);
            float newSfx = GUILayout.HorizontalSlider(GameSaveManager.SFXVolume, 0f, 1f);
            if (Mathf.Abs(newSfx - GameSaveManager.SFXVolume) > 0.01f)
            {
                GameSaveManager.SFXVolume = newSfx;
            }
            GUILayout.Space(16);

            bool muted = GUILayout.Toggle(GameSaveManager.IsMuted, " Mute Audio");
            if (muted != GameSaveManager.IsMuted)
            {
                GameSaveManager.IsMuted = muted;
            }
            GUILayout.Space(22);

            if (GUILayout.Button("Back", _navBtnStyle, GUILayout.Height(36)))
            {
                _showSettings = false;
            }

            GUILayout.EndArea();
        }

        private void DrawDevToolbar()
        {
            // Discreet test/evaluation helper at bottom-left for quick presentation/demo
            float devY = Screen.height - 30f;
            if (GUI.Button(new Rect(12f, devY, 140f, 22f), "Unlock All Levels"))
            {
                GameSaveManager.UnlockAllLevelsForTesting();
            }
            if (GUI.Button(new Rect(158f, devY, 110f, 22f), "Reset Progress"))
            {
                GameSaveManager.ResetProgress();
            }
        }

        private void DrawBorder(Rect r, Color c, float thickness)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
