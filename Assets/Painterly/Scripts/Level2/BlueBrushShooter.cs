using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// BlueBrushShooter - Ari's primary painterly combat ability in Level 2.
    /// Fires vibrant blue paint projectiles from Ari's brush towards the mouse cursor.
    /// When hovering over an Ink Crawler or Smudge Bat, the reticle turns vibrant ORANGE
    /// with expanded lock brackets, snapping attacks directly onto the targeted enemy.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Blue Brush Shooter")]
    public class BlueBrushShooter : MonoBehaviour
    {
        public static BlueBrushShooter Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private Level2Config config;

        public bool IsFrozen { get; set; }
        public bool CanShoot => _cooldownTimer <= 0f && !IsFrozen;
        public static event System.Action OnShotFired;
        public static event System.Action<bool> OnHitRegistered; // isHeadshot

        private Camera _mainCamera;
        private Vector2 _currentMousePos;
        private float _cooldownTimer;
        private bool _isHoveringEnemy;
        private float _hitMarkerTimer;
        private Texture2D _pixelTex;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;
            _mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            BlueSplashProjectile.OnAnySplashHit += HandleSplashHit;
        }

        private void OnDisable()
        {
            BlueSplashProjectile.OnAnySplashHit -= HandleSplashHit;
        }

        private void Update()
        {
            if (IsFrozen) return;

            if (_mainCamera == null) _mainCamera = Camera.main;

            // Track mouse cursor screen position
            if (Cursor.lockState == CursorLockMode.Locked || (AriFollowCamera.Instance != null && AriFollowCamera.Instance.IsCursorLocked))
            {
                _currentMousePos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
            else if (Mouse.current != null)
            {
                _currentMousePos = Mouse.current.position.ReadValue();
            }
            else
            {
                try { _currentMousePos = Input.mousePosition; } catch { }
            }

            // Cooldown countdown
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer -= Time.deltaTime;
            }

            // Check if cursor is hovering over an enemy (InkCrawler or SmudgeBat)
            CheckEnemyHover();

            // Shoot on 'A' Key, Gamepad 'A' Button, or Left Mouse Button
            bool firePressed = false;

            // 1. Keyboard 'A' Key
            if (Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame)
            {
                firePressed = true;
            }
            try
            {
                if (!firePressed && Input.GetKeyDown(KeyCode.A)) firePressed = true;
            }
            catch { }

            // 2. Gamepad 'A' / South Button
            if (!firePressed && Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.aButton.wasPressedThisFrame))
            {
                firePressed = true;
            }
            try
            {
                if (!firePressed && (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.Joystick1Button0)))
                {
                    firePressed = true;
                }
            }
            catch { }

            // Note: Left mouse button attack removed per user request:
            // "ari is attacking on when we click the left key on mouse but we want it attack on when we click on A button"

            if (firePressed && _cooldownTimer <= 0f)
            {
                Shoot();
            }
        }

        public void TriggerAttack()
        {
            if (_cooldownTimer <= 0f && !IsFrozen)
            {
                Shoot();
            }
        }

        private void CheckEnemyHover()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Ray ray = _mainCamera.ScreenPointToRay(_currentMousePos);
            _isHoveringEnemy = false;

            // 1. Direct raycast hit against enemy colliders
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player") && hit.collider.GetComponentInParent<AriMover>() == null)
                {
                    if (hit.collider.GetComponentInParent<InkCrawlerL2AI>() != null ||
                        hit.collider.GetComponentInParent<SmudgeBatAI>() != null ||
                        hit.collider.GetComponentInParent<HealthSystem>() != null)
                    {
                        _isHoveringEnemy = true;
                        return;
                    }
                }
            }

            // 2. Screen distance lock onto Ink Crawlers
            InkCrawlerL2AI[] crawlers = Object.FindObjectsByType<InkCrawlerL2AI>();
            foreach (var c in crawlers)
            {
                if (c == null || c.IsDead) continue;
                Vector3 sp = _mainCamera.WorldToScreenPoint(c.transform.position + Vector3.up * 0.45f);
                if (sp.z > 0f && Vector2.Distance(_currentMousePos, new Vector2(sp.x, sp.y)) < 90f)
                {
                    _isHoveringEnemy = true;
                    return;
                }
            }

            // 3. Screen distance lock onto Smudge Bats (generous 100px radius for flying targets!)
            SmudgeBatAI[] bats = Object.FindObjectsByType<SmudgeBatAI>();
            foreach (var b in bats)
            {
                if (b == null || b.IsDead) continue;
                Vector3 sp = _mainCamera.WorldToScreenPoint(b.transform.position + Vector3.up * 0.45f);
                if (sp.z > 0f && Vector2.Distance(_currentMousePos, new Vector2(sp.x, sp.y)) < 100f)
                {
                    _isHoveringEnemy = true;
                    return;
                }
            }

            // 4. Screen distance lock onto Void Brute villain (110px lock radius)
            Echoes.Painterly.Level3.VoidBrutAI[] bruts = Object.FindObjectsByType<Echoes.Painterly.Level3.VoidBrutAI>();
            foreach (var br in bruts)
            {
                if (br == null || br.IsDead) continue;
                Vector3 sp = _mainCamera.WorldToScreenPoint(br.transform.position + Vector3.up * 1.1f);
                if (sp.z > 0f && Vector2.Distance(_currentMousePos, new Vector2(sp.x, sp.y)) < 110f)
                {
                    _isHoveringEnemy = true;
                    return;
                }
            }

            // 5. Also check Level 3 Wave Spawner active enemies
            if (Echoes.Painterly.Level3.Level3WaveSpawner.Instance != null)
            {
                foreach (var enemy in Echoes.Painterly.Level3.Level3WaveSpawner.Instance.AliveEnemies)
                {
                    if (enemy == null) continue;
                    HealthSystem enemyHp = enemy.GetComponent<HealthSystem>();
                    if (enemyHp != null && enemyHp.IsDead) continue;
                    Vector3 sp = _mainCamera.WorldToScreenPoint(enemy.transform.position + Vector3.up * 0.5f);
                    if (sp.z > 0f && Vector2.Distance(_currentMousePos, new Vector2(sp.x, sp.y)) < 95f)
                    {
                        _isHoveringEnemy = true;
                        return;
                    }
                }
            }
        }

        public void Shoot()
        {
            if (config == null) config = Level2Config.Instance;
            _cooldownTimer = Mathf.Max(config != null ? config.splashCooldown : 0.55f, 0.55f);

            // Spawn projectile from chest/hand forward
            Vector3 spawnPos = transform.position + Vector3.up * 0.95f + transform.forward * 0.55f;
            Vector3 aimDir = GetAimDirection(spawnPos, out Vector3 targetWorldPoint);

            // Rotate Ari to face the mouse aim target horizontally
            Vector3 flatLook = targetWorldPoint - transform.position;
            flatLook.y = 0f;
            if (flatLook.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatLook.normalized);
            }

            // Recalculate spawn position and aim direction aligned with Ari's facing
            spawnPos = transform.position + Vector3.up * 0.95f + transform.forward * 0.55f;
            aimDir = (targetWorldPoint - spawnPos).sqrMagnitude > 0.001f ? (targetWorldPoint - spawnPos).normalized : transform.forward;

            // Play attack animation on Ari
            AriAnim.PlaySwing();

            // Attack paint color logic:
            // - Level 2 uses RED color (restored in Level 1)
            // - Level 3 uses GREEN color (restored in Level 2)
            // - Level 4 uses BLUE color (restored in Level 3)
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant();
            bool isLevel4 = activeScene.Contains("level4") || activeScene.Contains("l4");
            bool isLevel3 = activeScene.Contains("level3") || activeScene.Contains("l3");

            Color attackColor;
            string projName;
            if (isLevel4)
            {
                attackColor = new Color(0.12f, 0.62f, 1.0f, 0.98f);  // Radiant sapphire blue (unlocked in Level 3)
                projName = "BluePaintBall";
            }
            else if (isLevel3)
            {
                attackColor = new Color(0.18f, 0.96f, 0.38f, 0.98f); // Vibrant emerald green (unlocked in Level 2)
                projName = "GreenPaintBall";
            }
            else
            {
                attackColor = new Color(0.96f, 0.16f, 0.20f, 0.98f); // Vibrant crimson red (unlocked in Level 1)
                projName = "RedPaintBall";
            }

            GameObject projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projObj.name = projName;
            projObj.transform.position = spawnPos;
            projObj.transform.localScale = Vector3.one * 0.55f;

            Collider c = projObj.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer rend = projObj.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ??
                           Shader.Find("Sprites/Default") ??
                           Shader.Find("Standard");
                if (s != null)
                {
                    Material mat = new Material(s);
                    mat.color = attackColor;
                    rend.material = mat;
                }
            }

            BlueSplashProjectile proj = projObj.AddComponent<BlueSplashProjectile>();
            float speed = config != null ? config.splashSpeed : 18f;
            float range = config != null ? config.splashRange : 18f;
            int damage = config != null ? config.splashDamage : 10;
            proj.Initialize(aimDir, speed, range, damage, targetWorldPoint);

            OnShotFired?.Invoke();
        }

        private Vector3 GetAimDirection(Vector3 origin, out Vector3 targetWorldPoint)
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                targetWorldPoint = origin + transform.forward * 14f;
                return transform.forward;
            }

            Ray ray = _mainCamera.ScreenPointToRay(_currentMousePos);
            Vector3 targetPoint = Vector3.zero;
            bool found = false;

            // 1. Raycast direct hit against world geometry or enemies
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
                found = true;
            }

            // 2. Intelligent enemy snap: if hovering near an InkCrawler or SmudgeBat, lock directly onto its center
            Transform bestEnemy = null;
            float closestDist = 90f; // Screen pixels tolerance

            InkCrawlerL2AI[] crawlers = Object.FindObjectsByType<InkCrawlerL2AI>();
            foreach (var crawler in crawlers)
            {
                if (crawler == null || crawler.IsDead) continue;
                Vector3 enemyCenter = crawler.transform.position + Vector3.up * 0.45f;
                Vector3 screenPos = _mainCamera.WorldToScreenPoint(enemyCenter);
                if (screenPos.z > 0f)
                {
                    float dist = Vector2.Distance(_currentMousePos, new Vector2(screenPos.x, screenPos.y));
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        bestEnemy = crawler.transform;
                    }
                }
            }

            SmudgeBatAI[] bats = Object.FindObjectsByType<SmudgeBatAI>();
            foreach (var bat in bats)
            {
                if (bat == null || bat.IsDead) continue;
                Vector3 enemyCenter = bat.transform.position + Vector3.up * 0.5f;
                Vector3 screenPos = _mainCamera.WorldToScreenPoint(enemyCenter);
                if (screenPos.z > 0f)
                {
                    float dist = Vector2.Distance(_currentMousePos, new Vector2(screenPos.x, screenPos.y));
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        bestEnemy = bat.transform;
                    }
                }
            }

            Echoes.Painterly.Level3.VoidBrutAI[] brutsTarget = Object.FindObjectsByType<Echoes.Painterly.Level3.VoidBrutAI>();
            foreach (var brut in brutsTarget)
            {
                if (brut == null || brut.IsDead) continue;
                Vector3 enemyCenter = brut.transform.position + Vector3.up * 1.1f;
                Vector3 screenPos = _mainCamera.WorldToScreenPoint(enemyCenter);
                if (screenPos.z > 0f)
                {
                    float dist = Vector2.Distance(_currentMousePos, new Vector2(screenPos.x, screenPos.y));
                    if (dist < closestDist + 15f)
                    {
                        closestDist = dist;
                        bestEnemy = brut.transform;
                    }
                }
            }

            if (bestEnemy == null && Echoes.Painterly.Level3.Level3WaveSpawner.Instance != null)
            {
                foreach (var enemy in Echoes.Painterly.Level3.Level3WaveSpawner.Instance.AliveEnemies)
                {
                    if (enemy == null) continue;
                    HealthSystem enemyHp = enemy.GetComponent<HealthSystem>();
                    if (enemyHp != null && enemyHp.IsDead) continue;
                    Vector3 enemyCenter = enemy.transform.position + Vector3.up * 0.5f;
                    Vector3 screenPos = _mainCamera.WorldToScreenPoint(enemyCenter);
                    if (screenPos.z > 0f)
                    {
                        float dist = Vector2.Distance(_currentMousePos, new Vector2(screenPos.x, screenPos.y));
                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            bestEnemy = enemy.transform;
                        }
                    }
                }
            }

            if (bestEnemy != null)
            {
                float aimHeight = bestEnemy.GetComponent<Echoes.Painterly.Level3.VoidBrutAI>() != null ? 2.6f : 0.45f;
                targetPoint = bestEnemy.position + Vector3.up * aimHeight;
                found = true;
            }

            // 3. Fallback: project onto ground plane at Ari's feet
            if (!found)
            {
                Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
                if (groundPlane.Raycast(ray, out float enter))
                {
                    targetPoint = ray.GetPoint(enter);
                }
                else
                {
                    targetPoint = ray.origin + ray.direction * 14f;
                }
            }

            targetWorldPoint = targetPoint;
            Vector3 toTarget = (targetPoint - origin);
            return toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : transform.forward;
        }

        private void HandleSplashHit(Vector3 point, bool isEnemy)
        {
            if (isEnemy)
            {
                _hitMarkerTimer = 0.25f;
                OnHitRegistered?.Invoke(false);
            }
        }

        private void OnGUI()
        {
            if (IsFrozen) return;

            DrawMouseReticle();
        }

        private void DrawMouseReticle()
        {
            if (_pixelTex == null)
            {
                _pixelTex = new Texture2D(1, 1);
                _pixelTex.SetPixel(0, 0, Color.white);
                _pixelTex.Apply();
            }

            // Screen space mouse coordinates (invert Y for GUI)
            float mx = _currentMousePos.x;
            float my = Screen.height - _currentMousePos.y;

            Color prev = GUI.color;

            // Reticle color: Vibrant ORANGE when locked onto an enemy; idle color matches level pigment (Green in L3, Red in L2)
            string scName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant();
            bool isL3 = scName.Contains("level3") || scName.Contains("l3");
            Color idleAimColor = isL3 ? new Color(0.20f, 0.95f, 0.45f, 0.88f) : new Color(0.96f, 0.22f, 0.25f, 0.88f);

            Color reticleColor = _isHoveringEnemy
                ? new Color(1.0f, 0.42f, 0.10f, 0.98f) // Vibrant Orange Lock!
                : idleAimColor;                         // Unlocked pigment aim!

            // Center target dot
            GUI.color = reticleColor;
            float dotSize = _isHoveringEnemy ? 6f : 4f;
            GUI.DrawTexture(new Rect(mx - dotSize * 0.5f, my - dotSize * 0.5f, dotSize, dotSize), _pixelTex);

            // Crosshair brackets (expand and thicken when locked on enemy)
            float gap = _isHoveringEnemy ? 10f : 7f;
            float length = _isHoveringEnemy ? 14f : 9f;
            float thickness = _isHoveringEnemy ? 2.5f : 2f;

            GUI.color = reticleColor;
            // Left bracket
            GUI.DrawTexture(new Rect(mx - gap - length, my - thickness * 0.5f, length, thickness), _pixelTex);
            // Right bracket
            GUI.DrawTexture(new Rect(mx + gap, my - thickness * 0.5f, length, thickness), _pixelTex);
            // Top bracket
            GUI.DrawTexture(new Rect(mx - thickness * 0.5f, my - gap - length, thickness, length), _pixelTex);
            // Bottom bracket
            GUI.DrawTexture(new Rect(mx - thickness * 0.5f, my + gap, thickness, length), _pixelTex);

            // Extra Lock Corner Brackets when locked onto an enemy
            if (_isHoveringEnemy)
            {
                float corner = 18f;
                float cornerLen = 6f;
                // Top-Left corner
                GUI.DrawTexture(new Rect(mx - corner, my - corner, cornerLen, 2f), _pixelTex);
                GUI.DrawTexture(new Rect(mx - corner, my - corner, 2f, cornerLen), _pixelTex);
                // Top-Right corner
                GUI.DrawTexture(new Rect(mx + corner - cornerLen, my - corner, cornerLen, 2f), _pixelTex);
                GUI.DrawTexture(new Rect(mx + corner - 2f, my - corner, 2f, cornerLen), _pixelTex);
                // Bottom-Left corner
                GUI.DrawTexture(new Rect(mx - corner, my + corner - 2f, cornerLen, 2f), _pixelTex);
                GUI.DrawTexture(new Rect(mx - corner, my + corner - cornerLen, 2f, cornerLen), _pixelTex);
                // Bottom-Right corner
                GUI.DrawTexture(new Rect(mx + corner - cornerLen, my + corner - 2f, cornerLen, 2f), _pixelTex);
                GUI.DrawTexture(new Rect(mx + corner - 2f, my + corner - cornerLen, 2f, cornerLen), _pixelTex);
            }

            // Hit Marker (Red 'X' on cursor when blue paint connects with enemy)
            if (_hitMarkerTimer > 0f)
            {
                GUI.color = new Color(1f, 0.2f, 0.2f, 0.98f);
                float xSize = 9f;
                GUI.DrawTexture(new Rect(mx - xSize, my - xSize, 4f, 4f), _pixelTex);
                GUI.DrawTexture(new Rect(mx + xSize - 4f, my - xSize, 4f, 4f), _pixelTex);
                GUI.DrawTexture(new Rect(mx - xSize, my + xSize - 4f, 4f, 4f), _pixelTex);
                GUI.DrawTexture(new Rect(mx + xSize - 4f, my + xSize - 4f, 4f, 4f), _pixelTex);
            }

            GUI.color = prev;
        }
    }
}
