using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// SmudgeBatAnimator - Procedural flight animation for the Smudge Bat.
    /// Drives banking rolls into turns, dynamic diving/climbing pitch angles,
    /// squashing/stretching body breathing in sync with flight, and updates
    /// URP shader properties (_FlapSpeed, _FlapIntensity, _DiveAmount, _HitFlash).
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Smudge Bat Animator")]
    public class SmudgeBatAnimator : MonoBehaviour
    {
        public enum AnimState
        {
            Fly,
            Screech,
            Dive,
            Climb,
            Flinch,
            Dead
        }

        [Header("State")]
        public AnimState State = AnimState.Fly;

        [Header("Animation Tuning")]
        [SerializeField] private float flapSpeed = 16f;
        [SerializeField] private float flapAngle = 35f;
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 8f;

        [Header("Rig Parts")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform wingLeft;
        [SerializeField] private Transform wingRight;

        private float _timeOffset;
        private float _flinchTimer;
        private float _hitFlashTimer;
        private float _deathTimer;
        private float _previousYaw;
        private float _currentBank;
        private float _currentPitch;
        private Vector3 _initialVisualScale = Vector3.one;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propBlock;

        private static readonly int FlapSpeedId = Shader.PropertyToID("_FlapSpeed");
        private static readonly int FlapIntensityId = Shader.PropertyToID("_FlapIntensity");
        private static readonly int FlapOffsetId = Shader.PropertyToID("_FlapOffset");
        private static readonly int DiveAmountId = Shader.PropertyToID("_DiveAmount");
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

        private void Awake()
        {
            _timeOffset = Random.Range(0f, 15f);
            _previousYaw = transform.eulerAngles.y;

            if (visualRoot == null)
            {
                Transform v = transform.Find("Visual");
                visualRoot = v != null ? v : transform;
            }

            if (visualRoot != null)
            {
                _initialVisualScale = visualRoot.localScale;
            }

            FindBonesOrParts();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _propBlock = new MaterialPropertyBlock();
        }

        private void FindBonesOrParts()
        {
            Transform[] all = GetComponentsInChildren<Transform>();
            foreach (var t in all)
            {
                string name = t.name.ToLowerInvariant();
                if (wingLeft == null && (name.Contains("wing_l") || name.Contains("wing.l") || name.Contains("leftwing")))
                {
                    wingLeft = t;
                }
                else if (wingRight == null && (name.Contains("wing_r") || name.Contains("wing.r") || name.Contains("rightwing")))
                {
                    wingRight = t;
                }
            }
        }

        public void PlayFlinch()
        {
            _flinchTimer = 0.25f;
            _hitFlashTimer = 0.25f;
            State = AnimState.Flinch;
        }

        public void PlayDeath()
        {
            State = AnimState.Dead;
            _deathTimer = 0f;
            UpdateShaderProperties(0f, 0f, 0f, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time + _timeOffset;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
            }

            if (State == AnimState.Dead)
            {
                UpdateDeathAnimation(dt);
                return;
            }

            if (_flinchTimer > 0f)
            {
                _flinchTimer -= dt;
                if (visualRoot != null)
                {
                    visualRoot.localRotation *= Quaternion.Euler(
                        Random.Range(-12f, 12f),
                        Random.Range(-12f, 12f),
                        Random.Range(-18f, 18f)
                    );
                }
                UpdateShaderProperties(flapSpeed * 0.5f, 0.2f, 0f, Mathf.Clamp01(_hitFlashTimer * 4f));
                if (_flinchTimer <= 0f) State = AnimState.Fly;
                return;
            }

            // Calculate turn banking angle (rolls smoothly into turns)
            float currentYaw = transform.eulerAngles.y;
            float deltaYaw = Mathf.DeltaAngle(_previousYaw, currentYaw);
            _previousYaw = currentYaw;

            float targetBank = Mathf.Clamp(-deltaYaw * 7f, -32f, 32f);
            _currentBank = Mathf.Lerp(_currentBank, targetBank, 8f * dt);

            switch (State)
            {
                case AnimState.Fly:
                    AnimateFly(t, 1.0f, dt);
                    break;
                case AnimState.Screech:
                    AnimateScreech(t, dt);
                    break;
                case AnimState.Dive:
                    AnimateDive(dt);
                    break;
                case AnimState.Climb:
                    AnimateClimb(t, dt);
                    break;
            }
        }

        private void AnimateFly(float t, float speedMul, float dt)
        {
            float speed = flapSpeed * speedMul;
            float flap = Mathf.Sin(t * speed);
            float bob = Mathf.Cos(t * bobSpeed * speedMul) * bobHeight;

            _currentPitch = Mathf.Lerp(_currentPitch, 0f, 6f * dt);

            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localPosition = new Vector3(0f, bob, 0f);
                visualRoot.localRotation = Quaternion.Euler(_currentPitch + bob * 12f, 0f, _currentBank + flap * 6f);

                // Procedural body flap breathing (scale pulsation)
                float scaleX = 1.0f + flap * 0.08f;
                float scaleY = 1.0f - flap * 0.06f;
                visualRoot.localScale = new Vector3(_initialVisualScale.x * scaleX, _initialVisualScale.y * scaleY, _initialVisualScale.z);
            }

            if (wingLeft != null && wingRight != null)
            {
                wingLeft.localRotation = Quaternion.Euler(0f, 0f, flap * flapAngle);
                wingRight.localRotation = Quaternion.Euler(0f, 0f, -flap * flapAngle);
            }

            UpdateShaderProperties(speed, 0.52f, 0f, Mathf.Clamp01(_hitFlashTimer * 4f));
        }

        private void AnimateScreech(float t, float dt)
        {
            // Rapid terrifying screech flutter with flared wings
            float shakeX = Random.Range(-4f, 4f);
            float shakeY = Random.Range(-4f, 4f);
            float shakeZ = Random.Range(-5f, 5f);

            _currentPitch = Mathf.Lerp(_currentPitch, -10f, 10f * dt);

            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localPosition = new Vector3(0f, 0f, 0f);
                visualRoot.localRotation = Quaternion.Euler(_currentPitch + shakeX, shakeY, shakeZ);
                // Wings spread wide
                visualRoot.localScale = new Vector3(_initialVisualScale.x * 1.15f, _initialVisualScale.y * 0.9f, _initialVisualScale.z);
            }

            if (wingLeft != null && wingRight != null)
            {
                wingLeft.localRotation = Quaternion.Euler(-20f, 0f, flapAngle * 1.3f);
                wingRight.localRotation = Quaternion.Euler(-20f, 0f, -flapAngle * 1.3f);
            }

            UpdateShaderProperties(38f, 0.40f, 0f, Mathf.Clamp01(_hitFlashTimer * 4f));
        }

        private void AnimateDive(float dt)
        {
            // Tucked wings and steep downward pitch
            _currentPitch = Mathf.Lerp(_currentPitch, 35f, 12f * dt);

            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentBank * 0.4f);
                // Aerodynamic bullet silhouette
                visualRoot.localScale = new Vector3(_initialVisualScale.x * 0.82f, _initialVisualScale.y * 0.85f, _initialVisualScale.z * 1.12f);
            }

            if (wingLeft != null && wingRight != null)
            {
                wingLeft.localRotation = Quaternion.Euler(35f, 0f, -18f);
                wingRight.localRotation = Quaternion.Euler(35f, 0f, 18f);
            }

            UpdateShaderProperties(6f, 0.08f, 1.0f, Mathf.Clamp01(_hitFlashTimer * 4f));
        }

        private void AnimateClimb(float t, float dt)
        {
            float speed = flapSpeed * 1.6f;
            float flap = Mathf.Sin(t * speed);

            // Nose up pitch during climb
            _currentPitch = Mathf.Lerp(_currentPitch, -28f, 8f * dt);

            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localPosition = new Vector3(0f, 0f, 0f);
                visualRoot.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentBank + flap * 8f);
                visualRoot.localScale = _initialVisualScale;
            }

            UpdateShaderProperties(speed, 0.58f, 0.2f, Mathf.Clamp01(_hitFlashTimer * 4f));
        }

        private void UpdateDeathAnimation(float dt)
        {
            _deathTimer += dt;
            transform.Rotate(160f * dt, 240f * dt, 80f * dt, Space.Self);
            transform.position += Vector3.down * (8f * dt);

            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localRotation *= Quaternion.Euler(90f * dt, 120f * dt, 45f * dt);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, Vector3.zero, 3f * dt);
            }

            UpdateShaderProperties(0f, 0f, 0f, 0f);
        }

        private void UpdateShaderProperties(float speed, float intensity, float diveAmount, float hitFlash)
        {
            if (_renderers == null || _propBlock == null) return;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].GetPropertyBlock(_propBlock);
                _propBlock.SetFloat(FlapSpeedId, speed);
                _propBlock.SetFloat(FlapIntensityId, intensity);
                _propBlock.SetFloat(FlapOffsetId, _timeOffset);
                _propBlock.SetFloat(DiveAmountId, diveAmount);
                _propBlock.SetFloat(HitFlashId, hitFlash);
                _renderers[i].SetPropertyBlock(_propBlock);
            }
        }
    }
}
