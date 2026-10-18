using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// Ambush1Director: coordinates the complete Ambush 1 sequence.
    /// 1. S1 -> Player enters EncounterZone -> Frost barrier closes, Mono instructs player.
    ///    ObjectiveManager transitions to S2_Ambush1.
    /// 2. Three crawlers emerge ONE BY ONE to duel Ari (3 waves of 1 crawler each).
    /// 3. Each crawler walks towards Ari, charges up, and launches its magic attack.
    /// 4. Ari aims with mouse and attacks with Key A / left-click (10 dmg per hit -> 3 hits per crawler).
    /// 5. When all 3 are dead -> Frost barrier breaks, Painting Fragment 1 appears glowing with particles.
    /// 6. Ari collects fragment via [E] / interact -> HUD counter updates to 1/3, Mono speaks,
    ///    ObjectiveManager advances to S3_Ambush2, next marker points to Ambush 2.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Ambush 1 Director")]
    public class Ambush1Director : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EncounterZone encounterZone;

        private bool _introLineFired;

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
                encounterZone = GetComponent<EncounterZone>() ?? FindAnyObjectByType<EncounterZone>();
            }
        }

        private void Update()
        {
            if (_introLineFired) return;

            if (encounterZone != null && encounterZone.IsActive && !encounterZone.IsCleared)
            {
                _introLineFired = true;

                if (ObjectiveManager.Instance != null && ObjectiveManager.Instance.CurrentStep == ObjectiveStep.S1_GoToAmbush1)
                {
                    ObjectiveManager.Instance.TriggerAmbush1Reached();
                }
            }
        }

        private void HandleWaveSpawned(int currentWave, int totalWaves)
        {
            if (currentWave == 1)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "An Ink Crawler is approaching! Aim with your mouse and strike it with Key A, Ari!")
                });
            }
            else if (currentWave == 2)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "Great hit, Ari! Another crawler is coming from the trees! Watch out for its ink magic!")
                });
            }
            else if (currentWave == 3)
            {
                DialogueUIL2.ShowDialogueSequence(new[]
                {
                    new DialogueUIL2.DialogueLine("Mono",
                        "That's two down! Here comes the last one! Finish it off!")
                });
            }
        }

        private void HandleEncounterCleared(int checkpointIdx)
        {
            if (checkpointIdx != 1) return;

            DialogueUIL2.ShowDialogueSequence(new[]
            {
                new DialogueUIL2.DialogueLine("Mono",
                    "All three crawlers are defeated! Look, a Painting Fragment appeared in the center of the clearing! Go pick it up!")
            });
        }

        private void HandleFragmentCollected(int fragmentIdx)
        {
            if (fragmentIdx != 1) return;

            DialogueUIL2.ShowDialogueSequence(new[]
            {
                new DialogueUIL2.DialogueLine("Mono",
                    "Fragment 1 of 3! The forest remembers a little more color now. Let's find the next fragment deeper in the woods.")
            });

            // Advance objective state machine to S3_Ambush2
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.TriggerAmbush1Cleared();
            }
        }
    }
}
