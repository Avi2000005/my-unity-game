using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Level3
{
    /// <summary>
    /// Corrupted rock projectile hurled by Void Brute during its Big Magic Attack.
    /// Deals 30% damage to Ari's health (30 damage on 100 max HP) and knocks Ari backwards.
    /// Features:
    /// 1. Corrupted boulder visual with orbiting ink aura and rotation.
    /// 2. Homing/aimed trajectory towards Ari with slight arc.
    /// 3. Direct impact collision against Ari with particle burst and screen shake.
    /// </summary>
    [AddComponentMenu("Echoes/Level 3/Void Brut Rock Projectile")]
    public class VoidBrutRockProjectile : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 14f;
        [SerializeField] private float maxLifetime = 6.0f;
        [SerializeField] private int damage = 30; // 30% of Ari's health

        private Vector3 _velocity;
        private Vector3 _startPosition;
        private float _age = 0f;
        private bool _hasHit = false;
        private Transform _playerTransform;
        private GameObject _rockVisual;

        public static VoidBrutRockProjectile Spawn(Vector3 origin, Vector3 targetPos, float speed = 14f, int damage = 30)
        {
            GameObject obj = new GameObject("VoidBrut_Rock_Projectile");
            obj.transform.position = origin;

            var proj = obj.AddComponent<VoidBrutRockProjectile>();
            proj.Initialize(targetPos, speed, damage);
            return proj;
        }

        public void Initialize(Vector3 targetPos, float projSpeed, int dmg)
        {
            speed = projSpeed;
            damage = dmg;
            _startPosition = transform.position;

            FindPlayer();

            Vector3 aimPoint = targetPos;
            if (_playerTransform != null)
            {
                aimPoint = _playerTransform.position + Vector3.up * 0.9f;
            }

            Vector3 dir = (aimPoint - transform.position).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;

            _velocity = dir * speed;
            transform.forward = dir;

            BuildVisual();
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
                var mover = Object.FindAnyObjectByType<AriMover>();
                if (mover != null) _playerTransform = mover.transform;
            }
        }

        public static GameObject SpawnRockPreview(Transform parent)
        {
            GameObject holder = new GameObject("SummonedRockPreview");
            holder.transform.SetParent(parent, false);
            // Position above hands / chest for 3x giant brute
            holder.transform.localPosition = new Vector3(0f, 4.0f, 1.8f);

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "PreviewRockMesh";
            rock.transform.SetParent(holder.transform, false);
            rock.transform.localScale = new Vector3(1.6f, 1.4f, 1.7f);
            Collider c = rock.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = rock.GetComponent<Renderer>();
            if (r != null)
            {
                Material rockMat = Resources.Load<Material>("VoidBrut_Mat") ?? Resources.Load<Material>("Cast_InkCrawler");
                if (rockMat == null)
                {
                    Shader s = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    rockMat = new Material(s);
                    rockMat.color = new Color(0.04f, 0.03f, 0.08f, 1f);
                }
                r.material = rockMat;
            }

            return holder;
        }

        private void BuildVisual()
        {
            // Build rocky boulder mesh - large size matching Hulk brute
            _rockVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _rockVisual.name = "RockMesh";
            _rockVisual.transform.SetParent(transform, false);
            _rockVisual.transform.localScale = new Vector3(1.7f, 1.45f, 1.8f);

            // Destroy primitive collider (projectile handles its own physics detection)
            Collider c = _rockVisual.GetComponent<Collider>();
            if (c != null) Destroy(c);

            // Apply rocky dark void material
            Renderer r = _rockVisual.GetComponent<Renderer>();
            if (r != null)
            {
                Material rockMat = Resources.Load<Material>("VoidBrut_Mat") ?? Resources.Load<Material>("Cast_InkCrawler");
                if (rockMat == null)
                {
                    Shader s = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    rockMat = new Material(s);
                    rockMat.color = new Color(0.04f, 0.03f, 0.08f, 1f);
                }
                r.material = rockMat;
            }

            // Point light emitting subtle dark purple / ink glow
            GameObject lightObj = new GameObject("RockLight");
            lightObj.transform.SetParent(transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.35f, 0.1f, 0.6f);
            l.range = 4.0f;
            l.intensity = 2.0f;
        }

        private void Update()
        {
            if (_hasHit) return;

            _age += Time.deltaTime;
            if (_age >= maxLifetime)
            {
                ExplodeAndDestroy();
                return;
            }

            // Tumble / rotate rock visually in flight
            if (_rockVisual != null)
            {
                _rockVisual.transform.Rotate(new Vector3(180f, 260f, 90f) * Time.deltaTime, Space.Self);
            }

            // Subtle homing towards player's chest
            if (_playerTransform != null)
            {
                Vector3 toPlayer = (_playerTransform.position + Vector3.up * 0.9f) - transform.position;
                if (toPlayer.sqrMagnitude > 0.05f)
                {
                    Vector3 steer = Vector3.RotateTowards(_velocity.normalized, toPlayer.normalized, 1.8f * Time.deltaTime, 0f);
                    _velocity = steer * speed;
                    transform.forward = steer;
                }
            }

            // Apply slight gravity arc
            _velocity.y -= 2.5f * Time.deltaTime;

            float step = _velocity.magnitude * Time.deltaTime;
            Vector3 nextPos = transform.position + _velocity * Time.deltaTime;

            // Direct proximity detection against Ari
            if (_playerTransform != null)
            {
                float distToAri = Vector3.Distance(transform.position, _playerTransform.position + Vector3.up * 0.9f);
                if (distToAri <= 1.35f)
                {
                    HitPlayer(_playerTransform.gameObject, transform.position);
                    return;
                }
            }

            // Physics collision detection
            if (Physics.SphereCast(transform.position, 0.65f, _velocity.normalized, out RaycastHit hit, step + 0.1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("Player") || hit.collider.name.Contains("Ari") || hit.collider.GetComponentInParent<AriMover>() != null)
                {
                    HitPlayer(hit.collider.gameObject, hit.point);
                    return;
                }
                else if (!hit.collider.name.Contains("VoidBrut") && !hit.collider.name.Contains("Projectile"))
                {
                    // Hit environment / ground
                    ExplodeAndDestroy();
                    return;
                }
            }

            transform.position = nextPos;
        }

        private void HitPlayer(GameObject target, Vector3 hitPoint)
        {
            if (_hasHit) return;
            _hasHit = true;

            // Deal 30% damage to Ari's health
            var hs = target.GetComponentInParent<HealthSystem>();
            if (hs != null)
            {
                hs.TakeDamage(damage, hitPoint);
            }

            var ariMover = target.GetComponentInParent<AriMover>();
            if (ariMover != null)
            {
                Vector3 knockback = (_velocity.normalized + Vector3.up * 0.35f).normalized * 5.0f;
                ariMover.TryPush(knockback);
            }

            var ariHealth = target.GetComponentInParent<AriHealth>() ?? Object.FindAnyObjectByType<AriHealth>();
            if (ariHealth != null)
            {
                ariHealth.TakeHit();
            }

            Debug.Log($"[Echoes] VoidBrut Rock struck Ari for {damage} damage (30% HP)! Current HP: {(hs != null ? hs.CurrentHealth : -1)}");
            ExplodeAndDestroy();
        }

        private void ExplodeAndDestroy()
        {
            _hasHit = true;

            // Spawn shatter debris particles
            SpawnShatterDebris(transform.position);

            Destroy(gameObject);
        }

        private void SpawnShatterDebris(Vector3 pos)
        {
            // Spawn 5 small rock shards that scatter and fade
            for (int i = 0; i < 5; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "RockShard";
                shard.transform.position = pos + Random.insideUnitSphere * 0.3f;
                shard.transform.localScale = Vector3.one * Random.Range(0.12f, 0.25f);
                Collider sc = shard.GetComponent<Collider>();
                if (sc != null) Destroy(sc);

                Renderer r = shard.GetComponent<Renderer>();
                if (r != null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    Material sm = new Material(s);
                    sm.color = new Color(0.15f, 0.12f, 0.20f, 1f);
                    r.material = sm;
                }

                // Temporary physics or auto-destroy
                var rb = shard.AddComponent<Rigidbody>();
                rb.linearVelocity = (Random.onUnitSphere + Vector3.up * 0.5f) * Random.Range(3f, 6f);
                Destroy(shard, 1.2f);
            }
        }
    }
}
