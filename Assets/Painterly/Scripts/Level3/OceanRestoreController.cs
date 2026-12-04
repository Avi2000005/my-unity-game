using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Ocean Restore Controller")]
    public class OceanRestoreController : MonoBehaviour
    {
        public static OceanRestoreController Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private Level3Config config;

        [Header("Water Material & Lighting")]
        [SerializeField] private Material oceanWaterMaterial;
        [SerializeField] private ParticleSystem coastalSparkles;

        private BubbleShooterController _bubbleShooter;
        private Level3WaveSpawner _waveSpawner;
        private bool _isRestored;
        private float _restoreProgress;
        private bool _showLevelComplete;

        private GUIStyle _winTitleStyle;
        private GUIStyle _winSubStyle;
        private GUIStyle _btnStyle;

        public Level3Config Config => config != null ? config : Level3Config.Instance;
        public bool IsRestored => _isRestored;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level3Config.Instance;
            FindWaterMaterial();
        }

        private void Start()
        {
            _bubbleShooter = FindAnyObjectByType<BubbleShooterController>();
            _waveSpawner = FindAnyObjectByType<Level3WaveSpawner>();

            if (_bubbleShooter != null)
            {
                _bubbleShooter.OnPuzzleCleared += HandlePuzzleCleared;
            }

            // Ocean strictly starts as gray / desaturated; color will restore ONLY after level completion
            _isRestored = false;
            PlayerPrefs.DeleteKey("Level3Restored");
            ApplyOceanColors(0f);
        }

        private readonly System.Collections.Generic.List<Material> _environmentMaterials = new System.Collections.Generic.List<Material>();
        private readonly System.Collections.Generic.List<Renderer> _environmentRenderers = new System.Collections.Generic.List<Renderer>();
        private MaterialPropertyBlock _propBlock;

        private void FindWaterMaterial()
        {
            if (oceanWaterMaterial == null)
            {
                var waterPlane = GameObject.Find("Ocean_Water_Plane");
                if (waterPlane != null)
                {
                    var rend = waterPlane.GetComponent<MeshRenderer>();
                    if (rend != null) oceanWaterMaterial = rend.sharedMaterial;
                }

                if (oceanWaterMaterial == null)
                {
                    oceanWaterMaterial = Resources.Load<Material>("Art/Level3/Materials/M_StylizedOceanWater");
                }
            }

            // Cache all environment materials and renderers (submarine, ship, corals, rocks, sand)
            _environmentMaterials.Clear();
            _environmentRenderers.Clear();
            _propBlock = new MaterialPropertyBlock();

            var allRenderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (var r in allRenderers)
            {
                if (r == null || r.CompareTag("Player") || r.GetComponentInParent<AriMover>() != null) continue;
                _environmentRenderers.Add(r);

                foreach (var mat in r.sharedMaterials)
                {
                    if (mat != null && mat.HasProperty("_ColorRestore") && !_environmentMaterials.Contains(mat))
                    {
                        _environmentMaterials.Add(mat);
                    }
                }
            }
        }

        public void HandlePuzzleCleared()
        {
            if (_isRestored) return;
            _isRestored = true;

            Debug.Log("[Echoes] Puzzle Cleared! Initiating Ocean Restoration Sequence...");

            // 1. Dissolve all active enemies
            if (_waveSpawner != null)
            {
                _waveSpawner.DissolveAllEnemies();
            }

            // 2. Play particle sparkles
            if (coastalSparkles != null)
            {
                coastalSparkles.Play();
            }

            // 3. Start 8-second smooth restoration lerp
            StartCoroutine(OceanRestoreRoutine());
        }

        private IEnumerator OceanRestoreRoutine()
        {
            float duration = Config.restoreDuration;
            float elapsed = 0f;

            // Speak Mono's celebratory line after ocean begins restoring
            StartCoroutine(MonoDialogueDelayRoutine(0.8f));

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _restoreProgress = Mathf.Clamp01(elapsed / duration);
                ApplyOceanColors(_restoreProgress);
                yield return null;
            }

            _restoreProgress = 1f;
            ApplyOceanColors(1f);

            // Persist restore state
            PlayerPrefs.SetInt("Level3Restored", 1);
            PlayerPrefs.Save();

            yield return new WaitForSeconds(3.5f);
            _showLevelComplete = true;
        }

        private IEnumerator MonoDialogueDelayRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            DialogueUIL2.ShowDialogueDirect("Mono", Config.monoOceanRestored);
        }

        private void ApplyOceanColors(float t)
        {
            if (oceanWaterMaterial != null)
            {
                Color shallow = Color.Lerp(Config.waterDesaturatedShallow, Config.waterRestoredShallow, t);
                Color deep = Color.Lerp(Config.waterDesaturatedDeep, Config.waterRestoredDeep, t);
                Color foam = Color.Lerp(new Color(0.58f, 0.60f, 0.62f, 0.70f), new Color(0.96f, 0.99f, 1.0f, 0.95f), t);

                if (oceanWaterMaterial.HasProperty("_ShallowColor"))
                {
                    oceanWaterMaterial.SetColor("_ShallowColor", shallow);
                }
                if (oceanWaterMaterial.HasProperty("_DeepColor"))
                {
                    oceanWaterMaterial.SetColor("_DeepColor", deep);
                }
                if (oceanWaterMaterial.HasProperty("_FoamColor"))
                {
                    oceanWaterMaterial.SetColor("_FoamColor", foam);
                }
            }

            // Drive _ColorRestore on all environment objects (submarine, corals, ship, rocks, sand)
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            foreach (var rend in _environmentRenderers)
            {
                if (rend != null)
                {
                    rend.GetPropertyBlock(_propBlock);
                    _propBlock.SetFloat("_ColorRestore", t);
                    rend.SetPropertyBlock(_propBlock);
                }
            }

            foreach (var mat in _environmentMaterials)
            {
                if (mat != null) mat.SetFloat("_ColorRestore", t);
            }
            Shader.SetGlobalFloat("_ColorRestore", t);

            // Camera sky / clear background: overcast grey when unrestored, brilliant tropical blue when restored
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Color greySky = new Color(0.42f, 0.44f, 0.46f, 1.0f);
                Color azureSky = new Color(0.18f, 0.52f, 0.72f, 1.0f);
                mainCam.backgroundColor = Color.Lerp(greySky, azureSky, t);
            }

            // Fog color: misty grey when unrestored, glowing cyan when restored
            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.Lerp(Config.fogDesaturatedColor, Config.fogRestoredColor, t);

            // Ambient lighting
            RenderSettings.ambientSkyColor = Color.Lerp(Config.ambientDesaturatedSky, Config.ambientRestoredSky, t);
        }

        private void EnsureStyles()
        {
            if (_winTitleStyle == null)
            {
                _winTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    normal = { textColor = new Color(0.25f, 0.90f, 1.0f) }
                };

                _winSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.92f, 0.96f, 1.0f) }
                };

                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
            }
        }

        private void OnGUI()
        {
            if (!_showLevelComplete) return;

            EnsureStyles();

            // Glass Modal Box
            float w = 720f;
            float h = 300f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.color = new Color(0.25f, 0.90f, 1.0f, 0.95f);
            GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture);
            GUI.color = new Color(0.02f, 0.08f, 0.16f, 0.95f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 10f, y + 25f, w - 20f, 32f), "★ LEVEL 3 COMPLETE: OCEAN RESTORED ★", _winTitleStyle);
            GUI.Label(new Rect(x + 20f, y + 74f, w - 40f, 26f), "The ruined terminal has been unlocked and the ancient sea revitalized!", _winSubStyle);
            GUI.Label(new Rect(x + 20f, y + 104f, w - 40f, 26f), "Vibrant azure waters now wash over the shores of the Archipelago.", _winSubStyle);

            float btnW = 180f;
            float btnH = 44f;
            float btnY = y + 230f;

            if (GUI.Button(new Rect(x + 50f, btnY, btnW, btnH), "PLAY AGAIN", _btnStyle))
            {
                PlayerPrefs.DeleteKey("Level3Restored");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }

            if (GUI.Button(new Rect(x + 250f, btnY, btnW, btnH), "MAIN MENU", _btnStyle))
            {
                SceneManager.LoadScene("MainMenu");
            }

            if (GUI.Button(new Rect(x + 450f, btnY, btnW, btnH), "CLOSE UI", _btnStyle))
            {
                _showLevelComplete = false;
            }
        }
    }
}
