using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// EncounterZone - manages arena encounters with trigger volume,
    /// waves, configurable spawn points, alive count, and clean death resets.
    /// In Ambush 1: spawns 3 Ink Crawlers ONE BY ONE (3 waves of 1 crawler each).
    /// In Ambush 2: spawns 3 Smudge Bats ONE BY ONE (3 waves of 1 bat each).
    /// Bats appear directly in front of Ari inside the clearing, well away from the circular wall,
    /// and consistently launch ink projectiles at Ari from distance until defeated.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Encounter Zone")]
    public class EncounterZone : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private GameObject crawlerPrefab;
        [SerializeField] private int crawlerCount = 1;
        [SerializeField] private int waveCount = 3;
        [SerializeField] private float waveBreakSeconds = 1.0f;
        [SerializeField] private float triggerRadius = 15f;
        [SerializeField] private float spawnRingRadius = 7f;
        [SerializeField] private float spawnHeight = 0.1f;
        [SerializeField] private Transform[] customSpawnPoints;

        [Header("Encounter Identity")]
        [SerializeField] private int ambushIndex = 1;
        [SerializeField] private int checkpointIndex = 1;

        [Header("References")]
        [SerializeField] private FrostBarrier barrier;
        [SerializeField] private FragmentPickup rewardFragment;

        // Public state
        public bool IsCleared { get; private set; }
        public bool IsActive  { get; private set; }
        public int  CurrentWave { get; private set; } = 0;
        public int  TotalWaves => waveCount;
        public int  AliveCount => _aliveEnemies.Count;

        public static event System.Action<int> OnEncounterCleared;
        public static event System.Action<int, int> OnWaveSpawned;

        // Private state
        private readonly List<GameObject> _aliveEnemies = new List<GameObject>();
        private Transform _player;
        private Coroutine _waveCoroutine;

        private void Awake()
        {
            if (barrier == null) barrier = GetComponentInChildren<FrostBarrier>();
            if (crawlerPrefab == null)
            {
                crawlerPrefab = ambushIndex == 2
                    ? Resources.Load<GameObject>("SmudgeBatL2")
                    : Resources.Load<GameObject>("InkCrawlerL2");
            }
        }

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null) _player = ari.transform;

            if (rewardFragment != null) rewardFragment.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (IsCleared || IsActive) return;

            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }

            if (_player != null)
            {
                float dist = Vector3.Distance(transform.position, _player.position);
                // Ensure Ari has actually stepped inside the clearing before starting encounter
                float effectiveTrigger = (barrier != null) ? Mathf.Min(triggerRadius, barrier.Radius - 3.0f) : triggerRadius;
                if (dist <= effectiveTrigger)
                {
                    StartEncounter();
                }
            }
        }

        public void StartEncounter()
        {
            if (IsCleared || IsActive) return;

            InkCrawlerL2AI.ResetAggro();
            IsActive = true;
            CurrentWave = 0;

            if (barrier != null) barrier.Close();

            SpawnNextWave();
        }

        private void SpawnNextWave()
        {
            CurrentWave++;
            _aliveEnemies.Clear();

            if (crawlerPrefab == null)
            {
                crawlerPrefab = ambushIndex == 2
                    ? Resources.Load<GameObject>("SmudgeBatL2")
                    : Resources.Load<GameObject>("InkCrawlerL2");
            }

            int count = crawlerCount;
            for (int i = 0; i < count; i++)
            {
                Vector3 spawnPos;

                if (ambushIndex == 2)
                {
                    // Smudge Bat spawns directly in front of Ari inside the clearing, strictly within arena bounds
                    Vector3 ariPos = _player != null ? _player.position : transform.position;
                    Vector3 ariFwd = _player != null ? _player.forward : transform.forward;
                    ariFwd.y = 0f;
                    if (ariFwd.sqrMagnitude < 0.01f) ariFwd = Vector3.forward;
                    ariFwd.Normalize();

                    // 4.5 meters in front of Ari at elevated hover height (2.2m)
                    spawnPos = ariPos + (ariFwd * 4.5f);
                    spawnPos.y = ariPos.y + 2.2f;

                    // Clamp to strictly within 5.0m of the arena center (20, 0, 50)
                    Vector3 offset = spawnPos - transform.position;
                    offset.y = 0f;
                    if (offset.magnitude > 5.0f)
                    {
                        spawnPos = transform.position + offset.normalized * 4.2f + Vector3.up * 2.2f;
                    }
                }
                else
                {
                    if (customSpawnPoints != null && customSpawnPoints.Length > 0)
                    {
                        Transform pt = customSpawnPoints[(CurrentWave - 1 + i) % customSpawnPoints.Length];
                        spawnPos = pt != null ? pt.position : GetWaveSpawnPosition(CurrentWave, i, count);
                    }
                    else
                    {
                        spawnPos = GetWaveSpawnPosition(CurrentWave, i, count);
                    }
                    spawnPos.y += spawnHeight;
                }

                GameObject enemyObj;
                if (crawlerPrefab != null)
                {
                    Vector3 lookDir = _player != null ? (_player.position - spawnPos) : transform.forward;
                    lookDir.y = 0f;
                    Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir) : Quaternion.identity;
                    enemyObj = Instantiate(crawlerPrefab, spawnPos, rot);
                }
                else
                {
                    enemyObj = CreateTexturedEnemyPlaceholder(spawnPos, ambushIndex == 2);
                }

                enemyObj.name = ambushIndex == 2 ? $"SmudgeBat_W{CurrentWave}_{i + 1}" : $"InkCrawler_W{CurrentWave}_{i + 1}";

                // Configure Smudge Bat vs Ink Crawler components
                SmudgeBatAI batAI = enemyObj.GetComponent<SmudgeBatAI>();
                if (batAI != null || ambushIndex == 2)
                {
                    if (batAI == null) batAI = enemyObj.AddComponent<SmudgeBatAI>();
                    batAI.Initialize(transform, 4.5f, 2.2f);
                }
                else
                {
                    var ai = enemyObj.GetComponent<InkCrawlerL2AI>() ?? enemyObj.AddComponent<InkCrawlerL2AI>();
                    ai.SetSlot(0);

                    Animator anim = enemyObj.GetComponentInChildren<Animator>();
                    if (anim != null) anim.applyRootMotion = false;
                }

                // Ensure Collider
                if (enemyObj.GetComponent<Collider>() == null)
                {
                    if (ambushIndex == 2)
                    {
                        SphereCollider sc = enemyObj.AddComponent<SphereCollider>();
                        sc.radius = 0.95f;
                    }
                    else
                    {
                        CapsuleCollider col = enemyObj.AddComponent<CapsuleCollider>();
                        col.center = new Vector3(0f, 0.5f, 0f);
                        col.radius = 0.45f;
                        col.height = 1.0f;
                    }
                }

                // Ensure Health
                var hp = enemyObj.GetComponent<HealthSystem>() ?? enemyObj.AddComponent<HealthSystem>();
                hp.SetMaxHealth(ambushIndex == 2 ? 20 : 30);

                // Spawn burst effect
                BrushStrokeFx.Spawn(spawnPos + Vector3.up * 0.3f, Vector3.up, 1.5f);

                _aliveEnemies.Add(enemyObj);

                GameObject captured = enemyObj;
                hp.OnDied += () => HandleEnemyDied(captured);
            }

            OnWaveSpawned?.Invoke(CurrentWave, waveCount);
        }

        private Vector3 GetWaveSpawnPosition(int wave, int index, int totalInWave)
        {
            float baseAngle = ((wave - 1) * 120f) + (index * (360f / Mathf.Max(1, totalInWave)));
            float rad = baseAngle * Mathf.Deg2Rad;
            return transform.position + new Vector3(Mathf.Cos(rad) * spawnRingRadius, 0.1f, Mathf.Sin(rad) * spawnRingRadius);
        }

        private GameObject CreateTexturedEnemyPlaceholder(Vector3 pos, bool isBat)
        {
            GameObject obj = new GameObject(isBat ? "SmudgeBat" : "InkCrawler");
            obj.transform.position = pos;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.SetParent(obj.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            visual.transform.localScale = isBat ? new Vector3(1.2f, 0.3f, 0.8f) : new Vector3(0.9f, 0.55f, 1.1f);
            if (!isBat) visual.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);

            Renderer rend = visual.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                rend.material = new Material(s);
                rend.material.color = new Color(0.08f, 0.08f, 0.14f);
            }
            return obj;
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            _aliveEnemies.Remove(enemy);
            if (_aliveEnemies.Count <= 0 && IsActive)
            {
                if (CurrentWave < waveCount)
                {
                    if (_waveCoroutine != null) StopCoroutine(_waveCoroutine);
                    _waveCoroutine = StartCoroutine(WaveBreakRoutine());
                }
                else
                {
                    ClearEncounter();
                }
            }
        }

        private IEnumerator WaveBreakRoutine()
        {
            yield return new WaitForSeconds(waveBreakSeconds);
            if (IsActive && !IsCleared)
            {
                SpawnNextWave();
            }
        }

        private void ClearEncounter()
        {
            IsActive = false;
            IsCleared = true;

            if (barrier != null) barrier.Open();

            if (rewardFragment != null)
            {
                rewardFragment.gameObject.SetActive(true);
                BrushStrokeFx.Spawn(rewardFragment.transform.position, Vector3.up, 2.5f);
            }

            CheckpointManagerL2.SetCheckpoint(checkpointIndex);
            OnEncounterCleared?.Invoke(checkpointIndex);

            if (ObjectiveManager.Instance != null)
            {
                if (ambushIndex == 2)
                {
                    ObjectiveManager.Instance.TriggerAmbush2Cleared();
                }
                else
                {
                    ObjectiveManager.Instance.TriggerAmbush1Cleared();
                }
            }
        }

        public void ResetForDeath()
        {
            if (IsCleared) return;

            InkCrawlerL2AI.ResetAggro();

            if (_waveCoroutine != null)
            {
                StopCoroutine(_waveCoroutine);
                _waveCoroutine = null;
            }

            for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
            {
                if (_aliveEnemies[i] == null) continue;
                var crawlerAI = _aliveEnemies[i].GetComponent<InkCrawlerL2AI>();
                if (crawlerAI != null) crawlerAI.ForceKillSilent();
                else Destroy(_aliveEnemies[i]);
            }
            _aliveEnemies.Clear();

            if (barrier != null) barrier.Open();

            IsActive = false;
            CurrentWave = 0;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.7f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, triggerRadius);
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, spawnRingRadius);
        }
    }
}
