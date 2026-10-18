using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.Level3
{
    /// <summary>
    /// Level3HUD - User Interface for Level 3 (The Forgotten Archives / Azure Archipelago).
    /// Displays world header, docked bubble shooter minigame overlay with glass frame,
    /// and mode switching prompts.
    /// </summary>
    [AddComponentMenu("Echoes/Level 3/Level 3 HUD")]
    public class Level3HUD : MonoBehaviour
    {
        public static Level3HUD Instance { get; private set; }

        private Texture2D _whiteTex;
        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _terminalTitleStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _hpStyle;
        private GUIStyle _unlockedStyle;

        private Echoes.Painterly.Level2.HealthSystem _playerHealth;
        private float _welcomeTimer = 8.0f;
        private bool _hideWelcomeCard = false;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (_welcomeTimer > 0f)
            {
                _welcomeTimer -= Time.deltaTime;
                if (_welcomeTimer <= 0f) _hideWelcomeCard = true;
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.f2Key.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("Level2");
                }
                else if (Keyboard.current.f1Key.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("SampleScene");
                }
                else if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    PlayerPrefs.DeleteKey("Level3Restored");
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
            }
        }

        private void EnsureStyles()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.35f, 0.95f, 1.0f) }
                };

                _subStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.9f, 0.95f, 1.0f) }
                };

                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };

                _terminalTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.35f, 0.95f, 1.0f) }
                };

                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.85f, 0.95f, 1.0f) }
                };

                _hpStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                };

                _unlockedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.95f, 0.98f, 1.0f) }
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Ari Health Bar, Mode State, and Unlocked Pigments
            DrawHealthBar();

            // Top Header Banner
            float topW = 580f;
            float topH = 32f;
            float tx = (Screen.width - topW) * 0.5f;
            DrawGlass(new Rect(tx, 12f, topW, topH), new Color(0.02f, 0.08f, 0.16f, 0.88f), new Color(0.25f, 0.85f, 1.0f, 0.85f));
            GUI.Label(new Rect(tx, 12f, topW, topH), "CHAPTER 3: THE AZURE ARCHIPELAGO & RUINED TERMINAL", _subStyle);

            // Wave Status Banner
            var spawner = Level3WaveSpawner.Instance;
            if (spawner != null && spawner.CurrentWaveNumber > 0)
            {
                float waveW = 480f;
                float waveH = 28f;
                float wx = (Screen.width - waveW) * 0.5f;
                float wy = 48f;

                if (spawner.IsWaitingForNextWave)
                {
                    int sec = Mathf.CeilToInt(spawner.NextWaveCooldown);
                    DrawGlass(new Rect(wx, wy, waveW, waveH), new Color(0.02f, 0.14f, 0.18f, 0.90f), new Color(0.2f, 0.9f, 0.6f, 0.95f));
                    GUI.Label(new Rect(wx, wy, waveW, waveH), $"🛡️ WAVE {spawner.CurrentWaveNumber} CLEARED! Next wave in {sec}s — Focus on puzzle!", _subStyle);
                }
                else if (spawner.AliveCount > 0)
                {
                    DrawGlass(new Rect(wx, wy, waveW, waveH), new Color(0.18f, 0.04f, 0.04f, 0.92f), new Color(1.0f, 0.35f, 0.2f, 0.95f));
                    GUI.Label(new Rect(wx, wy, waveW, waveH), $"⚠️ WAVE {spawner.CurrentWaveNumber}: {spawner.AliveCount} ENEMIES ATTACKING! [TAB] TO FIGHT", _subStyle);
                }
            }

            // Minigame Overlay (Docked Bottom-Right)
            DrawMinigameOverlay();

            // Combat [A] ATTACK Action Button (Active in Combat Mode with Green Pigment)
            bool isCombat = ModeSwitcher.Instance == null || !ModeSwitcher.Instance.IsPuzzleMode;
            if (isCombat)
            {
                float btnW = 190f;
                float btnH = 54f;
                float bx = Screen.width - btnW - 24f;
                float by = Screen.height - btnH - 24f;

                DrawGlass(new Rect(bx, by, btnW, btnH), new Color(0.04f, 0.18f, 0.06f, 0.95f), new Color(0.20f, 0.96f, 0.42f, 1.0f));
                if (GUI.Button(new Rect(bx, by, btnW, btnH), "⚔ [A] GREEN ATTACK", _btnStyle))
                {
                    if (Echoes.Painterly.Level2.BlueBrushShooter.Instance != null)
                    {
                        Echoes.Painterly.Level2.BlueBrushShooter.Instance.TriggerAttack();
                    }
                }
            }

            // Initial Welcome Card (Only shown early before player begins terminal puzzle)
            if (!_hideWelcomeCard && (TerminalInteractable.Instance == null || !TerminalInteractable.Instance.IsActivated))
            {
                float cardW = 680f;
                float cardH = 180f;
                float cx = (Screen.width - cardW) * 0.5f;
                float cy = Screen.height - 210f;

                DrawGlass(new Rect(cx, cy, cardW, cardH), new Color(0.02f, 0.07f, 0.15f, 0.92f), new Color(0.25f, 0.90f, 1.0f, 0.95f));

                GUI.Label(new Rect(cx, cy + 14f, cardW, 32f), "★ LEVEL 3: AZURE SHORES & RUINED TERMINAL ★", _titleStyle);
                GUI.Label(new Rect(cx, cy + 50f, cardW, 24f), "Find the ancient ruined terminal on the shore. Press [E] to start the subgame.", _subStyle);
                GUI.Label(new Rect(cx, cy + 74f, cardW, 24f), "Solve the bubble puzzle to restore color to the sea while repelling enemy waves!", _subStyle);

                if (GUI.Button(new Rect(cx + cardW - 130f, cy + 130f, 110f, 34f), "DISMISS", _btnStyle))
                {
                    _hideWelcomeCard = true;
                }
            }
        }

        private void DrawHealthBar()
        {
            if (_playerHealth == null)
            {
                var ari = GameObject.FindWithTag("Player");
                if (ari != null) _playerHealth = ari.GetComponent<Echoes.Painterly.Level2.HealthSystem>();
            }

            float x = 20f;
            float y = 14f;
            float barW = 200f;
            float barH = 22f;

            int currentHp = _playerHealth != null ? _playerHealth.CurrentHealth : 100;
            int maxHp = _playerHealth != null ? _playerHealth.MaxHealth : 100;
            float fillPct = Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp));

            // Background & Border
            DrawGlass(new Rect(x, y, barW, barH), new Color(0.04f, 0.08f, 0.12f, 0.90f), new Color(0.2f, 0.8f, 0.4f, 0.9f));

            // Fill
            Color hpColor = fillPct > 0.4f ? new Color(0.15f, 0.85f, 0.35f, 0.95f) : new Color(0.95f, 0.25f, 0.25f, 0.95f);
            Color prev = GUI.color;
            GUI.color = hpColor;
            GUI.DrawTexture(new Rect(x + 2f, y + 2f, (barW - 4f) * fillPct, barH - 4f), _whiteTex);
            GUI.color = prev;

            // HP text
            GUI.Label(new Rect(x, y, barW, barH), $"♥ ARI HEALTH  {currentHp} / {maxHp}", _hpStyle);

            // Puzzle / Combat Indicator button directly below
            float modeY = y + barH + 6f;
            float modeW = barW;
            float modeH = 24f;
            bool isPuzzle = ModeSwitcher.Instance != null && ModeSwitcher.Instance.IsPuzzleMode;
            Color modeBorder = isPuzzle ? new Color(0.25f, 0.95f, 1.0f, 0.9f) : new Color(1.0f, 0.6f, 0.2f, 0.9f);
            Color modeBg = isPuzzle ? new Color(0.02f, 0.15f, 0.25f, 0.90f) : new Color(0.25f, 0.10f, 0.02f, 0.90f);
            DrawGlass(new Rect(x, modeY, modeW, modeH), modeBg, modeBorder);
            string modeStr = isPuzzle ? "★ PUZZLE ACTIVE [TAB]" : "⚔ COMBAT ACTIVE [TAB]";
            GUI.Label(new Rect(x, modeY, modeW, modeH), modeStr, _terminalTitleStyle);

            // Unlocked pigments directly below mode indicator
            float unlockY = modeY + modeH + 6f;
            float unlockH = 24f;
            DrawGlass(new Rect(x, unlockY, modeW, unlockH), new Color(0.02f, 0.08f, 0.12f, 0.92f), new Color(0.2f, 0.96f, 0.4f, 0.95f));
            GUI.Label(new Rect(x, unlockY, modeW, unlockH), "🎨 UNLOCKED: 🔴 RED ✓ | 🟢 GREEN ✓", _unlockedStyle);
        }

        private void DrawMinigameOverlay()
        {
            if (MiniGameScreen.Instance == null || MiniGameScreen.Instance.TargetTexture == null) return;

            bool isPuzzle = ModeSwitcher.Instance != null && ModeSwitcher.Instance.IsPuzzleMode;
            if (!isPuzzle)
            {
                MiniGameScreen.Instance.GuiOverlayRect = Rect.zero;
                return;
            }

            float previewW = 340f;
            float previewH = 390f;
            float pad = 20f;
            float px = Screen.width - previewW - pad;
            float py = Screen.height - previewH - pad;

            Color borderColor = new Color(0.25f, 0.95f, 1.0f, 1.0f);
            Color headerColor = new Color(0.04f, 0.22f, 0.38f, 0.95f);

            // Container frame
            DrawGlass(new Rect(px, py, previewW, previewH), new Color(0.02f, 0.04f, 0.08f, 0.95f), borderColor);

            // Top title banner
            float barH = 26f;
            DrawGlass(new Rect(px, py, previewW, barH), headerColor, borderColor);
            string headerText = "● PUZZLE ACTIVE (CLICK TO SHOOT)";
            GUI.Label(new Rect(px, py, previewW, barH), headerText, _terminalTitleStyle);

            // Render minigame texture
            float texMargin = 4f;
            float texX = px + texMargin;
            float texY = py + barH + 2f;
            float texW = previewW - (texMargin * 2f);
            float texH = previewH - barH - texMargin - 40f;

            Rect minigameRect = new Rect(texX, texY, texW, texH);
            GUI.DrawTexture(minigameRect, MiniGameScreen.Instance.TargetTexture, ScaleMode.StretchToFill);

            // Inform MiniGameScreen of this exact GUI rect for input mapping
            MiniGameScreen.Instance.GuiOverlayRect = minigameRect;

            // Target Pop Progress
            var shooter = MiniGameScreen.Instance.Shooter;
            if (shooter != null && shooter.Core != null)
            {
                float progY = py + previewH - 36f;
                int rem = shooter.Core.TotalBubblesRemaining;
                GUI.Label(new Rect(px, progY, previewW, 16f), $"BUBBLES REMAINING: {rem}", _terminalTitleStyle);
            }

            // Bottom hint bar
            float bottomY = py + previewH - 18f;
            GUI.Label(new Rect(px, bottomY, previewW, 16f), "[TAB] Toggle Mode  |  [R] Restart  |  Click to Shoot", _hintStyle);
        }

        private void DrawGlass(Rect rect, Color fill, Color border)
        {
            Color prev = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(rect, _whiteTex);

            GUI.color = border;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 1.5f, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 1.5f, rect.height), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - 1.5f, rect.y, 1.5f, rect.height), _whiteTex);
            GUI.color = prev;
        }
    }
}
