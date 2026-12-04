using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly
{
    /// <summary>
    /// Persistent pause controller that lives across all gameplay levels.
    /// Provides an on-screen Pause button, ESC hotkey, Restart, Settings, and Quit.
    /// </summary>
    public sealed class UniversalPauseManager : MonoBehaviour
    {
        private static UniversalPauseManager _instance;
        public static UniversalPauseManager Instance => _instance;

        private bool _isPaused = false;
        private bool _showSettings = false;
        private CursorLockMode _previousLockMode = CursorLockMode.None;
        private bool _previousCursorVisible = true;

        private Texture2D _texDark;
        private Texture2D _texPanel;
        private Texture2D _texButton;
        private Texture2D _texBtnHover;
        private GUIStyle _btnStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _hudPauseBtnStyle;
        private bool _stylesInit = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            if (_instance == null)
            {
                GameObject host = new GameObject("[UniversalPauseManager]");
                DontDestroyOnLoad(host);
                _instance = host.AddComponent<UniversalPauseManager>();
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            GameSaveManager.ApplyAudio();
        }

        private void Update()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            // Don't operate pause inside main menu
            if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase))
            {
                if (_isPaused)
                {
                    Resume();
                }
                return;
            }

            // Keyboard ESC / P toggle
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
            }
        }

        public void TogglePause()
        {
            if (_isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        public void Pause()
        {
            _isPaused = true;
            _showSettings = false;
            Time.timeScale = 0f;

            _previousLockMode = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Resume()
        {
            _isPaused = false;
            _showSettings = false;
            Time.timeScale = 1f;

            Cursor.lockState = _previousLockMode;
            Cursor.visible = _previousCursorVisible;
        }

        public void RestartCurrentLevel()
        {
            Time.timeScale = 1f;
            _isPaused = false;
            string current = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(current);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            _isPaused = false;
            SceneManager.LoadScene("MainMenu");
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureTextures()
        {
            if (_texDark == null)
            {
                _texDark = MakeSolidTex(new Color(0.04f, 0.05f, 0.08f, 0.88f));
                _texPanel = MakeSolidTex(new Color(0.12f, 0.14f, 0.20f, 0.95f));
                _texButton = MakeSolidTex(new Color(0.18f, 0.26f, 0.38f, 0.95f));
                _texBtnHover = MakeSolidTex(new Color(0.28f, 0.45f, 0.68f, 1f));
            }

            if (!_stylesInit)
            {
                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _btnStyle.normal.textColor = Color.white;
                _btnStyle.normal.background = _texButton;
                _btnStyle.hover.textColor = new Color(1f, 0.95f, 0.6f);
                _btnStyle.hover.background = _texBtnHover;

                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 26,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _labelStyle.normal.textColor = Color.white;

                _hudPauseBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _hudPauseBtnStyle.normal.background = MakeSolidTex(new Color(0.1f, 0.12f, 0.18f, 0.85f));
                _hudPauseBtnStyle.normal.textColor = new Color(1f, 0.9f, 0.5f);
                _hudPauseBtnStyle.hover.background = MakeSolidTex(new Color(0.25f, 0.35f, 0.5f, 0.95f));
                _hudPauseBtnStyle.hover.textColor = Color.white;

                _stylesInit = true;
            }
        }

        private Texture2D MakeSolidTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            EnsureTextures();

            // 1. In-game HUD Control Bar (Top-Right: Fullscreen, Volume/Mute, Settings, Pause)
            if (!_isPaused)
            {
                float pad = 16f;
                float btnH = 34f;
                float btnW = 48f;
                float spacing = 8f;

                // Fullscreen icon toggle
                Rect fsRect = new Rect(Screen.width - btnW - pad, pad, btnW, btnH);
                if (GUI.Button(fsRect, Screen.fullScreen ? "WIN" : "FULL", _hudPauseBtnStyle))
                {
                    Screen.fullScreen = !Screen.fullScreen;
                }

                // Volume / Mute icon toggle
                Rect muteRect = new Rect(fsRect.x - btnW - spacing, pad, btnW, btnH);
                if (GUI.Button(muteRect, GameSaveManager.IsMuted ? "MUTE" : "VOL", _hudPauseBtnStyle))
                {
                    GameSaveManager.IsMuted = !GameSaveManager.IsMuted;
                }

                // Settings icon button (opens settings & audio directly)
                Rect settingsRect = new Rect(muteRect.x - btnW - spacing, pad, btnW, btnH);
                if (GUI.Button(settingsRect, "SET", _hudPauseBtnStyle))
                {
                    Pause();
                    _showSettings = true;
                }

                // Level 1 Health Bar (Top-Left)
                if (sceneName.Equals("SampleScene", System.StringComparison.OrdinalIgnoreCase) || sceneName.Equals("Level1", System.StringComparison.OrdinalIgnoreCase))
                {
                    DrawLevel1HealthBar();
                }

                // Pause button
                float pauseW = 76f;
                Rect pauseRect = new Rect(settingsRect.x - pauseW - spacing, pad, pauseW, btnH);
                if (GUI.Button(pauseRect, "PAUSE", _hudPauseBtnStyle))
                {
                    Pause();
                }
                return;
            }

            // 2. Fullscreen Dark Overlay
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texDark);

            // 3. Pause Modal Dialog
            float modalW = 440f;
            float modalH = _showSettings ? 420f : 380f;
            float modalX = (Screen.width - modalW) * 0.5f;
            float modalY = (Screen.height - modalH) * 0.5f;

            Rect modalRect = new Rect(modalX, modalY, modalW, modalH);
            GUI.DrawTexture(modalRect, _texPanel);

            // Gold decorative border
            DrawBorder(modalRect, new Color(0.85f, 0.70f, 0.30f), 2f);

            GUILayout.BeginArea(new Rect(modalX + 24, modalY + 20, modalW - 48, modalH - 40));

            if (!_showSettings)
            {
                // Main Pause Menu
                GUILayout.Label("GAME PAUSED", _titleStyle);
                GUILayout.Space(20);

                if (GUILayout.Button("RESUME", _btnStyle, GUILayout.Height(44)))
                {
                    Resume();
                }
                GUILayout.Space(10);

                if (GUILayout.Button("RESTART LEVEL", _btnStyle, GUILayout.Height(44)))
                {
                    RestartCurrentLevel();
                }
                GUILayout.Space(10);

                if (GUILayout.Button("SETTINGS", _btnStyle, GUILayout.Height(44)))
                {
                    _showSettings = true;
                }
                GUILayout.Space(10);

                if (GUILayout.Button("MAIN MENU", _btnStyle, GUILayout.Height(44)))
                {
                    ReturnToMainMenu();
                }
                GUILayout.Space(10);

                if (GUILayout.Button("QUIT GAME", _btnStyle, GUILayout.Height(40)))
                {
                    QuitGame();
                }
            }
            else
            {
                // In-Game Settings Menu
                GUILayout.Label("SETTINGS", _titleStyle);
                GUILayout.Space(18);

                GUILayout.Label($"Music Volume: {Mathf.RoundToInt(GameSaveManager.MusicVolume * 100)}%", _labelStyle);
                float newMus = GUILayout.HorizontalSlider(GameSaveManager.MusicVolume, 0f, 1f);
                if (Mathf.Abs(newMus - GameSaveManager.MusicVolume) > 0.01f)
                {
                    GameSaveManager.MusicVolume = newMus;
                }
                GUILayout.Space(14);

                GUILayout.Label($"Voice / SFX Volume: {Mathf.RoundToInt(GameSaveManager.SFXVolume * 100)}%", _labelStyle);
                float newSfx = GUILayout.HorizontalSlider(GameSaveManager.SFXVolume, 0f, 1f);
                if (Mathf.Abs(newSfx - GameSaveManager.SFXVolume) > 0.01f)
                {
                    GameSaveManager.SFXVolume = newSfx;
                }
                GUILayout.Space(16);

                bool isMuted = GUILayout.Toggle(GameSaveManager.IsMuted, " Mute All Audio", GUILayout.Height(26));
                if (isMuted != GameSaveManager.IsMuted)
                {
                    GameSaveManager.IsMuted = isMuted;
                }
                GUILayout.Space(10);

                bool isFullscreen = GUILayout.Toggle(Screen.fullScreen, " Fullscreen Mode", GUILayout.Height(26));
                if (isFullscreen != Screen.fullScreen)
                {
                    Screen.fullScreen = isFullscreen;
                }
                GUILayout.Space(20);

                if (GUILayout.Button("BACK", _btnStyle, GUILayout.Height(42)))
                {
                    _showSettings = false;
                }
            }

            GUILayout.EndArea();
        }

        private void DrawBorder(Rect r, Color c, float thickness)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), _texDark);
            GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), _texDark);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), _texDark);
            GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), _texDark);
            GUI.color = old;
        }

        private void DrawLevel1HealthBar()
        {
            float w = 220f;
            float h = 26f;
            float x = 20f;
            float y = 16f;

            Rect trackRect = new Rect(x, y, w, h);

            // Outer dark background
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.06f, 0.10f, 0.92f);
            GUI.DrawTexture(trackRect, _texDark);

            AriHealth ariHp = AriHealth.I ?? Object.FindAnyObjectByType<AriHealth>();
            if (ariHp == null)
            {
                GameObject ari = GameObject.Find("Ari") ?? GameObject.FindWithTag("Player");
                if (ari != null)
                {
                    ariHp = ari.GetComponent<AriHealth>() ?? ari.AddComponent<AriHealth>();
                }
            }

            float fraction = ariHp != null ? ariHp.Fraction : 1f;
            float pad = 3f;
            float fillW = Mathf.Max(0f, (w - pad * 2f) * fraction);

            Color fillColor = (ariHp != null && ariHp.IsLow)
                ? new Color(0.95f, 0.2f, 0.2f, 0.95f)
                : fraction > 0.5f
                    ? new Color(0.2f, 0.85f, 0.45f, 0.95f)
                    : new Color(1f, 0.75f, 0.2f, 0.95f);

            GUI.color = fillColor;
            GUI.DrawTexture(new Rect(x + pad, y + pad, fillW, h - pad * 2f), _texDark);

            // Border
            GUI.color = new Color(0.25f, 0.75f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width, 1.5f), _texDark);
            GUI.DrawTexture(new Rect(trackRect.x, trackRect.yMax - 1.5f, trackRect.width, 1.5f), _texDark);
            GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, 1.5f, trackRect.height), _texDark);
            GUI.DrawTexture(new Rect(trackRect.xMax - 1.5f, trackRect.y, 1.5f, trackRect.height), _texDark);

            GUI.color = prev;

            string hpText = $"HEALTH  {Mathf.CeilToInt(fraction * 100f)}%";
            GUIStyle textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            textStyle.normal.textColor = Color.white;

            GUIStyle shadowStyle = new GUIStyle(textStyle);
            shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.9f);

            GUI.Label(new Rect(trackRect.x + 1f, trackRect.y + 1f, trackRect.width, trackRect.height), hpText, shadowStyle);
            GUI.Label(trackRect, hpText, textStyle);
        }
    }
}
