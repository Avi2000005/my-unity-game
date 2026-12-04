using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Terminal Interactable")]
    public class TerminalInteractable : MonoBehaviour
    {
        public static TerminalInteractable Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private float interactDistance = 3.2f;
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 2.2f, 0f);

        [Header("References")]
        [SerializeField] private BubbleShooterController bubbleShooter;
        [SerializeField] private ModeSwitcher modeSwitcher;
        [SerializeField] private Level3WaveSpawner waveSpawner;
        [SerializeField] private Transform terminalMarker;

        public bool IsActivated { get; private set; }
        public bool IsAriInRange { get; private set; }
        public Transform Marker => terminalMarker != null ? terminalMarker : transform;

        private Transform _ariTransform;
        private GUIStyle _promptStyle;
        private GUIStyle _subStyle;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari") ?? GameObject.FindWithTag("Player");
            if (ari != null) _ariTransform = ari.transform;

            if (bubbleShooter == null) bubbleShooter = FindAnyObjectByType<BubbleShooterController>();
            if (modeSwitcher == null) modeSwitcher = FindAnyObjectByType<ModeSwitcher>();
            if (waveSpawner == null) waveSpawner = FindAnyObjectByType<Level3WaveSpawner>();
        }

        private void Update()
        {
            if (_ariTransform == null)
            {
                GameObject ari = GameObject.Find("Ari") ?? GameObject.FindWithTag("Player");
                if (ari != null) _ariTransform = ari.transform;
                return;
            }

            float dist = Vector3.Distance(transform.position, _ariTransform.position);
            IsAriInRange = dist <= interactDistance;

            if (IsAriInRange)
            {
                bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
                try { if (!ePressed && Input.GetKeyDown(KeyCode.E)) ePressed = true; } catch { }

                if (ePressed)
                {
                    if (!IsActivated)
                    {
                        ActivateTerminal();
                    }
                    else if (modeSwitcher != null)
                    {
                        modeSwitcher.SetMode(ModeSwitcher.GameMode.Puzzle);
                    }
                }
            }
        }

        public void ActivateTerminal()
        {
            if (IsActivated) return;
            IsActivated = true;

            Debug.Log("[Echoes] Level 3 Terminal Activated! Starting Bubble Puzzle & Waves...");

            Echoes.Painterly.Level2.DialogueUIL2.ShowDialogueDirect("Mono", "The terminal is active! Clear the bubbles to restore the ocean, but watch your back for enemy crawlers!");

            // Initialize Bubble Puzzle
            if (bubbleShooter != null)
            {
                bubbleShooter.InitializeGame();
            }

            // Start Enemy Wave Spawner
            if (waveSpawner != null)
            {
                waveSpawner.StartSpawning();
            }

            // Activate Mode Switcher and set initial mode to Puzzle
            if (modeSwitcher != null)
            {
                modeSwitcher.EnableModeSwitching(true);
                modeSwitcher.SetMode(ModeSwitcher.GameMode.Puzzle);
            }
        }

        private void EnsureStyles()
        {
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.35f, 0.95f, 1.0f) }
                };

                _subStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                };
            }
        }

        private void OnGUI()
        {
            bool isPuzzle = modeSwitcher != null && modeSwitcher.IsPuzzleMode;
            if (!IsAriInRange || isPuzzle || Camera.main == null) return;

            EnsureStyles();

            Vector3 worldPos = transform.position + promptOffset;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0f)
            {
                float w = 280f;
                float h = 64f;
                float x = screenPos.x - w * 0.5f;
                float y = Screen.height - screenPos.y - h * 0.5f;

                GUI.color = new Color(0.04f, 0.08f, 0.16f, 0.88f);
                GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;

                string mainText = !IsActivated ? "[E] ACTIVATE TERMINAL" : "[E] PLAY BUBBLE SHOOTER";
                string subText = !IsActivated ? "Press E to Boot Minigame" : "Press E or TAB to Play";

                GUI.Label(new Rect(x, y + 6f, w, 28f), mainText, _promptStyle);
                GUI.Label(new Rect(x, y + 32f, w, 24f), subText, _subStyle);
            }
        }
    }
}
