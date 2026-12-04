using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Wave Spawner")]
    public class Level3WaveSpawner : MonoBehaviour
    {
        public static Level3WaveSpawner Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private Level3Config config;

        [Header("Prefabs")]
        [SerializeField] private GameObject crawlerPrefab;
        [SerializeField] private GameObject batPrefab;
        [SerializeField] private GameObject voidBrutPrefab;

        [Header("Terminal & Spawn Points")]
        [SerializeField] private Transform terminalTransform;
        [SerializeField] private Transform ariRespawnPoint;

        private readonly List<GameObject> _aliveEnemies = new List<GameObject>();
        private Coroutine _waveCoroutine;
        private Transform _ariTransform;
        private HealthSystem _ariHealth;
        private bool _isSpawning;
        private bool _isRespawning;
        private bool _showDefeatModal;
        private float _youLostAlpha;

        private GUIStyle _lostTitleStyle;
        private GUIStyle _lostSubStyle;
        private GUIStyle _btnStyle;

        private int _currentWaveNumber = 0;
        private float _waveCooldownTimer = 0f;
        private bool _isWaitingForNextWave = false;

        public List<GameObject> AliveEnemies => _aliveEnemies;
        public int AliveCount
        {
            get
            {
                _aliveEnemies.RemoveAll(e => !IsEnemyAlive(e));
                return _aliveEnemies.Count;
            }
        }
        public float NextWaveCooldown => _waveCooldownTimer;
        public bool IsWaitingForNextWave => _isWaitingForNextWave;
        public int CurrentWaveNumber => _currentWaveNumber;
        public Level3Config Config => config != null ? config : Level3Config.Instance;

        private bool IsEnemyAlive(GameObject enemy)
        {
            if (enemy == null) return false;
            var hp = enemy.GetComponent<HealthSystem>();
            if (hp != null && hp.IsDead) return false;
            var crawler = enemy.GetComponent<InkCrawlerL2AI>();
            if (crawler != null && crawler.IsDead) return false;
            var bat = enemy.GetComponent<SmudgeBatAI>();
            if (bat != null && bat.IsDead) return false;
            var brut = enemy.GetComponent<VoidBrutAI>();
            if (brut != null && brut.IsDead) return false;
            return true;
        }

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level3Config.Instance;
            LoadDefaultPrefabs();
        }

        private void Start()
        {
            FindAri();
            if (terminalTransform == null)
            {
                var term = FindAnyObjectByType<TerminalInteractable>();
                if (term != null) terminalTransform = term.transform;
            }
            LoadDefaultPrefabs();

            // Start wave loop immediately on level start!
            StartSpawning();
        }

        private void LoadDefaultPrefabs()
        {
            if (crawlerPrefab == null)
            {
                crawlerPrefab = Resources.Load<GameObject>("InkCrawlerL2");
            }
            if (batPrefab == null)
            {
                batPrefab = Resources.Load<GameObject>("SmudgeBatL2");
            }
            if (voidBrutPrefab == null)
            {
                voidBrutPrefab = Resources.Load<GameObject>("VoidBrut");
            }
        }

        private void FindAri()
        {
            GameObject ari = GameObject.Find("Ari") ?? GameObject.FindWithTag("Player");
            if (ari != null)
            {
                _ariTransform = ari.transform;
                _ariHealth = ari.GetComponent<HealthSystem>();
                if (_ariHealth != null)
                {
                    _ariHealth.OnDied -= HandleAriDied;
                    _ariHealth.OnDied += HandleAriDied;
                }
            }
        }

        public void StartSpawning()
        {
            if (_isSpawning) return;
            _isSpawning = true;
            _waveCoroutine = StartCoroutine(WaveSpawnLoop());
        }

        public void StopSpawning()
        {
            _isSpawning = false;
            _isWaitingForNextWave = false;
            _waveCooldownTimer = 0f;
            if (_waveCoroutine != null)
            {
                StopCoroutine(_waveCoroutine);
                _waveCoroutine = null;
            }
        }

        private IEnumerator WaveSpawnLoop()
        {
            yield return new WaitForSeconds(1.0f);

            while (_isSpawning)
            {
                _currentWaveNumber++;
                _isWaitingForNextWave = false;
                _waveCooldownTimer = 0f;
                int enemiesToSpawn = Config.enemiesPerWave;

                Debug.Log($"[Echoes] === Starting Wave {_currentWaveNumber}! Spawning {enemiesToSpawn} enemies (including Void Brut)... ===");

                // Spawn enemies 1-by-1 with stagger
                for (int i = 0; i < enemiesToSpawn; i++)
                {
                    _aliveEnemies.RemoveAll(e => !IsEnemyAlive(e));

                    if (_aliveEnemies.Count < Config.maxAliveEnemies)
                    {
                        // In every wave:
                        // Slot 0: Void Brut (if not already alive on field; otherwise Smudge Bat)
                        // Slot 1: Smudge Bat (guaranteed aerial flying threat!)
                        // Slot 2: Ink Crawler (ground swarm threat!)
                        // Slot 3+: Alternates between Bat and Crawler
                        if (i == 0)
                        {
                            bool brutAlreadyAlive = _aliveEnemies.Exists(e => e != null && e.GetComponent<VoidBrutAI>() != null && !e.GetComponent<VoidBrutAI>().IsDead);
                            if (!brutAlreadyAlive && voidBrutPrefab != null)
                            {
                                SpawnSingleEnemy(EnemyType.VoidBrut);
                            }
                            else
                            {
                                SpawnSingleEnemy(EnemyType.Bat);
                            }
                        }
                        else if (i == 1)
                        {
                            SpawnSingleEnemy(EnemyType.Bat);
                        }
                        else if (i == 2)
                        {
                            SpawnSingleEnemy(EnemyType.Crawler);
                        }
                        else
                        {
                            bool spawnBat = (i % 2 == 1);
                            SpawnSingleEnemy(spawnBat ? EnemyType.Bat : EnemyType.Crawler);
                        }
                    }

                    yield return new WaitForSeconds(Config.enemyStaggerDelay);
                }

                // 1. Wait until ALL enemies from this specific wave are defeated!
                while (_isSpawning)
                {
                    _aliveEnemies.RemoveAll(e => !IsEnemyAlive(e));
                    if (_aliveEnemies.Count == 0)
                    {
                        break; // All enemies defeated!
                    }
                    yield return new WaitForSeconds(0.25f);
                }

                if (!_isSpawning) break;

                // 2. All enemies defeated! Wait exactly 30 seconds before spawning next wave
                _isWaitingForNextWave = true;
                _waveCooldownTimer = Config.waveInterval; // 30 seconds
                Debug.Log($"[Echoes] === Wave {_currentWaveNumber} DEFEATED! Next wave begins in {_waveCooldownTimer:F0} seconds. ===");

                while (_waveCooldownTimer > 0f && _isSpawning)
                {
                    _waveCooldownTimer -= Time.deltaTime;
                    yield return null;
                }

                _isWaitingForNextWave = false;
                _waveCooldownTimer = 0f;
            }
        }

        public enum EnemyType { Crawler, Bat, VoidBrut }

        public void SpawnSingleEnemy(EnemyType type)
        {
            GameObject prefab;
            string enemyName;
            bool isFlying = false;

            switch (type)
            {
                case EnemyType.VoidBrut:
                    prefab = voidBrutPrefab != null ? voidBrutPrefab : crawlerPrefab;
                    enemyName = "VoidBrut_Wave";
                    break;
                case EnemyType.Bat:
                    prefab = batPrefab;
                    enemyName = "SmudgeBat_Wave";
                    isFlying = true;
                    break;
                case EnemyType.Crawler:
                default:
                    prefab = crawlerPrefab;
                    enemyName = "InkCrawler_Wave";
                    break;
            }

            if (prefab == null) return;

            Vector3 center = terminalTransform != null ? terminalTransform.position : transform.position;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float radius = Random.Range(7.0f, 10.5f);
            float groundY = 0.65f;
            Vector3 spawnPos = center + new Vector3(Mathf.Cos(angle) * radius, isFlying ? 3.8f : groundY, Mathf.Sin(angle) * radius);

            GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
            enemy.name = enemyName;

            // Track death to auto-remove from alive list
            HealthSystem hp = enemy.GetComponent<HealthSystem>();
            if (hp != null)
            {
                hp.OnDied += () =>
                {
                    _aliveEnemies.Remove(enemy);
                };
            }

            _aliveEnemies.Add(enemy);
            Debug.Log($"[Echoes] Spawned {enemyName} at {spawnPos}. Active enemies: {_aliveEnemies.Count}");
        }

        public void DissolveAllEnemies()
        {
            StopSpawning();

            for (int i = 0; i < _aliveEnemies.Count; i++)
            {
                GameObject enemy = _aliveEnemies[i];
                if (enemy != null)
                {
                    StartCoroutine(DissolveEnemyRoutine(enemy));
                }
            }
            _aliveEnemies.Clear();
        }

        private IEnumerator DissolveEnemyRoutine(GameObject enemy)
        {
            if (enemy == null) yield break;

            // Disable enemy colliders and AI
            foreach (var col in enemy.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (var ai in enemy.GetComponentsInChildren<MonoBehaviour>())
            {
                if (ai != null && ai != this) ai.enabled = false;
            }

            // Shrink and fade
            float elapsed = 0f;
            float dur = 1.0f;
            Vector3 startScale = enemy.transform.localScale;

            while (elapsed < dur)
            {
                if (enemy == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                enemy.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            Destroy(enemy);
        }

        private void HandleAriDied()
        {
            _showDefeatModal = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Clear active enemies
            for (int i = 0; i < _aliveEnemies.Count; i++)
            {
                if (_aliveEnemies[i] != null) Destroy(_aliveEnemies[i]);
            }
            _aliveEnemies.Clear();
        }

        private void EnsureStyles()
        {
            if (_lostTitleStyle == null)
            {
                _lostTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    normal = { textColor = new Color(1.0f, 0.35f, 0.35f) }
                };

                _lostSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.95f, 0.95f, 1.0f) }
                };

                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
            }
        }

        private void OnGUI()
        {
            if (!_showDefeatModal) return;

            EnsureStyles();

            // Dark tinted background overlay
            Color prev = GUI.color;
            GUI.color = new Color(0.02f, 0.02f, 0.04f, 0.88f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;

            // Glass Modal Box
            float w = 720f;
            float h = 320f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.color = new Color(1.0f, 0.30f, 0.30f, 0.95f);
            GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture);
            GUI.color = new Color(0.12f, 0.02f, 0.02f, 0.96f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 10f, y + 25f, w - 20f, 32f), "★ YOU WERE DEFEATED ★", _lostTitleStyle);
            GUI.Label(new Rect(x + 20f, y + 74f, w - 40f, 26f), "Ari was overwhelmed in combat! The corrupted ocean shadows prevailed.", _lostSubStyle);
            GUI.Label(new Rect(x + 20f, y + 104f, w - 40f, 26f), "Choose an option to restart or continue your journey:", _lostSubStyle);

            float btnW = 150f;
            float btnH = 46f;
            float btnY = y + 235f;

            // 1. RESTART (Restarts the entire level & restarts bubble shooter game fresh)
            if (GUI.Button(new Rect(x + 25f, btnY, btnW, btnH), "RESTART", _btnStyle))
            {
                PlayerPrefs.DeleteKey("Level3Restored");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }

            // 2. MAIN MENU (SampleScene hub)
            if (GUI.Button(new Rect(x + 195f, btnY, btnW, btnH), "MAIN MENU", _btnStyle))
            {
                SceneManager.LoadScene("SampleScene");
            }

            // 3. LEVEL 2
            if (GUI.Button(new Rect(x + 365f, btnY, btnW, btnH), "LEVEL 2", _btnStyle))
            {
                SceneManager.LoadScene("Level2");
            }

            // 4. TRY AGAIN (Instant Respawn & Restart Bubble Shooter)
            if (GUI.Button(new Rect(x + 535f, btnY, btnW + 10f, btnH), "TRY AGAIN", _btnStyle))
            {
                _showDefeatModal = false;
                RespawnAriAndRestartBubbleGame();
            }
        }

        public void RespawnAriAndRestartBubbleGame()
        {
            _showDefeatModal = false;

            // Clear current wave enemies
            for (int i = 0; i < _aliveEnemies.Count; i++)
            {
                if (_aliveEnemies[i] != null) Destroy(_aliveEnemies[i]);
            }
            _aliveEnemies.Clear();

            // Respawn Ari at terminal with full health
            if (_ariTransform != null)
            {
                Vector3 respawnPos = ariRespawnPoint != null ? ariRespawnPoint.position :
                    (terminalTransform != null ? terminalTransform.position + new Vector3(0f, 0f, -3f) : new Vector3(0f, 0.65f, 0f));

                _ariTransform.position = respawnPos;
                if (_ariHealth != null)
                {
                    _ariHealth.ResetHealth();
                }
            }

            // Restart bubble shooter game with fresh random bubbles
            var shooter = FindAnyObjectByType<BubbleShooterController>();
            if (shooter != null)
            {
                shooter.RestartGame();
            }

            // 30-second wave cooldown grace period
            _isWaitingForNextWave = true;
            _waveCooldownTimer = config != null ? config.waveInterval : 30f;

            if (ModeSwitcher.Instance != null)
            {
                ModeSwitcher.Instance.SetMode(ModeSwitcher.GameMode.Combat);
            }
        }
    }
}
