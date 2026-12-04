using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// SmudgeBatAI - Controls aerial combat AI for the Smudge Bat in Ambush 2.
    /// 1. Pursues Ari aggressively in the clearing with dynamic wing flapping.
    /// 2. Attacks Ari through dark ink projectiles (InkSplashProjectile) just like Ink Crawlers,
    ///    along with telegraphed swooping dives that damage Ari's health.
    /// 3. Can be targeted by Ari using the orange aim-lock reticle and defeated with Blue Splash attacks.
    /// 4. Advances one by one across 3 waves until all bats are defeated.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Smudge Bat AI")]
    [ExecuteAlways]
    [RequireComponent(typeof(HealthSystem))]
    public class SmudgeBatAI : MonoBehaviour
    {
        public enum State
        {
            Spawn,
            Chase,
            Circle,
            Screech,
            Aiming,
            Dive,
            Recover,
            Dead
        }

        public State CurrentState { get; set; } = State.Spawn;
        public bool IsDead => CurrentState == State.Dead;
        public bool IsVulnerable => CurrentState == State.Aiming || CurrentState == State.Dive || CurrentState == State.Recover;

        // Static wave coordination
        public static int ActiveAttackersCount { get; private set; }
        public static float LastDiveStartTime { get; private set; }

        [Header("Configuration")]
        [SerializeField] private Level2Config config;
        [SerializeField] private float chaseSpeed = 7.5f;
        [SerializeField] private float orbitRadius = 4.2f;
        [SerializeField] private float hoverHeight = 3.2f;
        [SerializeField] private float attackInterval = 1.8f;

        private HealthSystem _health;
        private SmudgeBatAnimator _animator;
        private Transform _player;
        private float _orbitAngle;
        private float _stateTimer;
        private float _attackTimer;
        private Vector3 _diveTargetPoint;
        private Vector3 _diveStartPoint;
        private GameObject _shadowMarker;
        private Collider _hitboxCollider;
        private bool _inkFired;

        public static event System.Action<SmudgeBatAI> OnBatDied;

        public void EnsureComponents()
        {
            if (_health == null)
            {
                _health = GetComponent<HealthSystem>();
                if (_health != null)
                {
                    _health.OnDamaged -= HandleDamaged;
                    _health.OnDamaged += HandleDamaged;
                    _health.OnDied -= HandleDied;
                    _health.OnDied += HandleDied;
                }
            }
            if (_animator == null)
            {
                _animator = GetComponent<SmudgeBatAnimator>() ?? gameObject.AddComponent<SmudgeBatAnimator>();
            }
            if (_hitboxCollider == null)
            {
                _hitboxCollider = GetComponent<Collider>();
            }
        }

        private void Awake()
        {
            EnsureComponents();
            if (config == null) config = Level2Config.Instance;

            if (_health != null)
            {
                int maxHp = config != null ? config.batMaxHealth : 20;
                _health.SetMaxHealth(maxHp);
            }

            _orbitAngle = Random.Range(0f, 360f);
            _attackTimer = Random.Range(1.0f, attackInterval);
        }

        private void Start()
        {
            FindPlayer();
            CurrentState = State.Spawn;
            _stateTimer = 0f;
            if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Fly;
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
        }

        public void Initialize(Transform center, float radius, float height)
        {
            FindPlayer();
            Vector3 centerPos = _player != null ? _player.position : (center != null ? center.position : transform.position);
            transform.position = centerPos + new Vector3(Random.Range(-3f, 3f), 12.0f, Random.Range(-3f, 3f));

            CurrentState = State.Spawn;
            _stateTimer = 0f;
            _attackTimer = 1.0f; // Quick first attack
            if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Fly;
        }

        private void Update()
        {
            if (CurrentState == State.Dead) return;

            FindPlayer();
            if (_player == null) return;

            switch (CurrentState)
            {
                case State.Spawn:
                    UpdateSpawn();
                    break;
                case State.Chase:
                    UpdateChase();
                    break;
                case State.Circle:
                    UpdateCircle();
                    break;
                case State.Screech:
                case State.Aiming:
                    UpdateAiming();
                    break;
                case State.Dive:
                    UpdateDive();
                    break;
                case State.Recover:
                    UpdateRecover();
                    break;
            }
        }

        private void UpdateSpawn()
        {
            _stateTimer += Time.deltaTime;

            // Swoop down towards Ari from the sky
            Vector3 target = _player.position + Vector3.up * hoverHeight;
            transform.position = Vector3.MoveTowards(transform.position, target, 9.5f * Time.deltaTime);

            Vector3 moveDir = target - transform.position;
            if (moveDir.sqrMagnitude > 0.05f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir.normalized), 10f * Time.deltaTime);
            }

            if (Vector3.Distance(transform.position, target) < 2.5f || _stateTimer >= 1.1f)
            {
                CurrentState = State.Chase;
                _stateTimer = 0f;
            }
        }

        private void UpdateChase()
        {
            float distToAri = Vector3.Distance(transform.position, _player.position);

            Vector3 toAri = (_player.position - transform.position);
            toAri.y = 0f;

            Vector3 targetHover = _player.position + Vector3.up * hoverHeight;
            if (toAri.sqrMagnitude > 0.01f)
            {
                targetHover += -toAri.normalized * 3.5f;
            }

            transform.position = Vector3.MoveTowards(transform.position, targetHover, chaseSpeed * Time.deltaTime);

            Vector3 faceDir = _player.position - transform.position;
            if (faceDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir.normalized), 12f * Time.deltaTime);
            }

            if (distToAri <= 7.0f)
            {
                CurrentState = State.Circle;
            }
        }

        private void UpdateCircle()
        {
            float distToAri = Vector3.Distance(transform.position, _player.position);

            if (distToAri > 9.0f)
            {
                CurrentState = State.Chase;
                return;
            }

            // Circle around Ari at hover height with wing flapping
            _orbitAngle += 45f * Time.deltaTime;
            float rad = _orbitAngle * Mathf.Deg2Rad;

            float waveY = Mathf.Sin(Time.time * 2.8f) * 0.35f;
            Vector3 targetPos = _player.position + new Vector3(Mathf.Cos(rad) * orbitRadius, hoverHeight + waveY, Mathf.Sin(rad) * orbitRadius);

            transform.position = Vector3.MoveTowards(transform.position, targetPos, 6.0f * Time.deltaTime);

            // Turn to face Ari
            Vector3 faceDir = _player.position - transform.position;
            if (faceDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir.normalized), 8f * Time.deltaTime);
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                StartScreech();
            }
        }

        public void StartAiming() => StartScreech();

        public void StartScreech()
        {
            EnsureComponents();
            CurrentState = State.Screech;
            ActiveAttackersCount++;
            _stateTimer = 0f;
            _inkFired = false;
            LastDiveStartTime = Time.time;

            if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Screech;

            // Spawn dark inky shadow telegraph under Ari
            Vector3 markerPos = _player != null ? _player.position : transform.position;
            SpawnShadowMarker(markerPos);

            // Ink gathering charge effect at bat's muzzle
            BrushStrokeFx.Spawn(transform.position + transform.forward * 0.5f, transform.forward, 0.9f);
        }

        private void SpawnShadowMarker(Vector3 atPos)
        {
            if (_shadowMarker != null) Destroy(_shadowMarker);

            _shadowMarker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _shadowMarker.name = "BatShadowTelegraph";
            _shadowMarker.transform.position = new Vector3(atPos.x, 0.03f, atPos.z);
            _shadowMarker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _shadowMarker.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

            Collider c = _shadowMarker.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = _shadowMarker.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Sprites/Default") ??
                           Shader.Find("Universal Render Pipeline/Unlit") ??
                           Shader.Find("Unlit/Color");
                if (s != null)
                {
                    Material m = new Material(s);
                    m.color = new Color(0.06f, 0.04f, 0.10f, 0.65f); // inky shadow
                    r.material = m;
                }
            }
        }

        private void UpdateAiming()
        {
            _stateTimer += Time.deltaTime;
            float aimDuration = 0.60f;
            float lockDelay = 0.35f;

            if (_player != null)
            {
                Vector3 toPlayer = _player.position - transform.position;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 14f * Time.deltaTime);
                }

                // Shadow telegraph tracks Ari for first 0.35s, then locks so player can dodge
                if (_stateTimer < lockDelay && _shadowMarker != null)
                {
                    _shadowMarker.transform.position = new Vector3(_player.position.x, 0.03f, _player.position.z);
                }
            }

            // Launch the dark ink projectile towards Ari just like the ink crawler!
            if (!_inkFired && _stateTimer >= 0.45f)
            {
                _inkFired = true;
                LaunchInkProjectile();
            }

            if (_stateTimer >= aimDuration)
            {
                StartDive();
            }
        }

        private void LaunchInkProjectile()
        {
            Vector3 spawnOrigin = transform.position + transform.forward * 0.6f;
            Vector3 aimTarget = _player != null ? (_player.position + Vector3.up * 0.85f) : (spawnOrigin + transform.forward * 8f);
            Vector3 dir = (aimTarget - spawnOrigin).normalized;

            // Spawn ink projectile flying at Ari (deals 10 damage, splashes ink on impact)
            InkSplashProjectile.Spawn(spawnOrigin, dir, speed: 13.5f, range: 25f, damage: 10);

            // Play prioritized bat attack SFX (Priority 2)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.Bat);

            // Muzzle launch burst
            BrushStrokeFx.Spawn(spawnOrigin, dir, 1.5f);
        }

        public void StartDive()
        {
            EnsureComponents();
            CurrentState = State.Dive;
            _stateTimer = 0f;
            LastDiveStartTime = Time.time;
            _diveStartPoint = transform.position;
            _diveTargetPoint = _shadowMarker != null ? _shadowMarker.transform.position : (_player != null ? _player.position : transform.position);

            // Play prioritized bat attack SFX (Priority 2)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.Bat);

            if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Dive;
        }

        private void UpdateDive()
        {
            _stateTimer += Time.deltaTime;
            float diveSpeed = 16f;
            float dist = Vector3.Distance(_diveStartPoint, _diveTargetPoint);
            float totalTime = Mathf.Max(0.25f, dist / diveSpeed);
            float t = Mathf.Clamp01(_stateTimer / totalTime);

            Vector3 pos = Vector3.Lerp(_diveStartPoint, _diveTargetPoint, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 0.3f * (1f - t);
            transform.position = pos;

            Vector3 toTarget = _diveTargetPoint - transform.position;
            if (toTarget.sqrMagnitude > 0.02f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget.normalized), 20f * Time.deltaTime);
            }

            // Contact damage to Ari during dive
            if (_player != null && Vector3.Distance(transform.position, _player.position) < 2.2f)
            {
                int dmg = 10;
                HealthSystem ariHealth = _player.GetComponent<HealthSystem>();
                if (ariHealth != null)
                {
                    ariHealth.TakeDamage(dmg, transform.position);
                }
                AriHealth ah = _player.GetComponent<AriHealth>();
                if (ah != null)
                {
                    ah.TakeHit();
                }

                AriMover mover = _player.GetComponent<AriMover>();
                if (mover != null)
                {
                    Vector3 push = (_player.position - transform.position).normalized;
                    push.y = 0.15f;
                    mover.TryPush(push * 2.0f);
                }

                BrushStrokeFx.Spawn(transform.position, Vector3.up, 1.8f);

                EndDive();
                return;
            }

            if (t >= 1f || Vector3.Distance(transform.position, _diveTargetPoint) < 0.8f)
            {
                EndDive();
            }
        }

        private void EndDive()
        {
            if (_shadowMarker != null)
            {
                Destroy(_shadowMarker);
            }

            CurrentState = State.Recover;
            _stateTimer = 0f;
            _attackTimer = attackInterval * Random.Range(0.85f, 1.15f);
            if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Climb;
        }

        private void UpdateRecover()
        {
            _stateTimer += Time.deltaTime;

            float climbSpeed = 8.5f;
            Vector3 forwardClimb = transform.forward * (climbSpeed * 0.6f * Time.deltaTime) + Vector3.up * (climbSpeed * Time.deltaTime);
            transform.position += forwardClimb;

            float targetY = (_player != null ? _player.position.y : 0f) + hoverHeight;

            if (transform.position.y >= targetY || _stateTimer >= 0.75f)
            {
                CurrentState = State.Circle;
                ActiveAttackersCount = Mathf.Max(0, ActiveAttackersCount - 1);
                if (_animator != null) _animator.State = SmudgeBatAnimator.AnimState.Fly;
            }
        }

        private void HandleDamaged(int damage, Vector3 hitPoint)
        {
            if (CurrentState == State.Dead) return;

            if (_animator != null) _animator.PlayFlinch();

            if (CurrentState == State.Aiming)
            {
                if (_shadowMarker != null) Destroy(_shadowMarker);
                ActiveAttackersCount = Mathf.Max(0, ActiveAttackersCount - 1);
                CurrentState = State.Recover;
                _stateTimer = 0f;
            }

            // Blue paint splatter feedback on hit
            BrushStrokeFx.Spawn(transform.position, Vector3.up, 1.5f);
        }

        private void HandleDied()
        {
            if (CurrentState == State.Dead) return;

            if (CurrentState == State.Aiming || CurrentState == State.Dive)
            {
                ActiveAttackersCount = Mathf.Max(0, ActiveAttackersCount - 1);
            }

            if (_shadowMarker != null) Destroy(_shadowMarker);

            CurrentState = State.Dead;
            if (_hitboxCollider != null) _hitboxCollider.enabled = false;

            if (_animator != null) _animator.PlayDeath();

            // Vibrant blue/black death burst
            BrushStrokeFx.Spawn(transform.position, Vector3.up, 2.8f);
            OnBatDied?.Invoke(this);

            Destroy(gameObject, 0.65f);
        }

        private void OnDisable()
        {
            if (_shadowMarker != null) Destroy(_shadowMarker);
        }

        private void OnDestroy()
        {
            if (_shadowMarker != null) Destroy(_shadowMarker);
        }
    }
}
