using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Checkpoint Manager L2")]
    public class CheckpointManagerL2 : MonoBehaviour
    {
        public static CheckpointManagerL2 Instance { get; private set; }

        public static int     CurrentCheckpointIndex  { get; private set; } = 0;
        public static Vector3 LastCheckpointPosition  { get; private set; } = Vector3.zero;

        [SerializeField] private Level2Config config;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;
            CurrentCheckpointIndex = 0;
            LastCheckpointPosition = config.startClearingPos;
        }

        public static void SetCheckpoint(int index)
        {
            CurrentCheckpointIndex = index;
            if (Instance == null || Instance.config == null) return;
            switch (index)
            {
                case 0: LastCheckpointPosition = Instance.config.startClearingPos;    break;
                case 1: LastCheckpointPosition = Instance.config.ambush1Pos;          break;
                case 2: LastCheckpointPosition = Instance.config.ambush2Pos;          break;
                case 3: LastCheckpointPosition = Instance.config.paintingRuinsPos;    break;
                case 4: LastCheckpointPosition = Instance.config.mangoGrovePos;       break;
            }
            Debug.Log($"[Echoes] Checkpoint {index} saved at {LastCheckpointPosition}");
        }

        /// <summary>
        /// Teleport Ari to the last checkpoint, restore full health,
        /// reset all non-cleared encounter zones so they retrigger.
        /// </summary>
        public static void RespawnAri()
        {
            // 1. Move Ari
            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                ari.transform.position = LastCheckpointPosition + Vector3.up * 0.2f;

                // Restore AriHealth (Level-1 health component)
                var ariHealth = ari.GetComponent<Echoes.Painterly.AriHealth>();
                if (ariHealth != null) ariHealth.ResetHealth();

                // Also restore Level2 HealthSystem if present
                var hp2 = ari.GetComponent<HealthSystem>();
                if (hp2 != null) hp2.FullHeal();

                // Un-freeze Ari
                var mover = ari.GetComponent<AriMover>();
                if (mover != null) mover.Frozen = false;
            }

            // 2. Reset all non-cleared encounter zones
#if UNITY_2023_1_OR_NEWER
            var zones = Object.FindObjectsByType<EncounterZone>();
#else
            var zones = Object.FindObjectsOfType<EncounterZone>();
#endif
            foreach (var zone in zones)
                zone.ResetForDeath();

            // 3. Notify ObjectiveManager
            if (ObjectiveManager.Instance != null)
                ObjectiveManager.Instance.ResetCurrentEncounterOnDeath();

            Debug.Log($"[Echoes] Ari respawned at checkpoint {CurrentCheckpointIndex}: {LastCheckpointPosition}");
        }
    }
}
