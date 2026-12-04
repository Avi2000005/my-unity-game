using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// Level 2 Ink Crawler AI with Magic Attack.
    /// HP 30 (3 hits from Blue Splash at 10 damage each).
    /// Combat Design:
    /// 1. Crawlers come ONE BY ONE to engage Ari in 1-on-1 duels.
    /// 2. Relentlessly pursues and chases Ari across the clearing (walkSpeed ~2.6 m/s, Crawler_Walk clip).
    /// 3. Always turns to face Ari directly before and during attacks.
    /// 4. When in attack range (~2.4m), channels and aims its warm ink magic glow (0.75s).
    /// 5. Executes Magic Attack: faces Ari squarely, triggers Crawler_Attack magic cast animation,
    ///    and launches a dark ink magic projectile with magic burst VFX towards Ari's chest!
    /// 6. Recovers and immediately resumes chasing Ari until either Ari is finished or the crawler is defeated.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Ink Crawler L2 AI")]
    [RequireComponent(typeof(HealthSystem))]
    public class InkCrawlerL2AI : MonoBehaviour
    {
        public enum State { Idle, Walk, Aiming, MagicAttack, Recover, Dissolve }

        [Header("Configuration")]
        [SerializeField] private Level2Config config;
        [SerializeField] private int slotIndex = 0;
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float attackRange = 2.4f;
        [SerializeField] private float aimDuration = 0.75f;
        [SerializeField] private float castDuration = 1.0f;

        public State CurrentState { get; private set; } = State.Walk;
        public bool IsDead => CurrentState == State.Dissolve;

        public static bool AggroAwakened { get; private set; } = true;

        private HealthSystem _health;
        private Transform _player;
        private Animator _anim;
        private Renderer[] _renderers;
        private Transform _visual;
        private Vector3 _visualBaseLocal;
        private bool _hasAnim;
        private float _stateTimer;
        private float _attackCooldown;
        private Vector3 _aimDirection;
        private Light _bellyLight;
        private bool _magicFired;

        public static event System.Action<InkCrawlerL2AI> OnCrawlerDied;

        public static void ResetAggro()
        {
            AggroAwakened = true;
        }

        private void Awake()
        {
            _health = GetComponent<HealthSystem>();
            if (config == null) config = Level2Config.Instance;
            _health.SetMaxHealth(config.crawlerMaxHealth);
            _health.OnDamaged += HandleDamaged;
            _health.OnDied    += HandleDied;

            _renderers = GetComponentsInChildren<Renderer>(true);
            _anim      = GetComponentInChildren<Animator>();
            _hasAnim   = _anim != null && _anim.runtimeAnimatorController != null;

            // Ensure root motion is disabled so script has full authority over facing direction & motion
            if (_anim != null)
            {
                _anim.applyRootMotion = false;
            }

            if (GetComponent<Collider>() == null)
            {
                var cap = gameObject.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.4f, 0f);
                cap.radius = 0.4f;
                cap.height = 0.9f;
            }

            Transform vis = transform.Find("Visual");
            if (vis == null && transform.childCount > 0) vis = transform.GetChild(0);
            _visual = vis;
            if (_visual != null) _visualBaseLocal = _visual.localPosition;

            SetupBellyLight();
            EnsureMaterialsAndTextures();
        }

        private void EnsureMaterialsAndTextures()
        {
            if (_renderers != null)
            {
                Material crawlerMat = Resources.Load<Material>("Cast_InkCrawler");
                foreach (var r in _renderers)
                {
                    if (r != null)
                    {
                        if (crawlerMat != null && (r.sharedMaterial == null || r.sharedMaterial.name.Contains("Default") || r.sharedMaterial.name.Contains("Lit")))
                        {
                            r.material = crawlerMat;
                        }

                        if (r.material != null)
                        {
                            if (r.material.HasProperty("_ColorRestore"))
                            {
                                r.material.SetFloat("_ColorRestore", 1.0f);
                            }
                            if (r.material.HasProperty("_RestoreBoost"))
                            {
                                r.material.SetFloat("_RestoreBoost", 1.2f);
                            }
                            if (r.material.HasProperty("_BaseColor"))
                            {
                                r.material.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.9f, 1f));
                            }
                        }
                    }
                }
            }
        }

        private void SetupBellyLight()
        {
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

        private void Start()
        {
            GetPlayer();

            // Start walking directly towards Ari to initiate combat
            CurrentState = State.Walk;
            _attackCooldown = 0.35f;
        }

        public void SetSlot(int slot) => slotIndex = slot;

        private Transform GetPlayer()
        {
            if (_player != null) return _player;

            GameObject ari = GameObject.FindWithTag("Player") ?? GameObject.Find("Ari");
            if (ari != null)
            {
                _player = ari.transform;
            }
            else
            {
                var mover = Object.FindAnyObjectByType<Echoes.Painterly.AriMover>();
                if (mover != null) _player = mover.transform;
            }
            return _player;
        }

        private void Update()
        {
            if (IsDead) return;
            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

            switch (CurrentState)
            {
                case State.Idle:
                    UpdateIdle();
                    break;
                case State.Walk:
                    UpdateWalk();
                    break;
                case State.Aiming:
                    UpdateAiming();
                    break;
                case State.MagicAttack:
                    UpdateMagicAttack();
                    break;
                case State.Recover:
                    UpdateRecover();
                    break;
            }

            if (!_hasAnim)
            {
                ProceduralBob();
            }
        }

        private void UpdateIdle()
        {
            if (_hasAnim)
            {
                _anim.SetFloat("Speed", 0f);
                _anim.SetBool("Crawling", false);
            }

            Transform p = GetPlayer();
            if (p != null && Vector3.Distance(transform.position, p.position) <= 30f)
            {
                CurrentState = State.Walk;
            }
        }

        /// <summary>
        /// Relentlessly chases Ari across the clearing and stays directly facing Ari.
        /// When in attack range (~2.4m), stops and begins magic attack.
        /// </summary>
        private void UpdateWalk()
        {
            Transform p = GetPlayer();
            if (p == null) return;

            float distToAri = Vector3.Distance(transform.position, p.position);
            Vector3 toAri = p.position - transform.position;
            toAri.y = 0f;

            // Always orient directly towards Ari
            FacePlayerDirect(360f);

            if (distToAri > attackRange)
            {
                // Aggressively chase Ari to finish Ari
                Vector3 moveDir = toAri.normalized;
                MoveWithCollision(moveDir, walkSpeed, Time.deltaTime);

                if (_hasAnim)
                {
                    _anim.SetFloat("Speed", 1.6f);
                    _anim.SetBool("Crawling", false);
                }
            }
            else
            {
                // In combat range:
                if (_attackCooldown <= 0f)
                {
                    EnterAiming();
                }
                else
                {
                    // Attack is on cooldown: keep pressure on Ari by stalking closely
                    if (distToAri > 1.6f)
                    {
                        Vector3 moveDir = toAri.normalized;
                        MoveWithCollision(moveDir, walkSpeed * 0.5f, Time.deltaTime);
                        if (_hasAnim) _anim.SetFloat("Speed", 1.0f);
                    }
                    else
                    {
                        if (_hasAnim) _anim.SetFloat("Speed", 0f);
                    }
                }
            }
        }

        private void MoveWithCollision(Vector3 moveDir, float speed, float dt)
        {
            float dist = speed * dt;
            if (dist <= 0.0001f || moveDir.sqrMagnitude <= 0.0001f) return;

            Vector3 rayOrigin = transform.position + Vector3.up * 0.4f;
            int mask = LayerMask.GetMask("Default", "Environment", "Obstacle");
            if (mask == 0) mask = ~0;

            // Check obstacle collision ahead (trees, rocks, FrostBarrier)
            if (Physics.SphereCast(rayOrigin, 0.35f, moveDir, out RaycastHit hit, dist + 0.15f, mask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player") && !hit.collider.name.Contains("Ari") && !hit.collider.name.Contains("Crawler"))
                {
                    Vector3 normal = hit.normal;
                    normal.y = 0f;
                    if (normal.sqrMagnitude > 0.001f)
                    {
                        normal.Normalize();
                        Vector3 slideDir = Vector3.ProjectOnPlane(moveDir, normal);
                        slideDir.y = 0f;
                        if (slideDir.sqrMagnitude > 0.001f)
                        {
                            moveDir = slideDir.normalized;
                        }
                        else
                        {
                            dist = 0f;
                        }
                    }
                }
            }

            if (dist > 0f)
            {
                transform.position += moveDir * dist;
            }

            // Depenetrate against nearby solid obstacles
            Collider myCol = GetComponent<Collider>();
            if (myCol != null)
            {
                Collider[] nearby = Physics.OverlapSphere(transform.position + Vector3.up * 0.4f, 0.5f, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < nearby.Length; i++)
                {
                    Collider other = nearby[i];
                    if (other == null || other == myCol || other.isTrigger || other.CompareTag("Player") || other.name.Contains("Ari")) continue;

                    if (Physics.ComputePenetration(myCol, transform.position, transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 pDir, out float pDist))
                    {
                        pDir.y = 0f;
                        if (pDir.sqrMagnitude > 0.001f && pDist > 0.001f)
                        {
                            transform.position += pDir.normalized * (pDist + 0.02f);
                        }
                    }
                }
            }

            // Impenetrable FrostBarrier containment: ensure enemy cannot bypass or exit active closed barrier
            var barriers = FrostBarrier.ActiveBarriers;
            if (barriers != null)
            {
                for (int i = 0; i < barriers.Count; i++)
                {
                    var b = barriers[i];
                    if (b != null && b.IsClosed)
                    {
                        Vector3 toCenter = transform.position - b.transform.position;
                        toCenter.y = 0f;
                        float maxR = b.Radius - 0.8f;
                        if (toCenter.magnitude > maxR && toCenter.magnitude > 0.001f)
                        {
                            transform.position = b.transform.position + toCenter.normalized * maxR + Vector3.up * transform.position.y;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Stops walking, squarely faces Ari, and channels magic energy in belly & mouth.
        /// </summary>
        private void EnterAiming()
        {
            CurrentState = State.Aiming;
            _stateTimer = 0f;
            _magicFired = false;

            SnapFacePlayer();

            if (_hasAnim)
            {
                _anim.SetFloat("Speed", 0f);
                _anim.SetBool("Crawling", false);
            }

            SetBellyGlow(true);
        }

        private void UpdateAiming()
        {
            _stateTimer += Time.deltaTime;

            // Continuously track and face Ari during aiming telegraph
            FacePlayerDirect(360f);

            // Warm glow builds up
            float glowFactor = Mathf.Lerp(2.0f, 5.0f, _stateTimer / aimDuration);
            if (_bellyLight != null) _bellyLight.intensity = glowFactor;

            if (_stateTimer >= aimDuration)
            {
                ExecuteMagicAttack();
            }
        }

        /// <summary>
        /// Executes Magic Attack: faces Ari squarely, triggers Crawler_Attack magic cast animation,
        /// and prepares the dark ink projectile.
        /// </summary>
        private void ExecuteMagicAttack()
        {
            CurrentState = State.MagicAttack;
            _stateTimer = 0f;
            _magicFired = false;

            // Lock facing directly to Ari
            SnapFacePlayer();

            Transform p = GetPlayer();
            Vector3 aimTarget = p != null ? (p.position + Vector3.up * 0.85f) : (transform.position + transform.forward * 5f + Vector3.up * 0.85f);
            Vector3 origin = transform.position + Vector3.up * 0.5f + transform.forward * 0.6f;
            _aimDirection = (aimTarget - origin).normalized;

            // Trigger magic attack animation (Crawler_Attack)
            if (_hasAnim)
            {
                _anim.applyRootMotion = false;
                _anim.ResetTrigger("Attack");
                _anim.SetTrigger("Attack");
                _anim.SetFloat("Speed", 1.0f);
            }
        }

        private void UpdateMagicAttack()
        {
            _stateTimer += Time.deltaTime;

            // Fire magic projectile at ~0.28s into the cast animation
            if (!_magicFired && _stateTimer >= 0.28f)
            {
                _magicFired = true;
                LaunchMagicProjectile();
            }

            // Keep facing Ari during cast
            FacePlayerDirect(180f);

            // Allow magic attack animation to play through
            if (_stateTimer >= castDuration)
            {
                EndMagicAttack();
            }
        }

        private void LaunchMagicProjectile()
        {
            Transform p = GetPlayer();
            Vector3 aimTarget = p != null ? (p.position + Vector3.up * 0.85f) : (transform.position + transform.forward * 5f + Vector3.up * 0.85f);
            Vector3 spawnOrigin = transform.position + Vector3.up * 0.5f + transform.forward * 0.6f;
            Vector3 targetDir = (aimTarget - spawnOrigin).normalized;

            int dmg = (config != null) ? config.crawlerDashDamage : 10;

            // Spawn ink magic projectile flying towards Ari at 12 m/s
            InkSplashProjectile.Spawn(spawnOrigin, targetDir, speed: 12f, range: 10f, damage: dmg);

            // Play prioritized crawler attack SFX (Priority 1)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.Crawler);

            // If Ari is in close melee range (<= 1.8m), also apply melee damage directly
            if (p != null && Vector3.Distance(transform.position, p.position) <= 1.8f)
            {
                var ariHealth = p.GetComponent<HealthSystem>();
                if (ariHealth != null) ariHealth.TakeDamage(dmg, transform.position + Vector3.up * 0.5f);
                var ariMover = p.GetComponent<Echoes.Painterly.AriMover>();
                if (ariMover != null) ariMover.TryPush(transform.forward * 2.5f);
                var l1Health = p.GetComponent<Echoes.Painterly.AriHealth>() ?? Object.FindAnyObjectByType<Echoes.Painterly.AriHealth>();
                if (l1Health != null) l1Health.TakeHit();
            }

            // Magic burst muzzle VFX
            Echoes.Painterly.BrushStrokeFx.Spawn(spawnOrigin, targetDir, 1.5f);
        }

        private void EndMagicAttack()
        {
            CurrentState = State.Recover;
            _stateTimer = 0f;
            _aimDirection = Vector3.zero;
            _attackCooldown = 1.4f; // Responsive attack cadence

            SetBellyGlow(false);

            if (_hasAnim)
            {
                _anim.SetFloat("Speed", 0f);
                _anim.SetBool("Crawling", false);
            }
        }

        private void UpdateRecover()
        {
            _stateTimer += Time.deltaTime;
            FacePlayerDirect(240f);

            // Recover briefly, then immediately resume chasing Ari!
            if (_stateTimer >= 0.55f)
            {
                CurrentState = State.Walk;
            }
        }

        private void ProceduralBob()
        {
            if (_visual == null) return;
            bool moving = CurrentState == State.Walk;
            float freq  = moving ? 6f : 2.5f;
            float amp   = moving ? 0.04f : 0.02f;
            float bob   = Mathf.Sin(Time.time * freq) * amp;
            _visual.localPosition = _visualBaseLocal + Vector3.up * bob;
            if (moving)
            {
                _visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 5f) * 4f);
            }
        }

        private void SetBellyGlow(bool active)
        {
            if (_bellyLight != null)
            {
                _bellyLight.enabled = active;
                _bellyLight.intensity = active ? 3.5f : 0f;
            }

            if (_renderers == null) return;
            foreach (var r in _renderers)
            {
                if (r != null && r.material != null)
                {
                    if (r.material.HasProperty("_EmissionColor"))
                    {
                        if (active)
                        {
                            r.material.EnableKeyword("_EMISSION");
                            r.material.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.15f) * 4.0f);
                        }
                        else
                        {
                            r.material.SetColor("_EmissionColor", Color.black);
                        }
                    }
                }
            }
        }

        public void FacePlayerDirect(float turnRate)
        {
            Transform p = GetPlayer();
            if (p == null) return;
            Vector3 toAri = p.position - transform.position;
            toAri.y = 0f;
            if (toAri.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toAri.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnRate * Time.deltaTime);
            }
        }

        public void SnapFacePlayer()
        {
            Transform p = GetPlayer();
            if (p == null) return;
            Vector3 toAri = p.position - transform.position;
            toAri.y = 0f;
            if (toAri.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toAri.normalized, Vector3.up);
            }
        }

        private void HandleDamaged(int damage, Vector3 hitPoint)
        {
            Echoes.Painterly.BrushStrokeFx.Spawn(transform.position + Vector3.up * 0.4f, Vector3.up, 1.2f);
        }

        private void HandleDied()
        {
            if (CurrentState == State.Dissolve) return;
            CurrentState = State.Dissolve;

            SetBellyGlow(false);
            if (_hasAnim) _anim.SetTrigger("Die");

            // Blue particle dissolve on death
            Echoes.Painterly.BrushStrokeFx.Spawn(transform.position + Vector3.up * 0.5f, Vector3.up, 2.4f);
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
            OnCrawlerDied?.Invoke(this);
            Destroy(gameObject, 0.25f);
        }

        public void ForceKillSilent()
        {
            CurrentState = State.Dissolve;
            SetBellyGlow(false);
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.1f, 0.4f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.5f);
            Gizmos.DrawRay(transform.position, transform.forward * 4f);
        }
    }
}
