using System.Collections;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Echoes/Level 2/World Greyscale Effect")]
    public class WorldGreyscaleEffect : MonoBehaviour
    {
        public static WorldGreyscaleEffect Instance { get; private set; }

        [Range(0f, 1f)]
        public float saturation = 0f; // 0 = complete black and white / greyscale, 1 = full restored color

        [SerializeField] private Shader greyscaleShader;
        private Material _material;

        private void Awake()
        {
            Instance = this;
            if (greyscaleShader == null)
            {
                greyscaleShader = Shader.Find("Hidden/Echoes/WorldGreyscale");
            }
        }

        private void OnEnable()
        {
            MangoTreeRoots.OnWorldRestorationStarted += HandleWorldRestoration;
        }

        private void OnDisable()
        {
            MangoTreeRoots.OnWorldRestorationStarted -= HandleWorldRestoration;
            if (_material != null)
            {
                DestroyImmediate(_material);
            }
        }

        private void HandleWorldRestoration()
        {
            StartCoroutine(RestoreColorRoutine());
        }

        private IEnumerator RestoreColorRoutine()
        {
            float duration = 6.0f;
            if (Level2Config.Instance != null)
            {
                duration = Level2Config.Instance.worldRestoreDuration;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                saturation = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            saturation = 1f;
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (saturation >= 0.999f && Application.isPlaying)
            {
                Graphics.Blit(src, dest);
                return;
            }

            if (_material == null)
            {
                if (greyscaleShader == null)
                {
                    greyscaleShader = Shader.Find("Hidden/Echoes/WorldGreyscale");
                }
                if (greyscaleShader != null)
                {
                    _material = new Material(greyscaleShader);
                }
            }

            if (_material != null)
            {
                _material.SetFloat("_Saturation", saturation);
                Graphics.Blit(src, dest, _material);
            }
            else
            {
                Graphics.Blit(src, dest);
            }
        }
    }
}
