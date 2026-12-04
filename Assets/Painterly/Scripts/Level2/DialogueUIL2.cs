using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Dialogue UI L2")]
    public class DialogueUIL2 : MonoBehaviour
    {
        private static DialogueUIL2 _instance;
        public static DialogueUIL2 Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<DialogueUIL2>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("DialogueUIL2");
                        _instance = go.AddComponent<DialogueUIL2>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public struct DialogueLine
        {
            public string Speaker;
            public string Message;
            public Texture2D Portrait;

            public DialogueLine(string speaker, string message, Texture2D portrait = null)
            {
                Speaker = speaker;
                Message = message;
                Portrait = portrait;
            }
        }

        public bool IsDialogueActive { get; private set; }
        public static bool DialogueActive => Instance != null && Instance.IsDialogueActive;

        private readonly Queue<DialogueLine> _lineQueue = new Queue<DialogueLine>();
        private DialogueLine _currentLine;
        private string _displayedText = "";
        private float _typewriterTimer;
        private int _charIndex;
        private Action _onSequenceComplete;

        private Texture2D _gardenerPortrait;
        private Texture2D _monoPortrait;
        private Texture2D _boxTex;
        private GUIStyle _speakerStyle;
        private GUIStyle _msgStyle;
        private GUIStyle _promptStyle;
        private int _lastScreenHeight = -1;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            LoadPortraits();
        }

        private void LoadPortraits()
        {
            // Load Old Gardener portrait from copied assets
            _gardenerPortrait = Resources.Load<Texture2D>("Painting/FramePortrait");
            if (_gardenerPortrait == null)
            {
                // Fallback attempt from AssetDatabase or custom path
                byte[] bytes;
                string p = System.IO.Path.Combine(Application.dataPath, "Art/Level2/Painting/FramePortrait.png");
                if (System.IO.File.Exists(p))
                {
                    bytes = System.IO.File.ReadAllBytes(p);
                    _gardenerPortrait = new Texture2D(2, 2);
                    _gardenerPortrait.LoadImage(bytes);
                }
            }
        }

        public static void ShowDialogueDirect(string speaker, string message)
        {
            if (Instance == null) return;
            Instance.StartSingleDialogue(speaker, message);
        }

        public static void ShowDialogueSequence(DialogueLine[] lines, Action onComplete = null)
        {
            if (Instance == null) return;
            Instance.StartSequence(lines, onComplete);
        }

        public void ShowSequence(DialogueLine[] lines, Action onComplete = null)
        {
            StartSequence(lines, onComplete);
        }

        private void StartSingleDialogue(string speaker, string message)
        {
            Texture2D portrait = speaker.ToLowerInvariant().Contains("gardener") ? _gardenerPortrait : _monoPortrait;
            StartSequence(new DialogueLine[] { new DialogueLine(speaker, message, portrait) }, null);
        }

        private void StartSequence(DialogueLine[] lines, Action onComplete)
        {
            _lineQueue.Clear();
            _onSequenceComplete = onComplete;

            foreach (var l in lines)
            {
                var line = l;
                if (line.Portrait == null && line.Speaker.ToLowerInvariant().Contains("gardener"))
                {
                    line.Portrait = _gardenerPortrait;
                }
                _lineQueue.Enqueue(line);
            }

            IsDialogueActive = true;
            AdvanceLine();
        }

        private float _charInterval = 0.025f;

        private void AdvanceLine()
        {
            if (_lineQueue.Count > 0)
            {
                _currentLine = _lineQueue.Dequeue();
                _displayedText = "";
                _charIndex = 0;
                _typewriterTimer = 0f;

                // Play voiceover & sync typewriter text reveal speed with audio duration
                AudioClip clip = VoiceoverManager.Instance.PlayVoiceForLine(_currentLine.Speaker, _currentLine.Message);
                _charInterval = VoiceoverManager.CalculateCharSpeed(clip, _currentLine.Message, 0.025f);
            }
            else
            {
                VoiceoverManager.Instance.StopVoice();
                CloseDialogue();
            }
        }

        public void EndDialogue()
        {
            CloseDialogue();
        }

        private void CloseDialogue()
        {
            VoiceoverManager.Instance.StopVoice();
            IsDialogueActive = false;
            _onSequenceComplete?.Invoke();
            _onSequenceComplete = null;
        }

        private void Update()
        {
            if (!IsDialogueActive) return;

            if (Level2HUD.Instance != null && Level2HUD.Instance.IsDefeat)
            {
                CloseDialogue();
                return;
            }

            // Typewriter effect dynamically matching the voiceover duration
            string msg = _currentLine.Message ?? "";
            if (_charIndex < msg.Length)
            {
                _typewriterTimer += Time.unscaledDeltaTime;
                if (_typewriterTimer >= _charInterval)
                {
                    _typewriterTimer = 0f;
                    _charIndex++;
                    _displayedText = msg.Substring(0, _charIndex);
                }
            }

            // Advance on E, Space, Enter, or Click
            bool advance = false;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) advance = true;
            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (gp != null && gp.buttonSouth.wasPressedThisFrame) advance = true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) advance = true;

            if (advance)
            {
                if (_charIndex < msg.Length)
                {
                    // Instant finish text
                    _charIndex = _currentLine.Message.Length;
                    _displayedText = _currentLine.Message;
                }
                else
                {
                    AdvanceLine();
                }
            }
        }

        private void EnsureStyles()
        {
            if (_boxTex == null)
            {
                _boxTex = new Texture2D(1, 1);
                _boxTex.SetPixel(0, 0, Color.white);
                _boxTex.Apply();
            }

            if (_speakerStyle == null || _lastScreenHeight != Screen.height)
            {
                _lastScreenHeight = Screen.height;
                float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.4f);

                _speakerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(20f * scale),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _speakerStyle.normal.textColor = new Color(0.35f, 0.85f, 1f);

                _msgStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(16f * scale),
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true
                };
                _msgStyle.normal.textColor = Color.white;

                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(13f * scale),
                    fontStyle = FontStyle.Italic,
                    alignment = TextAnchor.MiddleRight
                };
                _promptStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f, 0.8f);
            }
        }

        private void OnGUI()
        {
            if (!IsDialogueActive) return;
            if (Level2HUD.Instance != null && Level2HUD.Instance.IsDefeat) return;

            EnsureStyles();

            float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.4f);
            float boxW = Mathf.Min(Screen.width * 0.78f, 850f * scale);
            float boxH = 160f * scale;
            float boxX = (Screen.width - boxW) * 0.5f;
            float boxY = Screen.height - boxH - 45f * scale;

            Rect boxRect = new Rect(boxX, boxY, boxW, boxH);

            // Dark glass container
            Color prev = GUI.color;
            GUI.color = new Color(0.05f, 0.07f, 0.12f, 0.94f);
            GUI.DrawTexture(boxRect, _boxTex);

            // Glowing border
            GUI.color = new Color(0.25f, 0.65f, 1f, 0.75f);
            GUI.DrawTexture(new Rect(boxRect.x, boxRect.y, boxRect.width, 2f), _boxTex);
            GUI.DrawTexture(new Rect(boxRect.x, boxRect.y + boxRect.height - 2f, boxRect.width, 2f), _boxTex);
            GUI.color = prev;

            // Optional Portrait Thumbnail on left
            float portraitSize = boxH - 24f * scale;
            float textOffset = 24f * scale;

            if (_currentLine.Portrait != null)
            {
                Rect portraitRect = new Rect(boxX + 16f * scale, boxY + 12f * scale, portraitSize * 0.75f, portraitSize);
                GUI.DrawTexture(portraitRect, _currentLine.Portrait, ScaleMode.ScaleToFit);
                textOffset = portraitSize * 0.75f + 32f * scale;
            }

            // Speaker Name
            Rect speakerRect = new Rect(boxX + textOffset, boxY + 14f * scale, boxW - textOffset - 20f, 30f * scale);
            GUI.Label(speakerRect, _currentLine.Speaker, _speakerStyle);

            // Message text
            Rect msgRect = new Rect(boxX + textOffset, boxY + 46f * scale, boxW - textOffset - 24f, boxH - 75f * scale);
            GUI.Label(msgRect, _displayedText, _msgStyle);

            // Continue prompt
            Rect promptRect = new Rect(boxX + boxW - 220f * scale, boxY + boxH - 32f * scale, 200f * scale, 24f * scale);
            GUI.Label(promptRect, "Press [E] to continue", _promptStyle);
        }
    }
}
