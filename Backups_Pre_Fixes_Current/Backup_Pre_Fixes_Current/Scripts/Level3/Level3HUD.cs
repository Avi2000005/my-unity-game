using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.Level3
{
    /// <summary>
    /// Level3HUD - User Interface for Level 3 (The Forgotten Archives).
    /// </summary>
    [AddComponentMenu("Echoes/Level 3/Level 3 HUD")]
    public class Level3HUD : MonoBehaviour
    {
        public static Level3HUD Instance { get; private set; }

        private Texture2D _whiteTex;
        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;
        private GUIStyle _btnStyle;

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
            }
        }

        private void EnsureStyles()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 28,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.35f, 0.95f, 1.0f) }
                };

                _subStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.9f, 0.95f, 1.0f) }
                };

                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Top Header Banner
            float topW = 560f;
            float topH = 34f;
            float tx = (Screen.width - topW) * 0.5f;
            DrawGlass(new Rect(tx, 14f, topW, topH), new Color(0.04f, 0.08f, 0.14f, 0.85f), new Color(0.3f, 0.75f, 1.0f, 0.8f));
            GUI.Label(new Rect(tx, 14f, topW, topH), "CHAPTER 3: THE FORGOTTEN ARCHIVES [DEMO PREVIEW]", _subStyle);

            // Welcome Card
            float cardW = 680f;
            float cardH = 220f;
            float cx = (Screen.width - cardW) * 0.5f;
            float cy = Screen.height - 250f;

            DrawGlass(new Rect(cx, cy, cardW, cardH), new Color(0.03f, 0.07f, 0.12f, 0.88f), new Color(0.3f, 0.85f, 1.0f, 0.9f));

            GUI.Label(new Rect(cx, cy + 18f, cardW, 40f), "★ WELCOME TO LEVEL 3 ★", _titleStyle);
            GUI.Label(new Rect(cx, cy + 62f, cardW, 26f), "Ari and Mono have entered the sacred mountain pass beyond the Forest of Whispers!", _subStyle);
            GUI.Label(new Rect(cx, cy + 90f, cardW, 24f), "All pigments from Level 1 and 2 are in your palette. Chapter 3 content is expanding!", _subStyle);

            // Navigation Buttons
            if (GUI.Button(new Rect(cx + 60f, cy + 140f, 240f, 44f), "↺ RETURN TO LEVEL 2", _btnStyle))
            {
                SceneManager.LoadScene("Level2");
            }

            if (GUI.Button(new Rect(cx + 380f, cy + 140f, 240f, 44f), "⌂ LEVEL 1 / MAIN MENU", _btnStyle))
            {
                SceneManager.LoadScene("SampleScene");
            }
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
