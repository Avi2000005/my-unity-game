using System.Collections;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Living Painting")]
    public class LivingPainting : MonoBehaviour
    {
        [Header("Layer References")]
        [SerializeField] private Renderer backgroundLayer;
        [SerializeField] private Renderer gardenerLayer;
        [SerializeField] private Renderer fireflyLayer;
        [SerializeField] private ParticleSystem fireflyParticles;

        [Header("Configuration")]
        [SerializeField] private Level2Config config;

        public static LivingPainting Instance { get; private set; }
        public bool IsColorRestored { get; private set; }
        public bool IsAlive { get; private set; }
        public float Saturation { get; private set; } = 0f;

        private Material _bgMat;
        private Material _gardenerMat;
        private Material _fireflyMat;

        private Vector3 _gardenerInitialPos;
        private Vector3 _gardenerInitialScale;
        private Transform _cameraTransform;

        public static event System.Action OnPaintingFullyRestored;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;

            InitializeLayers();
            SetSaturation(0f);
        }

        private void Start()
        {
            if (Camera.main != null) _cameraTransform = Camera.main.transform;
            if (gardenerLayer != null)
            {
                _gardenerInitialPos = gardenerLayer.transform.localPosition;
                _gardenerInitialScale = gardenerLayer.transform.localScale;
            }
        }

        private void InitializeLayers()
        {
            Shader s = Shader.Find("Painterly/DesaturateUnlit") ?? Shader.Find("Sprites/Default");

            if (backgroundLayer != null)
            {
                _bgMat = new Material(backgroundLayer.material.shader != null ? backgroundLayer.material.shader : s);
                _bgMat.CopyPropertiesFromMaterial(backgroundLayer.material);
                backgroundLayer.material = _bgMat;
            }

            if (gardenerLayer != null)
            {
                _gardenerMat = new Material(gardenerLayer.material.shader != null ? gardenerLayer.material.shader : s);
                _gardenerMat.CopyPropertiesFromMaterial(gardenerLayer.material);
                gardenerLayer.material = _gardenerMat;
            }

            if (fireflyLayer != null)
            {
                _fireflyMat = new Material(fireflyLayer.material.shader != null ? fireflyLayer.material.shader : s);
                _fireflyMat.CopyPropertiesFromMaterial(fireflyLayer.material);
                fireflyLayer.material = _fireflyMat;
            }
        }

        public void SetSaturation(float val)
        {
            Saturation = Mathf.Clamp01(val);
            if (_bgMat != null && _bgMat.HasProperty("_Saturation")) _bgMat.SetFloat("_Saturation", Saturation);
            if (_gardenerMat != null && _gardenerMat.HasProperty("_Saturation")) _gardenerMat.SetFloat("_Saturation", Saturation);
            if (_fireflyMat != null && _fireflyMat.HasProperty("_Saturation")) _fireflyMat.SetFloat("_Saturation", Saturation);
        }

        public void RevealColorAndComeAlive()
        {
            StartCoroutine(ColorRestorationSequence());
        }

        private IEnumerator ColorRestorationSequence()
        {
            float duration = config.desaturationTransitionSeconds;
            float elapsed = 0f;

            // Spawn magic painting particles
            BrushStrokeFx.Spawn(transform.position, Vector3.up, 2.5f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                SetSaturation(elapsed / duration);
                yield return null;
            }

            SetSaturation(1f);
            IsColorRestored = true;
            IsAlive = true;

            if (fireflyParticles != null)
            {
                fireflyParticles.Play();
            }

            OnPaintingFullyRestored?.Invoke();
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Subtle painterly breathing bob and watering can sway
            float t = Time.time;
            float breathe = Mathf.Sin(t * (2f * Mathf.PI / config.gardenerBreatheCycle));

            if (gardenerLayer != null)
            {
                // Breathing scale & position
                float scaleMod = 1f + breathe * config.gardenerBreatheScale;
                gardenerLayer.transform.localScale = new Vector3(_gardenerInitialScale.x * scaleMod, _gardenerInitialScale.y * scaleMod, _gardenerInitialScale.z);
                gardenerLayer.transform.localPosition = _gardenerInitialPos + new Vector3(0f, breathe * 0.04f, 0f);

                // Subtle sway angle
                float sway = Mathf.Sin(t * config.leavesSwaySpeed) * config.canSwayAngle;
                gardenerLayer.transform.localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            // Firefly drift and opacity pulse
            if (fireflyLayer != null && _fireflyMat != null)
            {
                float pulse = 0.7f + Mathf.Sin(t * 3.5f) * 0.3f;
                Color col = _fireflyMat.color;
                col.a = pulse;
                _fireflyMat.color = col;

                float drift = Mathf.Sin(t * config.fireflyDriftSpeed) * 0.05f;
                fireflyLayer.transform.localPosition = new Vector3(drift, Mathf.Cos(t * 0.8f) * 0.04f, fireflyLayer.transform.localPosition.z);
            }

            // Parallax shift based on camera relative position
            if (_cameraTransform != null && backgroundLayer != null)
            {
                Vector3 toCam = transform.position - _cameraTransform.position;
                float parallaxX = Mathf.Clamp(toCam.x * config.parallaxFactor * 0.05f, -0.1f, 0.1f);
                backgroundLayer.transform.localPosition = new Vector3(parallaxX, 0f, backgroundLayer.transform.localPosition.z);
            }
        }
    }
}
