using System.Collections;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Mango Tree Roots")]
    public class MangoTreeRoots : MonoBehaviour
    {
        [SerializeField] private Transform rootSocket;
        [SerializeField] private float interactDistance = 3.5f;
        [SerializeField] private Level2Config config;

        public static MangoTreeRoots Instance { get; private set; }
        public bool IsRootSocketUsable { get; set; }
        public bool IsFragmentFixed { get; private set; }
        public bool IsRestored { get; private set; }

        public static event System.Action OnWorldRestorationStarted;
        public static event System.Action OnLevel2Completed;

        public static void TriggerLevel2Completed()
        {
            OnLevel2Completed?.Invoke();
        }

        private Transform _player;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;
        }

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null) _player = ari.transform;
        }

        public void UnlockRootSocket()
        {
            IsRootSocketUsable = true;
            BrushStrokeFx.Spawn(rootSocket != null ? rootSocket.position : transform.position, Vector3.up, 2.0f);
        }

        private void Update()
        {
            if (IsFragmentFixed || !IsRootSocketUsable) return;

            if (_player != null && Vector3.Distance(transform.position, _player.position) <= interactDistance)
            {
                bool pressed = false;
                if (UnityEngine.InputSystem.Keyboard.current != null && (UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame))
                {
                    pressed = true;
                }
                if (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    pressed = true;
                }

                if (pressed)
                {
                    FixLastFragment();
                }
            }
        }

        public void FixLastFragment()
        {
            if (IsFragmentFixed || !IsRootSocketUsable) return;
            IsFragmentFixed = true;

            BrushStrokeFx.Spawn(rootSocket != null ? rootSocket.position : transform.position, Vector3.up, 3.5f);
            StartCoroutine(RestoreWorldSequence());
        }

        private IEnumerator RestoreWorldSequence()
        {
            OnWorldRestorationStarted?.Invoke();

            float duration = config != null ? config.worldRestoreDuration : 6.0f;
            float elapsed = 0f;

            Color initColor = RenderSettings.fogColor;
            Color targetColor = new Color(0.25f, 0.55f, 0.35f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                RenderSettings.fogColor = Color.Lerp(initColor, targetColor, t);
                if (config != null)
                {
                    RenderSettings.ambientLight = Color.Lerp(config.frozenWorldColor, config.restoredWorldColor, t);
                }

                yield return null;
            }

            IsRestored = true;

            ParticleSystem[] particles = Object.FindObjectsByType<ParticleSystem>();
            foreach (var p in particles)
            {
                if (p.gameObject.name.ToLowerInvariant().Contains("snow"))
                {
                    p.Stop();
                }
            }

            DialogueUIL2.ShowDialogueSequence(new DialogueUIL2.DialogueLine[]
            {
                new DialogueUIL2.DialogueLine("The Old Gardener", "Here is the Green Fragment. Remember, the more area the Color Thief keeps colorless, the stronger he becomes."),
                new DialogueUIL2.DialogueLine("Mono", "The Green Color is unlocked! We have restored the forest's vibrant green pigment. The next color is hidden in the water.")
            }, onComplete: () =>
            {
                PlayerPrefs.SetInt("GreenUnlocked", 1);
                PlayerPrefs.SetInt("Level2Completed", 1);
                PlayerPrefs.SetInt("HighestUnlockedLevel", 3);
                PlayerPrefs.Save();

                TriggerLevel2Completed();
            });
        }
    }
}
