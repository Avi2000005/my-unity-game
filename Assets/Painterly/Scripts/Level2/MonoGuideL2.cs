using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Mono Guide L2")]
    public class MonoGuideL2 : MonoBehaviour
    {
        [Header("Ground Following")]
        [SerializeField] private float walkSpeed = 2.8f;
        [SerializeField] private float runSpeed = 6.5f;
        [SerializeField] private float sprintCatchupSpeed = 11.0f;
        [SerializeField] private float stopDistance = 0.5f;
        [SerializeField] private float sideOffset = 1.4f;
        [SerializeField] private float forwardOffset = 0.4f;
        [SerializeField] private float idleHintDelay = 5.0f;
        [SerializeField] private float footOffset = 0.28f;
        [SerializeField] private LayerMask groundMask = ~0;

        private Transform _player;
        private Animator _animator;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int TalkId = Animator.StringToHash("Talk");

        private float _playerIdleTimer;
        private Vector3 _lastPlayerPos;
        private bool _isHinting;
        private float _hintTimer;

        private void Start()
        {
            FindPlayer();

            _animator = GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _animator.applyRootMotion = false;
            }

            // Level 1 proportion: Mono reaches Ari's chest (~1.2m tall)
            transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);

            // Immediately snap beside Ari on start
            if (_player != null)
            {
                WarpBesidePlayer();
            }
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null)
                {
                    _player = ari.transform;
                    _lastPlayerPos = _player.position;
                }
            }
        }

        public void WarpBesidePlayer()
        {
            if (_player == null) return;
            Vector3 target = _player.position + (_player.right * sideOffset) + (_player.forward * forwardOffset);
            target.y = GetGroundY(target);
            transform.position = target;
            transform.rotation = Quaternion.LookRotation(_player.forward);
        }

        private void Update()
        {
            if (_player == null)
            {
                FindPlayer();
                if (_player == null) return;
            }

            // Check player idle for automatic companion hint
            if (Vector3.Distance(_player.position, _lastPlayerPos) < 0.15f)
            {
                _playerIdleTimer += Time.deltaTime;
                if (_playerIdleTimer >= idleHintDelay && !_isHinting)
                {
                    TriggerHint();
                }
            }
            else
            {
                _playerIdleTimer = 0f;
                _lastPlayerPos = _player.position;
            }

            // Keyboard Hint trigger [H]
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            {
                TriggerHint();
            }

            if (_isHinting)
            {
                _hintTimer -= Time.deltaTime;
                if (_hintTimer <= 0f) _isHinting = false;
            }

            MoveOnGround();
        }

        private void MoveOnGround()
        {
            Vector3 desiredTarget;

            if (_isHinting && ObjectiveManager.Instance != null)
            {
                Vector3 toObj = (ObjectiveManager.Instance.CurrentTargetPosition - _player.position);
                toObj.y = 0f;
                if (toObj.sqrMagnitude > 0.01f) toObj.Normalize();
                else toObj = _player.forward;
                desiredTarget = _player.position + toObj * 3.0f;
            }
            else
            {
                desiredTarget = _player.position + (_player.right * sideOffset) + (_player.forward * forwardOffset);
            }

            desiredTarget.y = GetGroundY(desiredTarget);

            Vector3 currentPos = transform.position;
            Vector3 toTarget = desiredTarget - currentPos;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > 16f)
            {
                WarpBesidePlayer();
                return;
            }

            float currentMoveSpeed = 0f;

            if (dist > stopDistance)
            {
                float speed = dist > 4.0f ? sprintCatchupSpeed : (dist > 1.8f ? runSpeed : walkSpeed);
                Vector3 step = toTarget.normalized * (speed * Time.deltaTime);

                if (step.magnitude > dist)
                {
                    step = toTarget;
                }

                Vector3 newPos = currentPos + step;
                newPos.y = GetGroundY(newPos);
                transform.position = newPos;

                currentMoveSpeed = speed;

                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toTarget);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 12f * Time.deltaTime);
                }
            }
            else
            {
                Quaternion targetRot = Quaternion.LookRotation(_player.forward);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
                currentMoveSpeed = 0f;

                Vector3 grounded = transform.position;
                grounded.y = GetGroundY(grounded);
                transform.position = grounded;
            }

            if (_animator != null)
            {
                _animator.SetFloat(SpeedId, currentMoveSpeed);
            }
        }

        private void Awake()
        {
            if (groundMask.value == 0)
            {
                groundMask = ~0;
            }
            groundMask &= ~(1 << 2);

            var cc = GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }
        }

        private float GetGroundY(Vector3 pos)
        {
            if (groundMask.value == 0)
            {
                groundMask = ~0 & ~(1 << 2);
            }

            float playerY = _player != null ? _player.position.y : pos.y;
            float startY = Mathf.Max(pos.y, playerY) + 3.0f;
            Ray ray = new Ray(new Vector3(pos.x, startY, pos.z), Vector3.down);
            RaycastHit[] hits = Physics.RaycastAll(ray, 15f, groundMask, QueryTriggerInteraction.Ignore);
            
            float bestY = float.MinValue;
            bool foundGround = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null || col.isTrigger)
                    continue;

                if (col.transform == transform || col.transform.IsChildOf(transform))
                    continue;

                if (_player != null && (col.transform == _player || col.transform.IsChildOf(_player)))
                    continue;

                if (hits[i].point.y > bestY)
                {
                    bestY = hits[i].point.y;
                    foundGround = true;
                }
            }

            if (!foundGround)
            {
                bestY = _player != null ? (_player.position.y - 0.17f) : 0.55f;
            }

            float offset = footOffset > 0.01f ? footOffset : 0.28f;
            return bestY + offset;
        }

        public void GiveIdleHint() => TriggerHint();

        public void TriggerHint()
        {
            _isHinting = true;
            _hintTimer = 4.5f;
            _playerIdleTimer = 0f;

            if (_animator != null)
            {
                _animator.SetTrigger(TalkId);
            }

            if (ObjectiveManager.Instance != null)
            {
                DialogueUIL2.ShowDialogueDirect("Mono", ObjectiveManager.Instance.GetHintForCurrentStep());
            }
        }
    }
}
