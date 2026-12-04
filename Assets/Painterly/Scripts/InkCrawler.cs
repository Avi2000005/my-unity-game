#pragma warning disable CS0414
using UnityEngine;

namespace Echoes.Painterly
{
    [AddComponentMenu("Echoes/Ink Crawler")]
    public sealed class InkCrawler : MonoBehaviour
    {
        public enum State
        {
            Dormant,
            Alerted,
            Closing,
            Aiming,
            Lunging,
            Recover,
            Staggered,
            Spent
        }

        [Header("Body")]
        [Min(0.1f)]
        [SerializeField]
        private float bodyHeight = 1.1f;

        [Min(0.05f)]
        [SerializeField]
        private float bodyRadius = 0.34f;

        [Range(0.3f, 1f)]
        [SerializeField]
        private float eyeFraction = 0.85f;

        [Header("Noticing")]
        [Min(0.5f)]
        [SerializeField]
        private float noticeRadius = 15f;

        [Min(0.5f)]
        [SerializeField]
        private float forgetRadius = 25f;

        [Min(0.5f)]
        [SerializeField]
        private float giveUpSeconds = 12f;

        [Min(0f)]
        [SerializeField]
        private float alertSeconds = 0.35f;

        [Header("Moving")]
        [Min(0f)]
        [SerializeField]
        private float crawlSpeed = 1.8f;

        [Min(0f)]
        [SerializeField]
        private float closeSpeed = 2.6f;

        [SerializeField]
        private Vector3 home;

        [Min(0f)]
        [SerializeField]
        private float returnSpeed = 1.5f;

        [Header("Striking")]
        [Min(0f)]
        [SerializeField]
        private float lungeRange = 3.2f;

        [Min(0f)]
        [SerializeField]
        private float standoffRange = 2.0f;

        [Min(0.1f)]
        [SerializeField]
        private float lungeSeconds = 0.9f;

        [Min(0f)]
        [SerializeField]
        private float lungeReach = 1.4f;

        [Header("The brush")]
        [Min(0.2f)]
        [SerializeField]
        private float splashRadius = 1.8f;

        [Min(0.1f)]
        [SerializeField]
        private float staggerSeconds = 1.4f;

        [Min(0f)]
        [SerializeField]
        private float knockback = 1.6f;

        [Header("Ink Magic Attack")]
        [SerializeField]
        private float magicAimDuration = 0.65f;

        [SerializeField]
        private float magicCastDuration = 0.9f;

        [SerializeField]
        private float inkProjectileSpeed = 12f;

        [SerializeField]
        private float inkProjectileRange = 12f;

        [SerializeField]
        private int inkDamage = 10;

        [SerializeField]
        private int slotIndex = 0;

        public void SetSlot(int slot) => slotIndex = slot;

        [Header("Animator")]
        [SerializeField]
        private string speedParameter = "Speed";

        [SerializeField]
        private string crawlingParameter = "Crawling";

        [SerializeField]
        private string attackTrigger = "Attack";

        [Header("Wiring")]
        [SerializeField]
        private AriMover ari;

        [SerializeField]
        private MonoCompanion mono;

        [SerializeField]
        private bool log = true;

        private State _state;
        private float _alertLeft;
        private float _staggerLeft;
        private float _lungeLeft;
        private float _unseenSeconds;
        private float _lungeCooldown;
        private float _aimTimer;
        private float _attackTimer;
        private float _recoverTimer;
        private bool _projectileFired;
        private Light _bellyLight;
        private Renderer[] _meshRenderers;
        private Vector3 _lungeFrom;
        private Vector3 _lungeTo;
        private Animator _anim;
        private float _speedParam;
        private int _speedHash;
        private int _crawlHash;
        private int _attackHash;
        private static readonly int DieHash = Animator.StringToHash("Die");
        private bool _wired;
        private bool _hunting;
        private float _moved;
        private AriHealth _health;

        public State Now => _state;
        public float BodyHeight => bodyHeight;
        public float BodyRadius => bodyRadius;
        public float NoticeRadius => noticeRadius;
        public float ForgetRadius => forgetRadius;
        public float SplashRadius => splashRadius;
        public float StandoffRange => standoffRange;
        public float LungeRange => lungeRange;
        public Vector3 Home => home;
        public int Staggers { get; private set; }
        public int Lunges { get; private set; }
        public float HuntingSeconds { get; private set; }
        public bool EverNoticed { get; private set; }
        public bool Retired { get; private set; }
        public bool IsDead => Retired || _state == State.Spent;
        public bool LastHitWasBrush { get; private set; }
        public float LastPushMetres { get; private set; }

        public float DistanceToAri
        {
            get
            {
                if (ari != null)
                {
                    return Vector3.Distance(transform.position, ari.transform.position);
                }
                return float.PositiveInfinity;
            }
        }

        public bool CanBeStaggered => _state != State.Staggered && !Retired;
        public bool IsHunting => _hunting;

        public Vector3 Eye => transform.position + Vector3.up * (bodyHeight * eyeFraction);

        public Vector3 AriChest
        {
            get
            {
                if (ari != null)
                {
                    return ari.transform.position + Vector3.up * (ari.BodyHeight * 0.6f);
                }
                return transform.position + Vector3.up * 0.85f;
            }
        }

        public float AnimatorSpeed => (_anim != null) ? _anim.GetFloat(_speedHash) : 0f;
        public float MeasuredSpeed => _moved;

        private void Awake()
        {
            InkCrawlerEmerge component = GetComponent<InkCrawlerEmerge>();
            if (home == Vector3.zero || home == new Vector3(49f, 0f, 10.5f))
            {
                home = (component != null) ? component.StandPoint : transform.position;
            }
            Bind();
            EnsureVisible();
        }

        private void Bind()
        {
            if (!_wired)
            {
                _anim = GetComponentInChildren<Animator>(true);
                if (_anim != null)
                {
                    // Disable root motion so script maintains authority over motion & orientation without jitter
                    _anim.applyRootMotion = false;
                    _speedHash = Animator.StringToHash(speedParameter);
                    _crawlHash = Animator.StringToHash(crawlingParameter);
                    _attackHash = Animator.StringToHash(attackTrigger);
                }
                if (ari == null)
                {
                    ari = Object.FindAnyObjectByType<AriMover>(FindObjectsInactive.Include);
                }
                _meshRenderers = GetComponentsInChildren<Renderer>(true);
                SetupBellyLight();
                _wired = true;
            }
        }

        private void SetupBellyLight()
        {
            if (_bellyLight != null) return;
            Transform existing = transform.Find("CrawlerBellyLight");
            if (existing != null)
            {
                _bellyLight = existing.GetComponent<Light>();
                return;
            }
            GameObject lightObj = new GameObject("CrawlerBellyLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.45f, 0.1f);

            _bellyLight = lightObj.AddComponent<Light>();
            _bellyLight.type = LightType.Point;
            _bellyLight.color = new Color(1f, 0.5f, 0.15f);
            _bellyLight.range = 3.5f;
            _bellyLight.intensity = 0f;
            _bellyLight.enabled = false;
        }

        private void SetBellyGlow(bool active)
        {
            if (_bellyLight != null)
            {
                _bellyLight.enabled = active;
                _bellyLight.intensity = active ? 3.5f : 0f;
            }

            if (_meshRenderers == null) return;
            for (int i = 0; i < _meshRenderers.Length; i++)
            {
                Renderer r = _meshRenderers[i];
                if (r != null && r.material != null && r.material.HasProperty("_EmissionColor"))
                {
                    if (active)
                    {
                        r.material.EnableKeyword("_EMISSION");
                        r.material.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.15f) * 3.5f);
                    }
                    else
                    {
                        r.material.SetColor("_EmissionColor", Color.black);
                    }
                }
            }
        }

        private void EnsureVisible()
        {
            Renderer[] rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && !rends[i].enabled)
                {
                    rends[i].enabled = true;
                }
            }

            // Ensure not sunk below the floor
            if (transform.position.y < -0.05f)
            {
                Vector3 p = transform.position;
                p.y = Mathf.Max(0f, home.y);
                transform.position = p;
            }
        }

        private void Update()
        {
            if (Retired) return;
            Bind();
            EnsureVisible();

            float dt = Time.deltaTime;
            if (_state != State.Dormant && _state != State.Spent)
            {
                HuntingSeconds += dt;
            }
            if (_lungeCooldown > 0f) _lungeCooldown -= dt;
            _moved = 0f;

            switch (_state)
            {
                case State.Dormant:
                    Dormant(dt);
                    break;
                case State.Alerted:
                    Alerted(dt);
                    break;
                case State.Closing:
                    Closing(dt);
                    break;
                case State.Aiming:
                    Aiming(dt);
                    break;
                case State.Lunging:
                    Lunging(dt);
                    break;
                case State.Recover:
                    Recover(dt);
                    break;
                case State.Staggered:
                    Staggered(dt);
                    break;
                case State.Spent:
                    Spent(dt);
                    break;
            }
            Animate();
        }

        public void Aggro()
        {
            _hunting = true;
            Retired = false;
            _unseenSeconds = 0f;
            EverNoticed = true;
            EnsureVisible();

            if (_state == State.Dormant || _state == State.Spent || _state == State.Alerted)
            {
                Enter(State.Closing);
            }
            if (log)
            {
                Debug.Log("[Echoes] " + name + " aggro triggered! Chasing Ari at " + DistanceToAri.ToString("0.0") + "m");
            }
        }

        private void Dormant(float dt)
        {
            HoldStill();
            if (_hunting || SeesHer())
            {
                Notice();
            }
        }

        private void Alerted(float dt)
        {
            HoldStill();
            _alertLeft -= dt;
            FaceHer();
            if (_alertLeft <= 0f || _hunting)
            {
                Enter(State.Closing);
            }
        }

        /// <summary>
        /// Calculates a repulsion vector pushing away from all other active InkCrawlers
        /// so they never bunch up or overlap into each other.
        /// </summary>
        private Vector3 GetRepulsionFromOtherCrawlers()
        {
            Vector3 repel = Vector3.zero;
            InkCrawler[] all = Object.FindObjectsByType<InkCrawler>();
            for (int i = 0; i < all.Length; i++)
            {
                InkCrawler other = all[i];
                if (other == null || other == this || other.Retired) continue;

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                float minDist = 2.4f; // ~2.4m separation comfort zone
                if (dist < minDist && dist > 0.0001f)
                {
                    float factor = 1f - (dist / minDist);
                    repel += (diff / dist) * factor * 2.5f;
                }
                else if (dist <= 0.0001f)
                {
                    // Directly on top of each other: spread out radially
                    float angle = ((Mathf.Abs(GetHashCode()) + slotIndex * 3) % 8) * 45f * Mathf.Deg2Rad;
                    repel += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3f;
                }
            }
            return repel;
        }

        /// <summary>
        /// Hard collision depenetration against obstacles and other crawlers' colliders
        /// to guarantee meshes cannot intersect.
        /// </summary>
        private void Depenetrate()
        {
            // 1. Force mutual separation from other crawlers
            InkCrawler[] all = Object.FindObjectsByType<InkCrawler>();
            for (int i = 0; i < all.Length; i++)
            {
                InkCrawler other = all[i];
                if (other == null || other == this || other.Retired) continue;

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                float requiredSep = 1.8f;
                if (d < requiredSep)
                {
                    Vector3 pushDir;
                    if (d > 0.001f)
                    {
                        pushDir = diff / d;
                    }
                    else
                    {
                        float angle = ((Mathf.Abs(GetHashCode()) + slotIndex) % 6) * 60f * Mathf.Deg2Rad;
                        pushDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    }
                    float overlap = requiredSep - d;
                    transform.position += pushDir * (overlap * 0.55f);
                }
            }

            // 2. Physics obstacle depenetration
            Collider myCol = GetComponent<Collider>();
            if (myCol == null) return;

            Collider[] nearby = Physics.OverlapSphere(transform.position + Vector3.up * 0.45f, 0.9f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearby.Length; i++)
            {
                Collider other = nearby[i];
                if (other == null || other == myCol || other.isTrigger) continue;
                if (ari != null && other.transform.IsChildOf(ari.transform)) continue;

                if (Physics.ComputePenetration(myCol, transform.position, transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 pDir, out float pDist))
                {
                    pDir.y = 0f;
                    if (pDir.sqrMagnitude > 0.001f && pDist > 0.001f)
                    {
                        transform.position += pDir.normalized * (pDist + 0.03f);
                    }
                }
            }
        }

        private void Closing(float dt)
        {
            if (ari == null) return;

            float dist = DistanceToAri;
            if (dist <= lungeRange && _lungeCooldown <= 0f)
            {
                EnterAiming();
                return;
            }

            // Flank surround slot spacing around Ari so crawlers do not stack on the same point
            float flankAngle = (slotIndex * 120f) * Mathf.Deg2Rad;
            Vector3 surroundOffset = new Vector3(Mathf.Cos(flankAngle), 0f, Mathf.Sin(flankAngle)) * Mathf.Max(2.0f, standoffRange);
            Vector3 targetPos = ari.transform.position + surroundOffset;

            if (dist < standoffRange && _lungeCooldown > 0f)
            {
                Vector3 away = transform.position - ari.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f)
                {
                    targetPos = ari.transform.position + away.normalized * standoffRange;
                }
            }

            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            Vector3 moveDir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : Vector3.zero;

            // Apply mutual crawler separation repulsion force
            Vector3 repel = GetRepulsionFromOtherCrawlers();
            Vector3 combined = moveDir + repel;
            combined.y = 0f;
            if (combined.sqrMagnitude > 0.001f)
            {
                combined.Normalize();
            }

            float speed = (dist < 4f) ? crawlSpeed : closeSpeed;
            if (_lungeCooldown > 0f)
            {
                speed = 1.3f;
            }
            else if (_hunting)
            {
                speed = Mathf.Max(speed, 2.3f);
            }

            Vector3 step = combined * (speed * dt);
            float travelDist = Travel(combined, step.magnitude);
            if (travelDist > 0.001f)
            {
                transform.position += combined * travelDist;
                _moved = (dt > 0f) ? (travelDist / dt) : 0f;
            }
            else if (combined.sqrMagnitude > 0.001f)
            {
                // Sideways slide navigation around obstacles
                Vector3 right = Vector3.Cross(Vector3.up, combined);
                Vector3 tryA = (combined + right * 0.8f).normalized;
                float travelA = Travel(tryA, step.magnitude * 0.75f);
                if (travelA > 0.001f)
                {
                    transform.position += tryA * travelA;
                    _moved = (dt > 0f) ? (travelA / dt) : 0f;
                }
                else
                {
                    Vector3 tryB = (combined - right * 0.8f).normalized;
                    float travelB = Travel(tryB, step.magnitude * 0.75f);
                    if (travelB > 0.001f)
                    {
                        transform.position += tryB * travelB;
                        _moved = (dt > 0f) ? (travelB / dt) : 0f;
                    }
                }
            }

            FaceHer();
            Depenetrate();
            SetCrawling(false);
        }

        private void EnterAiming()
        {
            Enter(State.Aiming);
            _aimTimer = magicAimDuration;
            _projectileFired = false;
            FaceHer();
            HoldStill();
            SetBellyGlow(true);
        }

        private void Aiming(float dt)
        {
            HoldStill();
            FaceHer();
            _aimTimer -= dt;

            // Telegraph glow builds up as attack approaches
            if (_bellyLight != null)
            {
                _bellyLight.intensity = Mathf.Lerp(1.8f, 5.0f, 1f - Mathf.Clamp01(_aimTimer / Mathf.Max(0.01f, magicAimDuration)));
            }

            if (_aimTimer <= 0f)
            {
                BeginMagicAttack();
            }
        }

        private void BeginMagicAttack()
        {
            Enter(State.Lunging);
            _attackTimer = magicCastDuration;
            _projectileFired = false;
            FaceHer();
            HoldStill();
            Lunges++;

            if (_anim != null)
            {
                _anim.ResetTrigger(_attackHash);
                _anim.SetTrigger(_attackHash);
            }
        }

        private void Lunging(float dt)
        {
            HoldStill();
            _attackTimer -= dt;
            FaceHer();

            // Fire ink magic projectile ~0.26s into the cast animation
            if (!_projectileFired && _attackTimer <= (magicCastDuration - 0.26f))
            {
                _projectileFired = true;
                LaunchMagicInkProjectile();
            }

            if (_attackTimer <= 0f)
            {
                EndMagicAttack();
            }
        }

        private void LaunchMagicInkProjectile()
        {
            Vector3 aimTarget = AriChest;
            Vector3 spawnOrigin = transform.position + Vector3.up * 0.45f + transform.forward * 0.55f;
            Vector3 targetDir = (aimTarget - spawnOrigin).normalized;

            // Spawn ink magic projectile flying towards Ari just like Level 2!
            Echoes.Painterly.Level2.InkSplashProjectile.Spawn(spawnOrigin, targetDir, speed: inkProjectileSpeed, range: inkProjectileRange, damage: inkDamage);

            // Play prioritized crawler attack SFX (Priority 1)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.Crawler);

            // Muzzle burst VFX
            Echoes.Painterly.BrushStrokeFx.Spawn(spawnOrigin, targetDir, 1.4f);

            if (log)
            {
                Debug.Log("[Echoes] " + name + " fired ink magic projectile towards Ari!");
            }
        }

        private void EndMagicAttack()
        {
            SetBellyGlow(false);
            _recoverTimer = 0.5f;
            _lungeCooldown = 2.4f;
            Enter(State.Recover);
        }

        private void Recover(float dt)
        {
            HoldStill();
            FaceHer();
            _recoverTimer -= dt;
            if (_recoverTimer <= 0f)
            {
                Enter(State.Closing);
            }
        }

        private AriHealth Health()
        {
            if (_health == null)
            {
                _health = Object.FindAnyObjectByType<AriHealth>(FindObjectsInactive.Include);
            }
            return _health;
        }

        private void Staggered(float dt)
        {
            HoldStill();
            SetBellyGlow(false);
            _staggerLeft -= dt;
            if (_staggerLeft <= 0f)
            {
                Enter(State.Closing);
                _unseenSeconds = 0f;
            }
        }

        private void Spent(float dt)
        {
            SetBellyGlow(false);
            if (_hunting)
            {
                Enter(State.Closing);
                return;
            }
            SetCrawling(false);
            float d = Vector3.Distance(transform.position, home);
            if (d > 0.3f)
            {
                Vector3 moved = Towards(home, d, returnSpeed * dt);
                Face(moved);
                _moved = (dt > 0f) ? (moved.magnitude / dt) : 0f;
            }
            else
            {
                HoldStill();
                Enter(State.Dormant);
            }
        }

        private bool SeesHer()
        {
            if (ari == null || Retired) return false;
            if (_hunting) return true;
            return DistanceToAri <= noticeRadius;
        }

        private void Notice()
        {
            EverNoticed = true;
            _alertLeft = alertSeconds;
            _unseenSeconds = 0f;
            Enter(State.Alerted);
        }

        public bool Splash(Vector3 strokePoint, Vector3 fromAri)
        {
            if (!CanBeStaggered) return false;

            float d = Vector3.Distance(fromAri, transform.position);
            if (d > splashRadius + bodyRadius) return false;

            SetBellyGlow(false);
            _staggerLeft = 2.5f;
            _lungeCooldown = 2.8f;
            Staggers++;
            LastHitWasBrush = true;
            Enter(State.Staggered);

            Vector3 pushDir = transform.position - fromAri;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = -transform.forward;
            pushDir.Normalize();

            Push(pushDir * 2.4f);
            return true;
        }

        private Vector3 Towards(Vector3 to, float distance, float max)
        {
            Vector3 diff = new Vector3(to.x - transform.position.x, 0f, to.z - transform.position.z);
            if (diff.sqrMagnitude < 0.0001f || distance <= 0f) return Vector3.zero;

            Vector3 dir = diff.normalized;
            float num = Travel(dir, max);

            if (num > 0.001f)
            {
                transform.position += dir * num;
                return dir * num;
            }

            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 tryA = (dir + right * 0.8f).normalized;
            float travelA = Travel(tryA, max * 0.75f);
            if (travelA > 0.001f)
            {
                transform.position += tryA * travelA;
                return tryA * travelA;
            }

            Vector3 tryB = (dir - right * 0.8f).normalized;
            float travelB = Travel(tryB, max * 0.75f);
            if (travelB > 0.001f)
            {
                transform.position += tryB * travelB;
                return tryB * travelB;
            }

            return Vector3.zero;
        }

        private float Travel(Vector3 dir, float want)
        {
            if (want <= 0.0001f) return 0f;
            CapsuleAt(out var bottom, out var top);

            RaycastHit hit;
            if (!Physics.CapsuleCast(bottom, top, bodyRadius * 0.85f, dir, out hit, want, -1, QueryTriggerInteraction.Ignore))
            {
                return want;
            }

            if (hit.collider != null)
            {
                if (hit.collider.transform.IsChildOf(transform) || (ari != null && hit.collider.transform.IsChildOf(ari.transform)))
                {
                    return want;
                }
            }

            return Mathf.Clamp(hit.distance - 0.03f, 0f, want);
        }

        private void CapsuleAt(out Vector3 bottom, out Vector3 top)
        {
            float y = transform.position.y;
            bottom = new Vector3(transform.position.x, y + bodyRadius, transform.position.z);
            top = new Vector3(transform.position.x, y + bodyHeight - bodyRadius, transform.position.z);
            if (top.y < bottom.y) top = bottom;
        }

        private void Push(Vector3 delta)
        {
            float mag = delta.magnitude;
            if (mag > 0.001f)
            {
                Travel(delta.normalized, mag);
            }
        }

        private void FaceHer()
        {
            if (ari != null)
            {
                Vector3 toAri = ari.transform.position - transform.position;
                toAri.y = 0f;
                if (toAri.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(toAri.normalized, Vector3.up);
                }
            }
        }

        private void Face(Vector3 moved)
        {
            if (moved.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(moved.normalized, Vector3.up);
            }
        }

        private void HoldStill()
        {
            _moved = 0f;
            if (_anim != null)
            {
                _anim.SetBool(_crawlHash, false);
                _anim.SetFloat(_speedHash, 0f);
            }
        }

        private void Animate()
        {
            if (_anim != null)
            {
                float targetSpeed = (_state == State.Closing && _moved > 0.05f) ? 1.6f : 0f;
                float cur = _anim.GetFloat(_speedHash);
                _anim.SetFloat(_speedHash, Mathf.MoveTowards(cur, targetSpeed, 8f * Time.deltaTime));
                _anim.SetBool(_crawlHash, false);
            }
        }

        private void SetCrawling(bool on)
        {
            if (_anim != null)
            {
                _anim.SetBool(_crawlHash, false);
            }
        }

        private void Enter(State next)
        {
            _state = next;
            if (next != State.Staggered)
            {
                LastHitWasBrush = false;
            }
        }

        public void Die()
        {
            if (Retired) return;
            Retired = true;
            _hunting = false;
            _state = State.Spent;
            SetBellyGlow(false);
            HoldStill();
            if (_anim != null)
            {
                _anim.ResetTrigger(_attackHash);
                _anim.SetBool(_crawlHash, false);
                _anim.SetFloat(_speedHash, 0f);
                _anim.SetTrigger(DieHash);
                _anim.Play("Crawler_Death", 0, 0f);
            }
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
            if (log)
            {
                Debug.Log("[Echoes] " + name + " defeated on level victory!");
            }
        }

        public void ResetCrawler()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = true;
            }
            Staggers = 0;
            Lunges = 0;
            HuntingSeconds = 0f;
            EverNoticed = false;
            Retired = false;
            LastHitWasBrush = false;
            LastPushMetres = 0f;
            _state = State.Dormant;
            _alertLeft = _staggerLeft = _lungeLeft = _unseenSeconds = 0f;
            _aimTimer = _attackTimer = _recoverTimer = 0f;
            _projectileFired = false;
            _hunting = false;
            _moved = 0f;
            SetBellyGlow(false);
            transform.position = home;
            Physics.SyncTransforms();
            EnsureVisible();
        }

        public bool BlockedFromPost(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.001f) return false;
            RaycastHit hit;
            if (!Physics.Raycast(from, dir / dist, out hit, dist, -1, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.collider != null)
            {
                if (hit.collider.transform.IsChildOf(transform)) return false;
                if (ari != null && hit.collider.transform.IsChildOf(ari.transform)) return false;
            }
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.1f, 0.7f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, noticeRadius);
            Gizmos.color = new Color(0.6f, 0.1f, 0.7f, 0.18f);
            Gizmos.DrawWireSphere(transform.position, forgetRadius);
            Gizmos.color = new Color(0.2f, 0.9f, 0.9f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, lungeRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(home, 0.3f);
        }
    }
}
