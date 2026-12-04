using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Level3
{
    /// <summary>
    /// Void Brut AI - Strongest villain mini-boss in Level 3.
    /// Characteristics:
    /// - Imposing heavy brute with 80 HP (takes 8 hits to defeat, strongest amongst all enemies).
    /// - Steady menacing march towards Ari using void_brut_walking animation.
    /// - Attack Pattern:
    ///   1. Simple single hit: Decreases 20% of Ari's health (20 damage), executes 360-degree ink spin
    ///      attack (void_brut_standing_360_attack) and fires radial dark ink bursts.
    ///   2. Big attack: Triggered after every TWO simple attacks. Decreases 30% of Ari's health (30 damage),
    ///      executes magic cast animation (void_brut_standing_magic_attack) and hurls a massive corrupted rock projectile.
    /// - Guarantees proper BaseColor and Normal textures on all visual renderers.
    /// </summary>
    [AddComponentMenu("Echoes/Level 3/Void Brut AI")]
    [RequireComponent(typeof(HealthSystem))]
    public class VoidBrutAI : MonoBehaviour
    {
        public enum State { Walk, AimingSimple, Attack360, AimingBig, MagicRockAttack, Recover, Dissolve }

        [Header("Combat Configuration")]
        [SerializeField] private int maxHealth = 50;
        [SerializeField] private int hitsToDie = 5; // Exactly 5 hits from Ari to defeat Void Brut!
        [SerializeField] private float walkSpeed = 2.8f;
        [SerializeField] private float simpleAttackRange = 5.2f; // Long reach of giant Hulk arms
        [SerializeField] private float rockAttackRange = 25.0f;
        [SerializeField] private float simpleAimDuration = 0.45f;
        [SerializeField] private float rockAimDuration = 0.75f;
        [SerializeField] private float recoverDuration = 0.55f;

        [Header("Damage Settings")]
        [SerializeField] private int simpleDamage = 20; // 20% of Ari's health
        [SerializeField] private int rockDamage = 30;   // 30% of Ari's health

        public State CurrentState { get; private set; } = State.Walk;
        public bool IsDead => CurrentState == State.Dissolve;

        private HealthSystem _health;
        private Transform _player;
        private Animator _anim;
        private Renderer[] _renderers;
        private Transform _visual;
        private float _stateTimer;
        private float _attackCooldown;
        private int _consecutiveSimpleAttacks = 0;
        private int _hitsReceived = 0;
        private bool _attackExecuted;
        private Quaternion _spinStartRot;
        private GameObject _previewRock;

        private void Awake()
        {
            _health = GetComponent<HealthSystem>();
            if (_health != null)
            {
                _health.SetMaxHealth(maxHealth);
                _health.OnDamaged += HandleDamaged;
                _health.OnDied    += HandleDied;
            }

            // Ensure Character Visual is attached & scaled to 3x Hulk boss
            EnsureVisualInstance();

            _renderers = GetComponentsInChildren<Renderer>(true);
            _anim      = GetComponentInChildren<Animator>();
            if (_anim == null) _anim = gameObject.AddComponent<Animator>();

            if (_anim != null)
            {
                _anim.applyRootMotion = false;
                if (_anim.runtimeAnimatorController == null)
                {
                    var ctrl = Resources.Load<RuntimeAnimatorController>("VoidBrutController");
                    if (ctrl != null) _anim.runtimeAnimatorController = ctrl;
                }

                // Assign avatar from visual if available
                if (_anim.avatar == null && _visual != null)
                {
                    var visAnim = _visual.GetComponent<Animator>();
                    if (visAnim != null && visAnim.avatar != null)
                    {
                        _anim.avatar = visAnim.avatar;
                    }
                }
            }

            // Ensure collider for hit detection matching 3x Hulk size
            var cap = GetComponent<CapsuleCollider>();
            if (cap == null) cap = gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 3.0f, 0f);
            cap.radius = 1.8f;
            cap.height = 6.0f;

            EnsureMaterialsAndTextures();
        }

        private void EnsureVisualInstance()
        {
            Transform vis = transform.Find("Visual");
            if (vis == null && transform.childCount > 0) vis = transform.GetChild(0);

            // Check if existing visual has the proper Mixamo skeleton to animate
            bool hasValidRig = false;
            if (vis != null)
            {
                foreach (Transform t in vis.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Contains("mixamorig")) { hasValidRig = true; break; }
                }

                if (!hasValidRig)
                {
                    Debug.Log("[Echoes] VoidBrut detected non-mixamo visual. Replacing with animated Mixamo rig...");
                    Destroy(vis.gameObject);
                    vis = null;
                }
            }

            if (vis != null)
            {
                vis.localScale = new Vector3(3.0f, 3.0f, 3.0f);
            }
            else
            {
                // Instantiate 3D FBX character model with Mixamo skeleton
                GameObject charPrefab = Resources.Load<GameObject>("void_brut_walking") ??
                                        Resources.Load<GameObject>("void_brut_character");
                if (charPrefab != null)
                {
                    GameObject go = Instantiate(charPrefab, transform);
                    go.name = "Visual";
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = new Vector3(3.0f, 3.0f, 3.0f);
                    vis = go.transform;
                }
                else
                {
                    // Fallback visual capsule if FBX is still importing
                    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.name = "Visual";
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(3.0f, 3.0f, 3.0f);
                    Collider c = go.GetComponent<Collider>();
                    if (c != null) Destroy(c);
                    vis = go.transform;
                }
            }
            _visual = vis;
        }

        private void Start()
        {
            GetPlayer();
            CurrentState = State.Walk;
            _attackCooldown = 0.5f;
            EnsureMaterialsAndTextures();
        }

        public void EnsureMaterialsAndTextures()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }

            if (_renderers != null && _renderers.Length > 0)
            {
                Material brutMat = Resources.Load<Material>("VoidBrut_Mat") ??
                                   Resources.Load<Material>("Painterly/Materials/VoidBrut_Mat");

                Texture2D baseCol = Resources.Load<Texture2D>("VoidBrut_BaseColor");
                Texture2D normMap = Resources.Load<Texture2D>("VoidBrut_Normal");

                if (brutMat == null)
                {
                    Shader s = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    brutMat = new Material(s);
                    brutMat.name = "VoidBrut_Mat";
                }

                if (baseCol != null)
                {
                    if (brutMat.HasProperty("_BaseMap")) brutMat.SetTexture("_BaseMap", baseCol);
                    if (brutMat.HasProperty("_MainTex")) brutMat.SetTexture("_MainTex", baseCol);
                }
                if (normMap != null)
                {
                    if (brutMat.HasProperty("_BumpMap")) brutMat.SetTexture("_BumpMap", normMap);
                    brutMat.EnableKeyword("_NORMALMAP");
                }
                if (brutMat.HasProperty("_ColorRestore")) brutMat.SetFloat("_ColorRestore", 1.0f);
                if (brutMat.HasProperty("_RestoreBoost")) brutMat.SetFloat("_RestoreBoost", 1.0f);
                if (brutMat.HasProperty("_BaseColor")) brutMat.SetColor("_BaseColor", Color.white);
                if (brutMat.HasProperty("_Smoothness")) brutMat.SetFloat("_Smoothness", 0.35f);
                if (brutMat.HasProperty("_Metallic")) brutMat.SetFloat("_Metallic", 0.05f);

                foreach (var r in _renderers)
                {
                    if (r != null && brutMat != null)
                    {
                        if (r.sharedMaterial == null || r.sharedMaterial.name.Contains("Default") || r.sharedMaterial.name.Contains("Lit"))
                        {
                            r.material = brutMat;
                        }
                    }
                }
            }
        }

        private Transform GetPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.FindWithTag("Player") ?? GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
            return _player;
        }

        private void Update()
        {
            if (IsDead) return;

            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

            Transform p = GetPlayer();
            if (p == null) return;

            float distToAri = Vector3.Distance(transform.position, p.position);

            switch (CurrentState)
            {
                case State.Walk:
                    UpdateWalk(distToAri);
                    break;
                case State.AimingSimple:
                    UpdateAimingSimple();
                    break;
                case State.Attack360:
                    UpdateAttack360();
                    break;
                case State.AimingBig:
                    UpdateAimingBig();
                    break;
                case State.MagicRockAttack:
                    UpdateMagicRockAttack();
                    break;
                case State.Recover:
                    UpdateRecover();
                    break;
            }
        }

        private void UpdateWalk(float distToAri)
        {
            FacePlayer(180f);

            // Determine if in range for attack
            if (_attackCooldown <= 0f)
            {
                // After 2 simple attacks: Big Magic Attack is FORCED!
                if (_consecutiveSimpleAttacks >= 2)
                {
                    if (distToAri <= rockAttackRange)
                    {
                        EnterAimingBig();
                        return;
                    }
                }
                else
                {
                    // Simple 360 ink attack triggers when in melee reach
                    if (distToAri <= simpleAttackRange)
                    {
                        EnterAimingSimple();
                        return;
                    }
                }
            }

            // Menacing advance directly towards Ari's front
            Transform p = GetPlayer();
            if (p != null)
            {
                Vector3 toAri = (p.position - transform.position);
                toAri.y = 0f;
                float currentDist = toAri.magnitude;

                // Stop right in front of Ari for melee attack
                if (currentDist > (simpleAttackRange * 0.75f))
                {
                    Vector3 moveDir = toAri.normalized;
                    AdvanceTowards(moveDir, walkSpeed, Time.deltaTime);
                    if (_anim != null) _anim.SetFloat("Speed", 1.0f);
                }
                else
                {
                    if (_anim != null) _anim.SetFloat("Speed", 0f);
                }
            }
        }

        private void AdvanceTowards(Vector3 moveDir, float speed, float dt)
        {
            float step = speed * dt;
            if (step <= 0.0001f || moveDir.sqrMagnitude <= 0.0001f) return;

            // Check obstacle at waist height (y = 2.0f) using Raycast, completely avoiding ground plane
            Vector3 rayStart = transform.position + Vector3.up * 2.0f;
            if (Physics.Raycast(rayStart, moveDir, out RaycastHit obsHit, 1.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!obsHit.collider.CompareTag("Player") &&
                    !obsHit.collider.name.Contains("Ari") &&
                    obsHit.collider.gameObject != gameObject &&
                    !obsHit.collider.transform.IsChildOf(transform))
                {
                    Vector3 normal = obsHit.normal;
                    normal.y = 0f;
                    if (normal.sqrMagnitude > 0.01f)
                    {
                        Vector3 slide = Vector3.ProjectOnPlane(moveDir, normal.normalized);
                        slide.y = 0f;
                        if (slide.sqrMagnitude > 0.01f)
                        {
                            moveDir = slide.normalized;
                        }
                    }
                }
            }

            // Advance forward
            transform.position += moveDir * step;

            // Keep Void Brut firmly grounded on island terrain
            if (Physics.Raycast(transform.position + Vector3.up * 2.5f, Vector3.down, out RaycastHit groundHit, 6.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (groundHit.collider.gameObject != gameObject && !groundHit.collider.transform.IsChildOf(transform))
                {
                    Vector3 pos = transform.position;
                    pos.y = groundHit.point.y;
                    transform.position = pos;
                }
            }
        }

        #region Simple 360 Ink Attack (20% Damage)
        private void EnterAimingSimple()
        {
            CurrentState = State.AimingSimple;
            _stateTimer = 0f;
            SnapFacePlayer();
            if (_anim != null) _anim.SetFloat("Speed", 0f);
        }

        private void UpdateAimingSimple()
        {
            _stateTimer += Time.deltaTime;
            FacePlayer(360f);

            if (_stateTimer >= simpleAimDuration)
            {
                ExecuteSimpleAttack();
            }
        }

        private void ExecuteSimpleAttack()
        {
            CurrentState = State.Attack360;
            _stateTimer = 0f;
            _attackExecuted = false;

            SnapFacePlayer();

            if (_anim != null)
            {
                _anim.ResetTrigger("Attack360");
                _anim.SetTrigger("Attack360");
            }
        }

        private void UpdateAttack360()
        {
            _stateTimer += Time.deltaTime;

            // Trigger ink sweep strike at peak of 360 spin animation (~0.75s)
            if (!_attackExecuted && _stateTimer >= 0.75f)
            {
                _attackExecuted = true;
                Perform360InkSweep();
            }

            if (_stateTimer >= 2.2f)
            {
                _consecutiveSimpleAttacks++;
                Debug.Log($"[Echoes] VoidBrut completed simple 360 ink attack #{_consecutiveSimpleAttacks} (Ari damaged 20% HP)");
                EnterRecover();
            }
        }

        private void Perform360InkSweep()
        {
            Transform p = GetPlayer();

            // Spawn dark corrupted ink burst on the ground
            SpawnGroundInkEffect(transform.position + transform.forward * 2.0f);

            // Launch dark glossy ink ball straight at Ari (20% HP = 20 damage)
            Vector3 inkOrigin = transform.position + Vector3.up * 2.6f + transform.forward * 1.5f;
            Vector3 toAri = p != null ? ((p.position + Vector3.up * 0.9f) - inkOrigin).normalized : transform.forward;
            InkSplashProjectile.Spawn(inkOrigin, toAri, speed: 13f, range: 25f, damage: simpleDamage, scale: 1.15f);

            // Play epic dragon roar attack sound (Highest Priority 3)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.VoidBrut);

            // Melee check within Hulk reach (5.2m)
            if (p != null)
            {
                float dist = Vector3.Distance(transform.position, p.position);
                if (dist <= 5.2f)
                {
                    var hs = p.GetComponent<HealthSystem>();
                    if (hs != null)
                    {
                        hs.TakeDamage(simpleDamage, p.position + Vector3.up * 0.9f);
                    }
                    var mover = p.GetComponent<AriMover>();
                    if (mover != null)
                    {
                        Vector3 pushDir = (p.position - transform.position).normalized;
                        pushDir.y = 0.35f;
                        mover.TryPush(pushDir * 7.0f);
                    }
                    var l1Health = p.GetComponent<AriHealth>() ?? Object.FindAnyObjectByType<AriHealth>();
                    if (l1Health != null) l1Health.TakeHit();

                    Debug.Log($"[Echoes] VoidBrut 360 Ink Attack directly struck Ari for {simpleDamage} damage (20% HP)!");
                }
            }
        }

        private void SpawnGroundInkEffect(Vector3 pos)
        {
            GameObject markPrefab = Resources.Load<GameObject>("BrushMark");
            if (markPrefab != null)
            {
                Vector3 p = pos;
                p.y = 0.05f;
                GameObject mark = Instantiate(markPrefab, p, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
                mark.transform.localScale = new Vector3(3.5f, 3.5f, 1f);
                var ren = mark.GetComponent<Renderer>();
                if (ren != null) ren.material.color = new Color(0.12f, 0.08f, 0.18f, 0.95f);
                Destroy(mark, 10f);
            }
        }
        #endregion

        #region Big Magic Attack (30% Damage, after 2 Simple Attacks)
        private void EnterAimingBig()
        {
            CurrentState = State.AimingBig;
            _stateTimer = 0f;
            SnapFacePlayer();
            if (_anim != null) _anim.SetFloat("Speed", 0f);
        }

        private void UpdateAimingBig()
        {
            _stateTimer += Time.deltaTime;
            FacePlayer(360f);

            if (_stateTimer >= rockAimDuration)
            {
                ExecuteBigRockAttack();
            }
        }

        private void ExecuteBigRockAttack()
        {
            CurrentState = State.MagicRockAttack;
            _stateTimer = 0f;
            _attackExecuted = false;

            SnapFacePlayer();

            if (_anim != null)
            {
                _anim.ResetTrigger("MagicAttack");
                _anim.SetTrigger("MagicAttack");
            }
        }

        private void UpdateMagicRockAttack()
        {
            _stateTimer += Time.deltaTime;

            // Launch heavy ink projectile at ~1.25s into magic attack animation (forward thrust release)
            if (!_attackExecuted && _stateTimer >= 1.25f)
            {
                _attackExecuted = true;
                LaunchHeavyInkAttack();
            }

            FacePlayer(120f);

            if (_stateTimer >= 2.6f)
            {
                _consecutiveSimpleAttacks = 0; // Reset counter after big attack!
                Debug.Log($"[Echoes] VoidBrut completed Big Ink Attack! Ari damaged 30% HP on hit. Simple attack count reset to 0.");
                EnterRecover();
            }
        }

        private void LaunchHeavyInkAttack()
        {
            Transform p = GetPlayer();
            Vector3 origin = transform.position + Vector3.up * 3.5f + transform.forward * 2.0f;
            Vector3 aimPoint = p != null ? (p.position + Vector3.up * 0.9f) : (origin + transform.forward * 10f);
            Vector3 dir = (aimPoint - origin).normalized;

            // Same ink ball as ink crawler, but massive heavy size (scale: 2.2f) dealing 30% HP damage (30 damage)!
            InkSplashProjectile.Spawn(origin, dir, speed: 16f, range: 35f, damage: rockDamage, scale: 2.2f);
            
            // Play epic dragon roar attack sound (Highest Priority 3)
            CombatAudioManager.PlayEnemyAttackSound(CombatAudioManager.EnemyPowerLevel.VoidBrut);
            Debug.Log($"[Echoes] VoidBrut hurled massive dark ink ball at Ari (30% HP damage on hit)!");
        }
        #endregion

        private void EnterRecover()
        {
            CurrentState = State.Recover;
            _stateTimer = 0f;
            _attackCooldown = 0.8f;
            if (_anim != null) _anim.SetFloat("Speed", 0f);
        }

        private void UpdateRecover()
        {
            _stateTimer += Time.deltaTime;
            FacePlayer(90f);
            if (_stateTimer >= recoverDuration)
            {
                CurrentState = State.Walk;
            }
        }

        private void FacePlayer(float turnSpeed)
        {
            Transform p = GetPlayer();
            if (p == null) return;
            Vector3 dir = (p.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
        }

        private void SnapFacePlayer()
        {
            Transform p = GetPlayer();
            if (p == null) return;
            Vector3 dir = (p.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
        }

        private void HandleDamaged(int damage, Vector3 hitPoint)
        {
            if (IsDead) return;

            _hitsReceived++;
            Debug.Log($"[Echoes] VoidBrut hit by Ari: {_hitsReceived}/{hitsToDie}");

            StartCoroutine(FlashDamageRoutine());

            if (_hitsReceived >= hitsToDie)
            {
                Debug.Log($"[Echoes] VoidBrut received {hitsToDie} hits from Ari! Triggering death sequence.");
                if (_health != null && !_health.IsDead)
                {
                    _health.TakeDamage(_health.CurrentHealth, hitPoint);
                }
                else
                {
                    HandleDied();
                }
            }
        }

        private IEnumerator FlashDamageRoutine()
        {
            if (_renderers != null)
            {
                foreach (var r in _renderers)
                {
                    if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                    {
                        r.material.SetColor("_BaseColor", new Color(1.0f, 0.25f, 0.25f));
                    }
                }
            }

            yield return new WaitForSeconds(0.12f);

            if (_renderers != null)
            {
                foreach (var r in _renderers)
                {
                    if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                    {
                        r.material.SetColor("_BaseColor", Color.white);
                    }
                }
            }
        }

        private void HandleDied()
        {
            if (CurrentState == State.Dissolve) return;
            CurrentState = State.Dissolve;

            // Trigger death animation
            if (_anim != null)
            {
                _anim.ResetTrigger("Die");
                _anim.SetTrigger("Die");
            }

            StartCoroutine(DissolveAndDestroyRoutine());
        }

        private IEnumerator DissolveAndDestroyRoutine()
        {
            // Immediately disable collider so no further hits register
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;

            // Allow the death animation to play through completely (Mixamo death clip duration ~2.6 seconds)
            yield return new WaitForSeconds(2.6f);

            // Dissolve into dark void mist over 1.2s
            float elapsed = 0f;
            float duration = 1.2f;
            Vector3 startScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
