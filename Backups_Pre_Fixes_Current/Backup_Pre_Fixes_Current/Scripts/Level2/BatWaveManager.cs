using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Bat Wave Manager")]
    public class BatWaveManager : MonoBehaviour
    {
        public static BatWaveManager Instance { get; private set; }

        public static int MaxSimultaneousAttackers
        {
            get
            {
                if (Instance == null) return 1;
                switch (Instance.CurrentWave)
                {
                    case 1: return 1;
                    case 2: return 2;
                    case 3: return 3;
                    default: return 1;
                }
            }
        }

        [SerializeField] private Level2Config config;
        [SerializeField] private Transform mangoTree;
        [SerializeField] private GameObject batPrefab;
        [SerializeField] private float arenaRadius = 25f;

        public int CurrentWave { get; private set; } = 1;
        public int TotalWaves => 3;
        public int BatsRemainingInWave { get; private set; }
        public bool IsSiegeActive { get; private set; }
        public bool IsWaveBreak { get; private set; }
        public float WaveBreakTimer { get; private set; }

        public static event System.Action<int> OnWaveStarted;
        public static event System.Action OnSiegeCompleted;

        private readonly List<SmudgeBatAI> _spawnedBats = new List<SmudgeBatAI>();

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;
        }

        private void OnEnable()
        {
            SmudgeBatAI.OnBatDied += HandleBatDied;
        }

        private void OnDisable()
        {
            SmudgeBatAI.OnBatDied -= HandleBatDied;
        }

        public void StartSiege()
        {
            if (IsSiegeActive) return;

            IsSiegeActive = true;
            CurrentWave = 1;
            StartCoroutine(SpawnWaveRoutine(CurrentWave));
        }

        public void ResetSiege()
        {
            StopAllCoroutines();
            ClearAllBats();
            IsSiegeActive = false;
            IsWaveBreak = false;
            CurrentWave = 1;
        }

        private void ClearAllBats()
        {
            for (int i = _spawnedBats.Count - 1; i >= 0; i--)
            {
                if (_spawnedBats[i] != null)
                {
                    Destroy(_spawnedBats[i].gameObject);
                }
            }
            _spawnedBats.Clear();
        }

        private IEnumerator SpawnWaveRoutine(int waveIndex)
        {
            IsWaveBreak = false;
            int count = (waveIndex <= config.batWaveSizes.Length) ? config.batWaveSizes[waveIndex - 1] : 3;
            BatsRemainingInWave = count;

            OnWaveStarted?.Invoke(waveIndex);

            for (int i = 0; i < count; i++)
            {
                SpawnBat(i, count);
                yield return new WaitForSeconds(0.4f);
            }
        }

        private void SpawnBat(int index, int total)
        {
            Vector3 center = mangoTree != null ? mangoTree.position : transform.position;
            float angle = (index * (360f / total) + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
            float dist = arenaRadius * 0.9f;
            float height = Random.Range(config.batOrbitMinHeight, config.batOrbitMaxHeight);

            Vector3 spawnPos = center + new Vector3(Mathf.Cos(angle) * dist, height, Mathf.Sin(angle) * dist);

            GameObject batObj;
            if (batPrefab != null)
            {
                batObj = Instantiate(batPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                // Procedural bat visual representation using primitive wings and body
                batObj = CreateProceduralBatVisual();
                batObj.transform.position = spawnPos;
            }

            batObj.name = $"SmudgeBat_W{CurrentWave}_{index + 1}";

            SmudgeBatAI batAI = batObj.GetComponent<SmudgeBatAI>() ?? batObj.AddComponent<SmudgeBatAI>();
            batAI.Initialize(mangoTree, arenaRadius * Random.Range(0.6f, 0.85f), height);

            _spawnedBats.Add(batAI);
        }

        private GameObject CreateProceduralBatVisual()
        {
            GameObject root = new GameObject("ProceduralSmudgeBat");

            // Dark ink body
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.5f, 0.4f, 0.8f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Collider c = body.GetComponent<Collider>();
            if (c != null) Destroy(c);

            // Left Wing
            GameObject wingL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wingL.name = "Wing_L";
            wingL.transform.SetParent(root.transform, false);
            wingL.transform.localPosition = new Vector3(-0.6f, 0f, 0f);
            wingL.transform.localScale = new Vector3(1.1f, 0.05f, 0.6f);
            Collider cl = wingL.GetComponent<Collider>();
            if (cl != null) Destroy(cl);

            // Right Wing
            GameObject wingR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wingR.name = "Wing_R";
            wingR.transform.SetParent(root.transform, false);
            wingR.transform.localPosition = new Vector3(0.6f, 0f, 0f);
            wingR.transform.localScale = new Vector3(1.1f, 0.05f, 0.6f);
            Collider cr = wingR.GetComponent<Collider>();
            if (cr != null) Destroy(cr);

            // Inky black material
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null)
            {
                Material mat = new Material(s);
                mat.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);
                body.GetComponent<Renderer>().material = mat;
                wingL.GetComponent<Renderer>().material = mat;
                wingR.GetComponent<Renderer>().material = mat;
            }

            // Hitbox collider on root
            SphereCollider sc = root.AddComponent<SphereCollider>();
            sc.radius = 0.85f;

            return root;
        }

        private void HandleBatDied(SmudgeBatAI bat)
        {
            _spawnedBats.Remove(bat);
            BatsRemainingInWave--;

            if (BatsRemainingInWave <= 0)
            {
                if (CurrentWave < TotalWaves)
                {
                    StartCoroutine(WaveBreakRoutine());
                }
                else
                {
                    // Siege Completed!
                    IsSiegeActive = false;
                    OnSiegeCompleted?.Invoke();
                }
            }
        }

        private IEnumerator WaveBreakRoutine()
        {
            IsWaveBreak = true;
            WaveBreakTimer = config.batWaveBreakSeconds;

            while (WaveBreakTimer > 0f)
            {
                WaveBreakTimer -= Time.deltaTime;
                yield return null;
            }

            IsWaveBreak = false;
            CurrentWave++;
            StartCoroutine(SpawnWaveRoutine(CurrentWave));
        }
    }
}
