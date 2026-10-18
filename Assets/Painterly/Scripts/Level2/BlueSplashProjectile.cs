using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// BlueSplashProjectile - Paint projectile fired by Ari's brush attack.
    /// Homes gently toward targeted enemies (Crawlers or Smudge Bats), deals damage,
    /// splatters paint VFX on hit, and is GUARANTEED to destroy itself (never remains floating in air).
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Blue Splash Projectile")]
    public class BlueSplashProjectile : MonoBehaviour
    {
        private float _speed = 18f;
        private float _maxRange = 14f;
        private int _damage = 10;
        private Vector3 _startPosition;
        private Vector3 _direction;
        private Vector3 _targetPoint;
        private bool _hasTarget;
        private bool _hasHit;

        public static System.Action<Vector3, bool> OnAnySplashHit; // hitPoint, isEnemy

        private void Awake()
        {
            // Failsafe auto-destroy after 1.2s so no projectile EVER remains floating in the air
            Destroy(gameObject, 1.2f);
        }

        public void Initialize(Vector3 direction, float speed, float range, int damage, Vector3 targetPoint = default)
        {
            _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
            _speed = speed > 0f ? speed : 18f;
            _maxRange = range > 0f ? range : 14f;
            _damage = damage > 0 ? damage : 10;
            _startPosition = transform.position;
            _targetPoint = targetPoint;
            _hasTarget = targetPoint != default && targetPoint != Vector3.zero;
            transform.forward = _direction;
        }

        private void Update()
        {
            if (_hasHit) return;

            // Gentle homing assist towards targeted enemy or point
            if (_hasTarget)
            {
                Vector3 toTarget = (_targetPoint - transform.position);
                if (toTarget.sqrMagnitude > 0.1f)
                {
                    _direction = Vector3.Slerp(_direction, toTarget.normalized, 9f * Time.deltaTime);
                    transform.forward = _direction;
                }
            }

            float step = _speed * Time.deltaTime;
            Vector3 nextPos = transform.position + _direction * step;

            // 1. Spherecast for collision with wide radius (0.55m) to reliably hit crawlers and bats
            if (Physics.SphereCast(transform.position, 0.55f, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player") && hit.collider.GetComponentInParent<AriMover>() == null)
                {
                    Hit(hit.collider, hit.point);
                    return;
                }
            }

            // 2. Overlap sphere at next position to catch enemy colliders
            Collider[] overlaps = Physics.OverlapSphere(nextPos, 0.75f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in overlaps)
            {
                if (col.CompareTag("Player") || col.GetComponentInParent<AriMover>() != null) continue;
                HealthSystem enemyHp = col.GetComponentInParent<HealthSystem>();
                if (enemyHp != null)
                {
                    Hit(col, nextPos);
                    return;
                }
            }

            transform.position = nextPos;

            // Range check
            if (Vector3.Distance(_startPosition, transform.position) >= _maxRange)
            {
                BurstAndDestroy(transform.position, false);
            }
        }

        private void Hit(Collider other, Vector3 hitPoint)
        {
            if (_hasHit) return;
            _hasHit = true;

            HealthSystem health = other.GetComponentInParent<HealthSystem>();
            bool isEnemy = health != null;

            if (health != null)
            {
                health.TakeDamage(_damage, hitPoint);
            }

            BurstAndDestroy(hitPoint, isEnemy);
        }

        private void BurstAndDestroy(Vector3 point, bool isEnemy)
        {
            if (_hasHit && gameObject == null) return;
            _hasHit = true;
            OnAnySplashHit?.Invoke(point, isEnemy);
            SpawnSplashParticles(point);
            Destroy(gameObject);
        }

        private void SpawnSplashParticles(Vector3 point)
        {
            BrushStrokeFx.Spawn(point, Vector3.up, 1.35f);
        }

        private void OnDestroy()
        {
            _hasHit = true;
        }
    }
}
