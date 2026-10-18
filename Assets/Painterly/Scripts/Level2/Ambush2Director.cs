using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// Ambush2Director: coordinates the 2nd combat sequence (Smudge Bats).
    /// 1. S3 -> Player enters Ambush 2 EncounterZone -> Frost barrier closes around the ridge.
    /// 2. Three Smudge Bats emerge ONE BY ONE from the sky (3 waves of 1 bat each).
    /// 3. Each bat flies in with flapping animation, circles above Ari, screeches, and dives.
    /// 4. Ari aims with mouse and attacks with Key A / left-click (10 dmg per hit -> 2 hits per bat).
    /// 5. Defeating all 3 bats breaks the barrier and reveals Puzzle Piece 2.
    /// 6. Ari collects Fragment 2 -> HUD updates to 2/3, Mono guides Ari to western ruins.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Ambush 2 Director")]
    public class Ambush2Director : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EncounterZone encounterZone;

        private void OnEnable()
        {
            EncounterZone.OnEncounterCleared += HandleEncounterCleared;
            EncounterZone.OnWaveSpawned += HandleWaveSpawned;
            FragmentPickup.OnFragmentCollected += HandleFragmentCollected;
        }

        private void OnDisable()
        {
            EncounterZone.OnEncounterCleared -= HandleEncounterCleared;
            EncounterZone.OnWaveSpawned -= HandleWaveSpawned;
            FragmentPickup.OnFragmentCollected -= HandleFragmentCollected;
        }

        private void Start()
        {
            if (encounterZone == null)
            {
                encounterZone = GetComponent<EncounterZone>();
            }
        }

        private void HandleWaveSpawned(int currentWave, int totalWaves)
        {
            if (encounterZone == null || !encounterZone.IsActive) return;

            if (currentWave == 1)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "Look up at the ridge, Ari! A Smudge Bat is swooping from the sky! Aim high and strike it when it dives!")
                });
            }
            else if (currentWave == 2)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "Direct hit! Another Smudge Bat is descending! Watch its screech telegraph and blast it with Key A!")
                });
            }
            else if (currentWave == 3)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "Only one Smudge Bat left! Dodge its swoop and take it down to clear the rocky ridge!")
                });
            }
        }

        private void HandleEncounterCleared(int checkpointIdx)
        {
            if (checkpointIdx != 2) return;

            DialogueUIL2.ShowDialogueSequence(new[]
            {
                new DialogueUIL2.DialogueLine("Mono",
                    "The ridge is clear! The Smudge Bats are defeated, and Puzzle Piece 2 has appeared! Go collect it!")
            });
        }

        private void HandleFragmentCollected(int fragmentIdx)
        {
            if (fragmentIdx != 2) return;

            DialogueUIL2.ShowDialogueSequence(new[]
            {
                new DialogueUIL2.DialogueLine("Mono",
                    "Puzzle Piece 2 of 3 collected! Now head west towards the stone ruins to find the forgotten painting!")
            });

            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.TriggerAmbush2Cleared();
            }
        }
    }
}
