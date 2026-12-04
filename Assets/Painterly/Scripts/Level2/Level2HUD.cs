using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Level 2 HUD")]
    [DefaultExecutionOrder(-50)]
    public class Level2HUD : MonoBehaviour
    {
        public static Level2HUD Instance { get; private set; }

        private HealthSystem _playerHealth;
        private Texture2D _whiteTex;
        private GUIStyle _objStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _boldStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _defeatTitleStyle;
        private GUIStyle _victoryTitleStyle;
        private GUIStyle _unlockedStyle;
        private int _cachedScreenHeight = -1;

        private bool _isVictory;
        private bool _isDefeat;

        public bool IsVictory => _isVictory;
        public bool IsDefeat => _isDefeat;
        private bool _isFullMapOpen;

        // Map coordinate bounds matching Level 2 world
        private const float WorldMinX = -100f;
        private const float WorldMaxX = 100f;
        private const float WorldMinZ = -30f;
        private const float WorldMaxZ = 830f;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                _playerHealth = ari.GetComponent<HealthSystem>();
                if (_playerHealth != null)
                {
                    _playerHealth.OnDied += HandlePlayerDied;
                }
            }

            MangoTreeRoots.OnLevel2Completed += HandleVictory;
            MasterPaintingCanvas.OnPaintingCompleted += HandleVictory;
            MasterPaintingCanvas.OnWorldColorRestored += HandleVictory;
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnDied -= HandlePlayerDied;
            MangoTreeRoots.OnLevel2Completed -= HandleVictory;
            MasterPaintingCanvas.OnPaintingCompleted -= HandleVictory;
            MasterPaintingCanvas.OnWorldColorRestored -= HandleVictory;
        }

        private void HandlePlayerDied()
        {
            _isDefeat = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandlePaintingCompleted()
        {
            // Painting completed event
        }

        public void ShowVictory()
        {
            HandleVictory();
        }

        private bool _victoryTriggered = false;

        private void HandleVictory()
        {
            if (_victoryTriggered) return;
            _victoryTriggered = true;
            _isVictory = true;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Play Mono's Green Unlocked victory line with audio voiceover
            DialogueUIL2.ShowDialogueSequence(new DialogueUIL2.DialogueLine[]
            {
                new DialogueUIL2.DialogueLine("Mono", "The Green Color is unlocked! We have restored the forest's vibrant green pigment. The next color is hidden in the water.")
            }, onComplete: null);
        }

        private void Update()
        {
            if (_isVictory)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                if (Keyboard.current != null)
                {
                    if (Keyboard.current.rKey.wasPressedThisFrame)
                    {
                        ReplayLevel2();
                        return;
                    }
                    if (Keyboard.current.digit1Key.wasPressedThisFrame ||
                        Keyboard.current.numpad1Key.wasPressedThisFrame)
                    {
                        GoToLevel1();
                        return;
                    }
                    if (Keyboard.current.enterKey.wasPressedThisFrame ||
                        Keyboard.current.spaceKey.wasPressedThisFrame ||
                        Keyboard.current.digit3Key.wasPressedThisFrame ||
                        Keyboard.current.numpad3Key.wasPressedThisFrame)
                    {
                        GoToLevel3();
                        return;
                    }
                    if (Keyboard.current.escapeKey.wasPressedThisFrame)
                    {
                        ExploreForest();
                        return;
                    }
                }
            }
            else if (MasterPaintingCanvas.Instance != null && MasterPaintingCanvas.Instance.IsComplete)
            {
                if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
                {
                    _isVictory = true;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.f1Key.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("SampleScene");
                    return;
                }

                if (MapSystemL2.Instance == null && Keyboard.current.mKey.wasPressedThisFrame)
                {
                    _isFullMapOpen = !_isFullMapOpen;
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame && _isFullMapOpen)
                {
                    _isFullMapOpen = false;
                }

                if (Keyboard.current.hKey.wasPressedThisFrame)
                {
                    MonoGuideL2 guide = Object.FindAnyObjectByType<MonoGuideL2>();
                    if (guide != null) guide.TriggerHint();
                }
            }
        }

        private void EnsureStyles()
        {
            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }

            if (_cachedScreenHeight != Screen.height || _objStyle == null)
            {
                _cachedScreenHeight = Screen.height;

                _objStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.017f), 12, 17),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    normal = { textColor = Color.white }
                };

                _smallStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.015f), 10, 15),
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.85f, 0.95f, 1f, 0.85f) }
                };

                _boldStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.017f), 11, 16),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.3f, 0.95f, 0.5f) }
                };

                _headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.016f), 11, 15),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.4f, 0.85f, 1f) }
                };

                _defeatTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.032f), 24, 34),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    normal = { textColor = new Color(1f, 0.25f, 0.25f) }
                };

                _victoryTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.034f), 26, 36),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    normal = { textColor = new Color(0.35f, 1.0f, 0.5f) }
                };

                _unlockedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.020f), 15, 20),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    normal = { textColor = new Color(0.2f, 1.0f, 0.5f) }
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (_isDefeat)
            {
                DrawDefeatScreen();
                return;
            }

            if (_isVictory)
            {
                DrawVictoryScreen();
                return;
            }

            DrawLowHealthPulse();
            DrawHealthBar();
            DrawFragmentCounter();
            DrawObjectiveBanner();

            if (MapSystemL2.Instance == null)
            {
                DrawMinimapAndCompass();

                if (_isFullMapOpen)
                {
                    DrawFullTacticalMap();
                }
            }
        }

        private void DrawLowHealthPulse()
        {
            if (_playerHealth == null) return;
            float hpPct = (float)_playerHealth.CurrentHealth / _playerHealth.MaxHealth;
            if (hpPct <= 0.35f && !_isDefeat)
            {
                float pulse = (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f;
                Color prev = GUI.color;
                GUI.color = new Color(0.85f, 0.05f, 0.05f, 0.18f * pulse);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
                GUI.color = prev;
            }
        }

        private void DrawHealthBar()
        {
            float w = 220f;
            float h = 26f;
            float x = 20f;
            float y = 20f;

            DrawGlass(new Rect(x, y, w, h), new Color(0.05f, 0.08f, 0.12f, 0.85f), new Color(0.2f, 0.7f, 1f, 0.65f));

            if (_playerHealth != null)
            {
                float pct = Mathf.Clamp01((float)_playerHealth.CurrentHealth / _playerHealth.MaxHealth);
                float pad = 3f;
                float fillW = (w - pad * 2f) * pct;

                Color fillColor = pct > 0.5f
                    ? new Color(0.2f, 0.85f, 0.45f, 0.95f)
                    : pct > 0.25f
                        ? new Color(1f, 0.75f, 0.2f, 0.95f)
                        : new Color(0.95f, 0.2f, 0.2f, 0.95f);

                Color prev = GUI.color;
                GUI.color = fillColor;
                GUI.DrawTexture(new Rect(x + pad, y + pad, fillW, h - pad * 2f), _whiteTex);
                GUI.color = prev;

                string hpText = $"HEALTH  {_playerHealth.CurrentHealth}/{_playerHealth.MaxHealth}";
                GUI.Label(new Rect(x, y, w, h), hpText, _objStyle);
            }
        }

        private void DrawFragmentCounter()
        {
            float w = 220f;
            float h = 28f;
            float x = 20f;
            float y = 52f;

            DrawGlass(new Rect(x, y, w, h), new Color(0.05f, 0.08f, 0.12f, 0.85f), new Color(0.2f, 0.7f, 1f, 0.65f));

            int count = FragmentPickup.FragmentsCollected;
            int placed = MasterPaintingCanvas.Instance != null ? MasterPaintingCanvas.Instance.PiecesPlaced : 0;
            string txt = $"PUZZLE: {placed}/3 Placed  [{ (count>=1?"1✓":"1-") }|{ (count>=2?"2✓":"2-") }|{ (count>=3?"3✓":"3-") }]";

            Color prev = GUI.color;
            GUI.color = count >= 3 ? new Color(0.35f, 1f, 0.5f) : new Color(0.3f, 0.85f, 1f);
            GUI.Label(new Rect(x, y, w, h), txt, _smallStyle);
            GUI.color = prev;
        }

        private void DrawObjectiveBanner()
        {
            string objText = "Restore the Forest by completing the Master Painting";
            if (ObjectiveManager.Instance != null)
            {
                objText = ObjectiveManager.Instance.CurrentObjectiveText;
            }

            float w = Mathf.Min(840f, Screen.width * 0.78f);
            float h = 36f;
            float x = (Screen.width - w) * 0.5f;
            float y = 16f;

            DrawGlass(new Rect(x, y, w, h), new Color(0.04f, 0.07f, 0.12f, 0.92f), new Color(0.2f, 0.75f, 1f, 0.85f));

            string display = $"MISSION: {objText}";
            GUI.Label(new Rect(x, y, w, h), display, _objStyle);
        }

        private void DrawMinimapAndCompass()
        {
            float size = 130f;
            float pad = 18f;
            float x = Screen.width - size - pad;
            float y = Screen.height - size - pad;

            DrawGlass(new Rect(x, y, size, size), new Color(0.04f, 0.07f, 0.12f, 0.88f), new Color(0.2f, 0.75f, 1f, 0.75f));

            Vector2 center = new Vector2(x + size * 0.5f, y + size * 0.5f);
            float radius = (size - 12f) * 0.5f;

            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                float ariYaw = ari.transform.eulerAngles.y;
                float northAngle = -ariYaw * Mathf.Deg2Rad;
                Vector2 northDir = new Vector2(Mathf.Sin(northAngle), -Mathf.Cos(northAngle));
                Vector2 northPos = center + northDir * (radius - 8f);

                Color prev = GUI.color;
                GUI.color = new Color(1f, 0.35f, 0.25f, 0.95f);
                GUI.Label(new Rect(northPos.x - 10f, northPos.y - 10f, 20f, 20f), "N", _headerStyle);
                GUI.color = prev;

                // Center player icon
                GUI.color = new Color(0.3f, 0.9f, 1f);
                GUI.DrawTexture(new Rect(center.x - 4f, center.y - 4f, 8f, 8f), _whiteTex);
                GUI.color = prev;
            }

            // Map hint toggle label
            GUI.Label(new Rect(x, y + size - 18f, size, 16f), "[M] MAP", _smallStyle);
        }

        private void DrawFullTacticalMap()
        {
            float mapW = Mathf.Min(680f, Screen.width * 0.85f);
            float mapH = Mathf.Min(560f, Screen.height * 0.85f);
            float mx = (Screen.width - mapW) * 0.5f;
            float my = (Screen.height - mapH) * 0.5f;

            DrawGlass(new Rect(mx, my, mapW, mapH), new Color(0.03f, 0.06f, 0.10f, 0.96f), new Color(0.2f, 0.8f, 1f, 0.95f));

            GUI.Label(new Rect(mx, my + 14f, mapW, 30f), "LEVEL 2 TACTICAL MAP - FOREST OF WHISPERS", _headerStyle);
        }

        private void DrawDefeatScreen()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.01f, 0.01f, 0.92f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
            GUI.color = prev;

            float boxW = 600f;
            float boxH = 250f;
            float bx = (Screen.width - boxW) * 0.5f;
            float by = (Screen.height - boxH) * 0.5f;

            DrawGlass(new Rect(bx, by, boxW, boxH), new Color(0.12f, 0.03f, 0.03f, 0.95f), new Color(0.95f, 0.2f, 0.2f, 0.9f));

            GUI.Label(new Rect(bx, by + 24f, boxW, 40f), "ARI WAS OVERWHELMED", _defeatTitleStyle);
            GUI.Label(new Rect(bx, by + 82f, boxW, 30f), "The dark smudged ink has drained Ari's color.", _objStyle);

            if (GUI.Button(new Rect(bx + (boxW - 200f) * 0.5f, by + 160f, 200f, 48f), "TRY AGAIN"))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        private void DrawVictoryScreen()
        {
            // Cinematic letterbox bars (top & bottom) with soft translucent tint
            Color prev = GUI.color;
            GUI.color = new Color(0.01f, 0.03f, 0.02f, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 50f), _whiteTex);
            GUI.DrawTexture(new Rect(0, Screen.height - 50f, Screen.width, 50f), _whiteTex);
            GUI.color = prev;

            GUI.Label(new Rect(0, 10f, Screen.width, 32f), "✦ ECHOES OF THE FORGOTTEN PAINTER  •  CHAPTER 2 ✦", _objStyle);

            // Centered Victory Glass Card with ample breathing room to avoid overlapping with anything
            float boxW = Mathf.Min(880f, Screen.width - 40f);
            float boxH = 310f;
            float bx = (Screen.width - boxW) * 0.5f;
            float by = (Screen.height - boxH) * 0.5f;

            DrawGlass(new Rect(bx, by, boxW, boxH), 
                      new Color(0.02f, 0.06f, 0.03f, 0.94f), 
                      new Color(0.2f, 0.95f, 0.55f, 0.95f));

            GUI.Label(new Rect(bx, by + 18f, boxW, 40f), "★ LEVEL 2 COMPLETE ★", _victoryTitleStyle);

            // Vibrant Green Color Unlocked Banner
            float badgeW = Mathf.Min(520f, boxW - 40f);
            float badgeH = 38f;
            float badgeX = bx + (boxW - badgeW) * 0.5f;
            float badgeY = by + 68f;
            DrawGlass(new Rect(badgeX, badgeY, badgeW, badgeH), 
                      new Color(0.06f, 0.35f, 0.16f, 0.92f), 
                      new Color(0.35f, 1.0f, 0.55f, 1f));

            // Green color swatch icon
            Color prevC = GUI.color;
            GUI.color = new Color(0.2f, 1.0f, 0.45f, 1f);
            GUI.DrawTexture(new Rect(badgeX + 16f, badgeY + 9f, 20f, 20f), _whiteTex);
            GUI.color = prevC;

            GUI.Label(new Rect(badgeX + 42f, badgeY + 4f, badgeW - 54f, 30f), "GREEN COLOR IS UNLOCKED!", _unlockedStyle);

            GUI.Label(new Rect(bx, by + 120f, boxW, 26f), "The Living Painting is Restored! Green paint energy now flows into Ari's palette.", _objStyle);
            GUI.Label(new Rect(bx, by + 152f, boxW, 24f), "Forest Color Restored  •  Green Color Palette Unlocked  •  Saved to Profile", _boldStyle);

            // Action Buttons: RETRY LEVEL 2, GO ON LEVEL 3, GO IN LEVEL 1, EXPLORE FOREST
            float btnH = 48f;
            float btnY = by + 215f;
            float spacing = 12f;

            float btn1W = 180f;
            float btn2W = 230f;
            float btn3W = 190f;
            float btn4W = 160f;
            float totalBtnW = btn1W + btn2W + btn3W + btn4W + spacing * 3f;
            float startX = bx + (boxW - totalBtnW) * 0.5f;

            // 1. RETRY / REPLAY LEVEL 2
            if (GUI.Button(new Rect(startX, btnY, btn1W, btnH), "RETRY LEVEL 2 [R]"))
            {
                ReplayLevel2();
            }

            // 2. GO ON LEVEL 3 (Highlighted primary action button)
            startX += btn1W + spacing;
            Color savedBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.15f, 0.85f, 0.42f, 1f);
            if (GUI.Button(new Rect(startX, btnY, btn2W, btnH), "GO ON LEVEL 3  >> [Enter]"))
            {
                GoToLevel3();
            }
            GUI.backgroundColor = savedBg;

            // 3. GO IN LEVEL 1 / MAIN MENU
            startX += btn2W + spacing;
            if (GUI.Button(new Rect(startX, btnY, btn3W, btnH), "GO IN LEVEL 1 [1]"))
            {
                GoToLevel1();
            }

            // 4. EXPLORE FOREST
            startX += btn3W + spacing;
            if (GUI.Button(new Rect(startX, btnY, btn4W, btnH), "EXPLORE [Esc]"))
            {
                ExploreForest();
            }
        }

        public void ReplayLevel2()
        {
            _isVictory = false;
            FragmentPickup.ResetCollected();
            CheckpointManagerL2.SetCheckpoint(0);
            Time.timeScale = 1f;

            if (AriFollowCamera.Instance != null)
            {
                AriFollowCamera.Instance.ResetVictoryCinematic();
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToLevel1()
        {
            _isVictory = false;
            Time.timeScale = 1f;

            if (AriFollowCamera.Instance != null)
            {
                AriFollowCamera.Instance.ResetVictoryCinematic();
            }

            Debug.Log("[Echoes] Returning to Level 1 / Main Scene...");
            SceneManager.LoadScene("SampleScene");
        }

        public void GoToLevel3()
        {
            _isVictory = false;
            Time.timeScale = 1f;

            if (AriFollowCamera.Instance != null)
            {
                AriFollowCamera.Instance.ResetVictoryCinematic();
            }

            Debug.Log("[Echoes] Advancing to Level 3...");
            SceneManager.LoadScene("Level3");
        }

        public void ExploreForest()
        {
            _isVictory = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (AriFollowCamera.Instance != null)
            {
                AriFollowCamera.Instance.ResetVictoryCinematic();
            }
        }

        private void DrawGlass(Rect rect, Color fill, Color border)
        {
            Color prev = GUI.color;

            // Fill
            GUI.color = fill;
            GUI.DrawTexture(rect, _whiteTex);

            // 1px Border
            GUI.color = border;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 1.5f, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 1.5f, rect.height), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - 1.5f, rect.y, 1.5f, rect.height), _whiteTex);

            GUI.color = prev;
        }
    }
}
