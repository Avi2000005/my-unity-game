using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// Dark ink projectile launched by Ink Crawlers when attacking Ari.
    /// Flies through the air towards Ari, splatters on impact, and deals damage to Ari's health.
    /// Features:
    /// 1. Direct proximity detection against Ari (100% reliable even if physics casts miss).
    /// 2. SphereCast hit detection against Ari's collider and environment.
    /// 3. Correctly damages Level 2 HealthSystem and Level 1 AriHealth, updating HUD immediately.
    /// 4. Applies impact impulse / pushback to Ari.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Ink Splash Projectile")]
    public class InkSplashProjectile : MonoBehaviour
    {
        private float _speed = 12f;
        private float _maxRange = 10f;
        private int _damage = 10;
        private float _scale = 1.0f;
        private Vector3 _startPosition;
        private Vector3 _direction;
        private bool _hasHit;
        private GameObject _orbVisual;
        private Transform _playerTransform;

        public static InkSplashProjectile Spawn(Vector3 origin, Vector3 direction, float speed = 12f, float range = 10f, int damage = 10, float scale = 1.0f)
        {
            GameObject projObj = new GameObject("InkSplash_Projectile");
            projObj.transform.position = origin;

            InkSplashProjectile proj = projObj.AddComponent<InkSplashProjectile>();
            proj.Initialize(direction, speed, range, damage, scale);
            return proj;
        }

        public void Initialize(Vector3 direction, float speed, float range, int damage, float scale = 1.0f)
        {
            _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            _speed = speed;
            _maxRange = range;
            _damage = damage;
            _scale = Mathf.Max(0.2f, scale);
            _startPosition = transform.position;
            transform.forward = _direction;

            BuildVisual();
            FindPlayer();
        }

        private void FindPlayer()
        {
            if (_playerTransform != null) return;
            GameObject ari = GameObject.FindWithTag("Player") ?? GameObject.Find("Ari");
            if (ari != null)
            {
                _playerTransform = ari.transform;
            }
            else
            {
                var mover = Object.FindAnyObjectByType<Echoes.Painterly.AriMover>();
                if (mover != null) _playerTransform = mover.transform;
            }
        }

        private void BuildVisual()
        {
            _orbVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _orbVisual.name = "InkOrb";
            _orbVisual.transform.SetParent(transform, false);
            _orbVisual.transform.localPosition = Vector3.zero;
            _orbVisual.transform.localScale = new Vector3(0.5f, 0.5f, 0.6f) * _scale;
            Destroy(_orbVisual.GetComponent<Collider>());

            Renderer rend = _orbVisual.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ??
                           Shader.Find("Standard") ??
                           Shader.Find("Sprites/Default");
                if (s != null)
                {
                    Material mat = new Material(s);
                    // Dark, glossy black/indigo ink
                    mat.color = new Color(0.04f, 0.03f, 0.08f, 1f);
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", new Color(0.04f, 0.03f, 0.08f, 1f));
                    }
                    if (mat.HasProperty("_Smoothness"))
                    {
                        mat.SetFloat("_Smoothness", 0.9f);
                    }
                    rend.material = mat;
                }
            }

            // Dark ink glow light
            GameObject lightObj = new GameObject("InkGlow");
            lightObj.transform.SetParent(transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.25f, 0.1f, 0.5f);
            l.range = 2.5f * _scale;
            l.intensity = 2.0f;
        }

        private void Update()
        {
            if (_hasHit) return;

            FindPlayer();

            // 1. Proximity check directly against Ari's chest
            if (_playerTransform != null)
            {
                Vector3 playerCenter = _playerTransform.position + Vector3.up * 0.9f;
                float hitRadius = 1.0f * Mathf.Max(1.0f, _scale * 0.85f);
                if (Vector3.Distance(transform.position, playerCenter) <= hitRadius)
                {
                    HitPlayer(_playerTransform.gameObject, transform.position);
                    return;
                }
            }

            float step = _speed * Time.deltaTime;
            Vector3 nextPos = transform.position + _direction * step;

            // 2. SphereCast collision check against Ari's collider or environment
            float sphereRadius = 0.35f * Mathf.Max(1.0f, _scale * 0.75f);
            if (Physics.SphereCast(transform.position, sphereRadius, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                // Ignore enemy crawlers
                if (!hit.collider.GetComponentInParent<InkCrawlerL2AI>() && !hit.collider.GetComponentInParent<Echoes.Painterly.InkCrawler>())
                {
                    // Check if player Ari was hit
                    bool isAri = hit.collider.CompareTag("Player") ||
                                 hit.collider.GetComponentInParent<Echoes.Painterly.AriMover>() != null ||
                                 hit.collider.gameObject.name == "Ari" ||
                                 (hit.collider.GetComponentInParent<HealthSystem>() != null &&
                                  hit.collider.GetComponentInParent<InkCrawlerL2AI>() == null &&
                                  hit.collider.GetComponentInParent<Echoes.Painterly.InkCrawler>() == null &&
                                  hit.collider.GetComponentInParent<SmudgeBatAI>() == null);

                    if (isAri)
                    {
                        HitPlayer(hit.collider.gameObject, hit.point);
                    }
                    else
                    {
                        BurstAndDestroy(hit.point);
                    }
                    return;
                }
            }

            transform.position = nextPos;

            // Wobble/rotate ink glob in flight
            if (_orbVisual != null)
            {
                _orbVisual.transform.Rotate(0f, 0f, 220f * Time.deltaTime);
            }

            // Range check
            if (Vector3.Distance(_startPosition, transform.position) >= _maxRange)
            {
                BurstAndDestroy(transform.position);
            }
        }

        private void HitPlayer(GameObject playerGo, Vector3 hitPoint)
        {
            _hasHit = true;

            // 1. Level 2 HealthSystem damage
            HealthSystem health = playerGo.GetComponentInParent<HealthSystem>();
            if (health != null)
            {
                health.TakeDamage(_damage, hitPoint);
                Debug.Log($"[Echoes] Crawler ink attack hit Ari! Damage: {_damage}, Health left: {health.CurrentHealth}/{health.MaxHealth}");
            }

            // 2. Level 1 AriHealth damage (triggers flash & low-health stinger)
            var l1Health = playerGo.GetComponentInParent<Echoes.Painterly.AriHealth>() ??
                           Object.FindAnyObjectByType<Echoes.Painterly.AriHealth>();
            if (l1Health != null)
            {
                l1Health.TakeHit();
            }

            // 3. Impact pushback
            var mover = playerGo.GetComponentInParent<Echoes.Painterly.AriMover>();
            if (mover != null)
            {
                mover.TryPush(_direction * 2.5f);
            }

            BurstAndDestroy(hitPoint);
        }

        private void BurstAndDestroy(Vector3 point)
        {
            _hasHit = true;
            // Spawn black ink splash burst
            Echoes.Painterly.BrushStrokeFx.Spawn(point, Vector3.up, 1.8f);
            Destroy(gameObject);
        }
    }
}
