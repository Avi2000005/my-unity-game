using UnityEngine;
using UnityEngine.InputSystem;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Mode Switcher")]
    public class ModeSwitcher : MonoBehaviour
    {
        public static ModeSwitcher Instance { get; private set; }

        public enum GameMode
        {
            Combat,
            Puzzle
        }

        [Header("Configuration")]
        [SerializeField] private Level3Config config;

        [Header("Mode State")]
        [SerializeField] private GameMode currentMode = GameMode.Combat;
        [SerializeField] private bool canSwitchMode = true;

        private AriMover _ariMover;
        private BlueBrushShooter _brushShooter;
        private HealthSystem _ariHealth;
        private Level3WaveSpawner _waveSpawner;
        private BubbleShooterController _bubbleShooter;

        private float _redFlashTimer;
        private float _monoWarnCooldown;
        private bool _isEnemyNearWarning;

        private GUIStyle _modeBadgeStyle;
        private GUIStyle _subBadgeStyle;
        private GUIStyle _warnStyle;

        public GameMode CurrentMode => currentMode;
        public bool IsPuzzleMode => currentMode == GameMode.Puzzle;
        public Level3Config Config => config != null ? config : Level3Config.Instance;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level3Config.Instance;
            canSwitchMode = true;
        }

        private void Start()
        {
            FindAriReferences();
            _waveSpawner = FindAnyObjectByType<Level3WaveSpawner>();
            _bubbleShooter = FindAnyObjectByType<BubbleShooterController>();

            if (_bubbleShooter != null)
            {
                _bubbleShooter.OnAriDamagedByDanger += HandleAriDangerDamage;
            }

            ApplyModeState();
        }

        private void FindAriReferences()
        {
            GameObject ari = GameObject.Find("Ari") ?? GameObject.FindWithTag("Player");
            if (ari != null)
            {
                _ariMover = ari.GetComponent<AriMover>();
                _brushShooter = ari.GetComponent<BlueBrushShooter>();
                _ariHealth = ari.GetComponent<HealthSystem>();

                if (_ariHealth != null)
                {
                    _ariHealth.OnDamaged += HandleAriDamaged;
                }
            }
        }

        public void EnableModeSwitching(bool enable)
        {
            canSwitchMode = enable;
        }

        public void SetMode(GameMode newMode)
        {
            currentMode = newMode;
            ApplyModeState();
        }

        public void ToggleMode()
        {
            SetMode(currentMode == GameMode.Puzzle ? GameMode.Combat : GameMode.Puzzle);
        }

        private void ApplyModeState()
        {
            if (_ariMover == null || _brushShooter == null) FindAriReferences();

            bool puzzle = currentMode == GameMode.Puzzle;

            // Freeze or unfreeze Ari mover and combat shooter
            if (_ariMover != null) _ariMover.Frozen = puzzle;
            if (_brushShooter != null) _brushShooter.IsFrozen = puzzle;

            if (MiniGameScreen.Instance != null)
            {
                MiniGameScreen.Instance.SetMode(puzzle);
            }

            Debug.Log($"[Echoes] Switched Mode to: {currentMode}");
        }

        private void Update()
        {
            if (!canSwitchMode) return;

            // Alternate modes with Tab key
            bool tabPressed = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
            try { if (!tabPressed && Input.GetKeyDown(KeyCode.Tab)) tabPressed = true; } catch { }

            if (tabPressed)
            {
                ToggleMode();
            }

            // Damage red flash timer
            if (_redFlashTimer > 0f)
            {
                _redFlashTimer -= Time.deltaTime;
            }

            // Mono proximity warning while in Puzzle mode
            if (currentMode == GameMode.Puzzle)
            {
                CheckEnemyProximity();
            }
            else
            {
                _isEnemyNearWarning = false;
            }
        }

        private void CheckEnemyProximity()
        {
            if (_ariMover == null) FindAriReferences();
            if (_ariMover == null) return;

            Vector3 ariPos = _ariMover.transform.position;
            float warnDist = Config.monoWarningDistance;
            bool enemyNear = false;

            if (_waveSpawner != null)
            {
                var enemies = _waveSpawner.AliveEnemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i] != null)
                    {
                        float d = Vector3.Distance(ariPos, enemies[i].transform.position);
                        if (d <= warnDist)
                        {
                            enemyNear = true;
                            break;
                        }
                    }
                }
            }

            _isEnemyNearWarning = enemyNear;

            if (enemyNear)
            {
                _monoWarnCooldown -= Time.deltaTime;
                if (_monoWarnCooldown <= 0f)
                {
                    _monoWarnCooldown = 5.0f; // Warn every 5s
                    DialogueUIL2.ShowDialogueDirect("Mono", Config.monoWarningNearEnemy);
                }
            }
            else
            {
                _monoWarnCooldown = 0f;
            }
        }

        private void HandleAriDamaged(int damage, Vector3 hitPoint)
        {
            TriggerRedFlash();
        }

        private void HandleAriDangerDamage(int damage)
        {
            if (_ariHealth != null)
            {
                _ariHealth.TakeDamage(damage);
            }
            TriggerRedFlash();
        }

        private void TriggerRedFlash()
        {
            _redFlashTimer = 0.38f;
        }

        private void EnsureStyles()
        {
            if (_modeBadgeStyle == null)
            {
                _modeBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                };

                _subBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.85f, 0.95f, 1.0f) }
                };

                _warnStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(1.0f, 0.3f, 0.3f) }
                };
            }
        }

        private void OnGUI()
        {
            // Red damage flash
            if (_redFlashTimer > 0f)
            {
                float a = Mathf.Clamp01(_redFlashTimer / 0.38f) * 0.42f;
                Color prevCol = GUI.color;
                GUI.color = new Color(0.9f, 0.1f, 0.1f, a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevCol;
            }

            if (!canSwitchMode) return;

            EnsureStyles();

            // Mode Indicator Badge (Top Right)
            float w = 270f;
            float h = 54f;
            float x = Screen.width - w - 24f;
            float y = 56f;

            bool isPuzzle = currentMode == GameMode.Puzzle;
            Color bgColor = isPuzzle ? new Color(0.02f, 0.12f, 0.22f, 0.88f) : new Color(0.18f, 0.08f, 0.02f, 0.88f);
            Color borderColor = isPuzzle ? new Color(0.25f, 0.85f, 1.0f, 0.95f) : new Color(1.0f, 0.65f, 0.15f, 0.95f);

            // Draw glass card
            GUI.color = borderColor;
            GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture);
            GUI.color = bgColor;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string title = isPuzzle ? "★ PUZZLE MODE ACTIVE ★" : "⚔ COMBAT MODE ACTIVE ⚔";
            string hint = isPuzzle ? "Press [TAB] for Combat" : "Press [TAB] for Puzzle";

            GUI.Label(new Rect(x, y + 6f, w, 22f), title, _modeBadgeStyle);
            GUI.Label(new Rect(x, y + 26f, w, 20f), hint, _subBadgeStyle);

            // Enemy proximity warning in puzzle mode
            if (isPuzzle && _isEnemyNearWarning)
            {
                float warnW = 340f;
                float warnH = 34f;
                float warnX = (Screen.width - warnW) * 0.5f;
                float warnY = 60f;

                GUI.color = new Color(0.3f, 0.02f, 0.02f, 0.9f);
                GUI.DrawTexture(new Rect(warnX, warnY, warnW, warnH), Texture2D.whiteTexture);
                GUI.color = Color.white;

                GUI.Label(new Rect(warnX, warnY, warnW, warnH), "⚠️ DUSHMAN PAAS HAIN! ([TAB] to Fight)", _warnStyle);
            }
        }
    }
}
