using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    public enum ObjectiveStep
    {
        S0_Intro = 0,
        S1_GoToAmbush1 = 1,
        S2_Ambush1 = 2,
        S3_Ambush2 = 3,
        S4_FindPainting = 4,
        S5_PaintingPuzzle = 5,
        S6_GoToMangoTree = 6,
        S7_BatSiege = 7,
        S8_FixFragment = 8,
        S9_Restore = 9
    }

    [AddComponentMenu("Echoes/Level 2/Objective Manager")]
    public class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; set; }

        [Header("State")]
        [SerializeField] private ObjectiveStep currentStep = ObjectiveStep.S0_Intro;
        public ObjectiveStep CurrentStep => currentStep;

        public Vector3 CurrentTargetPosition { get; private set; }
        public string CurrentObjectiveText { get; private set; } = "";
        public MapMarker CurrentMapMarker { get; private set; }
        public bool HasActiveMarker => CurrentMapMarker != null;

        public static event Action<ObjectiveStep> OnObjectiveStepChanged;

        [Header("References")]
        [SerializeField] private Level2Config config;
        [SerializeField] private List<MapMarker> poiMarkers = new List<MapMarker>();

        private Transform _player;
        private bool _introDialogueStarted;
        private float _introTimer;

        private void Awake()
        {
            Instance = this;
            if (config == null) config = Level2Config.Instance;
        }

        private void Start()
        {
            FindPlayer();
            FindPOIMarkers();

            // Initialize into S0
            SetStep(ObjectiveStep.S0_Intro);

            if (Application.isPlaying)
            {
                TriggerS0Dialogue();
            }
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
        }

        public void FindPOIMarkers()
        {
            poiMarkers.Clear();
            MapMarker[] found = FindObjectsByType<MapMarker>();
            poiMarkers.AddRange(found);
        }

        public void RegisterMarker(MapMarker marker)
        {
            if (marker != null && !poiMarkers.Contains(marker))
            {
                poiMarkers.Add(marker);
                UpdateStepDetails();
            }
        }

        public MapMarker GetMarkerForPOI(POIType poiType)
        {
            for (int i = 0; i < poiMarkers.Count; i++)
            {
                if (poiMarkers[i] != null && poiMarkers[i].poiType == poiType)
                    return poiMarkers[i];
            }
            return null;
        }

        public void TriggerS0Dialogue()
        {
            _introDialogueStarted = true;
            _introTimer = 0f;

            string introText = "This forest was once full of life, Ari. The Color Thief stole the colors here too. Follow the marker on the map.";
            if (DialogueUIL2.Instance != null)
            {
                DialogueUIL2.ShowDialogueSequence(
                    new DialogueUIL2.DialogueLine[] { new DialogueUIL2.DialogueLine("Mono", introText) },
                    () => {
                        if (currentStep == ObjectiveStep.S0_Intro)
                        {
                            AdvanceStep();
                        }
                    }
                );
            }
            else
            {
                DialogueUIL2.ShowDialogueDirect("Mono", introText);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Debug Key to Advance Step: F8 or T
            if (Keyboard.current != null)
            {
                if (Keyboard.current.f8Key.wasPressedThisFrame || Keyboard.current.tKey.wasPressedThisFrame)
                {
                    Debug.Log($"[Echoes] Debug Advance Triggered from {currentStep}");
                    DebugAdvance();
                }
            }

            FindPlayer();

            // S0 auto transition to S1 once intro is delivered or delay passes
            if (currentStep == ObjectiveStep.S0_Intro && _introDialogueStarted)
            {
                _introTimer += Time.deltaTime;
                // Transition after 2.5 seconds or when dialogue closes
                if (_introTimer >= 2.5f || (DialogueUIL2.Instance != null && !DialogueUIL2.Instance.IsDialogueActive && _introTimer > 0.5f))
                {
                    AdvanceStep();
                }
            }

            // S1 check distance to Ambush 1 Clearing
            if (currentStep == ObjectiveStep.S1_GoToAmbush1 && _player != null)
            {
                float dist = Vector3.Distance(_player.position, CurrentTargetPosition);
                if (dist <= 15.0f)
                {
                    Debug.Log("[Echoes] Reached Ambush 1 Clearing! Transitioning S1 -> S2.");
                    AdvanceStep();
                }
            }
        }

        public void SetStep(ObjectiveStep newStep)
        {
            currentStep = newStep;
            UpdateStepDetails();
            OnObjectiveStepChanged?.Invoke(currentStep);
            Debug.Log($"[Echoes] Objective Step set to: {currentStep} | Target: {CurrentTargetPosition} | '{CurrentObjectiveText}'");
        }

        public void AdvanceStep()
        {
            int next = (int)currentStep + 1;
            if (next <= (int)ObjectiveStep.S9_Restore)
            {
                SetStep((ObjectiveStep)next);
            }
        }

        public void DebugAdvance()
        {
            AdvanceStep();
        }

        // Placeholder triggers for testing
        public void TriggerAmbush1Reached() => SetStep(ObjectiveStep.S2_Ambush1);
        public void TriggerAmbush1Cleared() => SetStep(ObjectiveStep.S3_Ambush2);
        public void TriggerAmbush2Cleared() => SetStep(ObjectiveStep.S4_FindPainting);
        public void TriggerPaintingFound() => SetStep(ObjectiveStep.S5_PaintingPuzzle);
        public void TriggerPaintingPuzzleSolved() => SetStep(ObjectiveStep.S6_GoToMangoTree);
        public void TriggerMangoTreeReached() => SetStep(ObjectiveStep.S7_BatSiege);
        public void TriggerBatSiegeDefeated() => SetStep(ObjectiveStep.S8_FixFragment);
        public void TriggerFragmentRestored() => SetStep(ObjectiveStep.S9_Restore);
        public void ResetCurrentEncounterOnDeath()
        {
            Debug.Log($"[Echoes] Resetting encounter on death at step: {currentStep}");
            if (currentStep == ObjectiveStep.S2_Ambush1)
            {
                SetStep(ObjectiveStep.S1_GoToAmbush1);
            }
        }

        private void UpdateStepDetails()
        {
            // Reset active marker flags
            for (int i = 0; i < poiMarkers.Count; i++)
            {
                if (poiMarkers[i] != null) poiMarkers[i].isCurrentObjective = false;
            }

            switch (currentStep)
            {
                case ObjectiveStep.S0_Intro:
                    CurrentObjectiveText = "Follow Mono into the Frozen Forest";
                    CurrentMapMarker = null;
                    CurrentTargetPosition = GetPositionForPOI(POIType.Ambush1, config != null ? config.ambush1Pos : new Vector3(0f, 0f, 32f));
                    break;

                case ObjectiveStep.S1_GoToAmbush1:
                    CurrentObjectiveText = "Walk along the cobblestone trail to the 1st Clearing";
                    CurrentMapMarker = GetMarkerForPOI(POIType.Ambush1);
                    CurrentTargetPosition = GetPositionForPOI(POIType.Ambush1, config != null ? config.ambush1Pos : new Vector3(0f, 0f, 32f));
                    break;

                case ObjectiveStep.S2_Ambush1:
                    CurrentObjectiveText = "Ambush 1: Ink Crawlers gathering in clearing! [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.Ambush1);
                    CurrentTargetPosition = GetPositionForPOI(POIType.Ambush1, config != null ? config.ambush1Pos : new Vector3(0f, 0f, 32f));
                    break;

                case ObjectiveStep.S3_Ambush2:
                    CurrentObjectiveText = "Venture deeper into the woods to Ambush 2 Ridge [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.Ambush2);
                    CurrentTargetPosition = GetPositionForPOI(POIType.Ambush2, config != null ? config.ambush2Pos : new Vector3(20f, 0f, 50f));
                    break;

                case ObjectiveStep.S4_FindPainting:
                    CurrentObjectiveText = "Locate the ancient ruins in the western glade [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.PaintingRuins);
                    CurrentTargetPosition = GetPositionForPOI(POIType.PaintingRuins, config != null ? config.paintingRuinsPos : new Vector3(-22f, 0f, 42f));
                    break;

                case ObjectiveStep.S5_PaintingPuzzle:
                    CurrentObjectiveText = "Restore the painting frame [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.PaintingRuins);
                    CurrentTargetPosition = GetPositionForPOI(POIType.PaintingRuins, config != null ? config.paintingRuinsPos : new Vector3(-22f, 0f, 42f));
                    break;

                case ObjectiveStep.S6_GoToMangoTree:
                    CurrentObjectiveText = "Journey to the Great Mango Tree in the heart of the forest";
                    CurrentMapMarker = GetMarkerForPOI(POIType.MangoTree);
                    CurrentTargetPosition = GetPositionForPOI(POIType.MangoTree, config != null ? config.mangoGrovePos : new Vector3(4f, 0f, 62f));
                    break;

                case ObjectiveStep.S7_BatSiege:
                    CurrentObjectiveText = "Survive the Smudge Bat Siege! [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.MangoTree);
                    CurrentTargetPosition = GetPositionForPOI(POIType.MangoTree, config != null ? config.mangoGrovePos : new Vector3(4f, 0f, 62f));
                    break;

                case ObjectiveStep.S8_FixFragment:
                    CurrentObjectiveText = "Place the final fragment into the roots [Placeholder: F8]";
                    CurrentMapMarker = GetMarkerForPOI(POIType.RestorationShrine);
                    CurrentTargetPosition = GetPositionForPOI(POIType.RestorationShrine, new Vector3(4f, 0f, 68f));
                    break;

                case ObjectiveStep.S9_Restore:
                    CurrentObjectiveText = "LEVEL 2 COMPLETE: Green Color Unlocked! The Forest Colors Have Returned!";
                    CurrentMapMarker = GetMarkerForPOI(POIType.RestorationShrine);
                    CurrentTargetPosition = GetPositionForPOI(POIType.RestorationShrine, new Vector3(4f, 0f, 68f));
                    break;
            }

            if (CurrentMapMarker != null)
            {
                CurrentMapMarker.isCurrentObjective = true;
                CurrentTargetPosition = CurrentMapMarker.transform.position;
            }
        }

        private Vector3 GetPositionForPOI(POIType poi, Vector3 fallback)
        {
            MapMarker marker = GetMarkerForPOI(poi);
            if (marker != null) return marker.transform.position;
            return fallback;
        }

        public string GetHintForCurrentStep()
        {
            switch (currentStep)
            {
                case ObjectiveStep.S0_Intro:
                case ObjectiveStep.S1_GoToAmbush1:
                    return "Follow the cobblestone trail ahead to reach the first clearing, Ari.";
                case ObjectiveStep.S2_Ambush1:
                    return "Look out in the clearing! Prepare your brush for when the ink emerges.";
                case ObjectiveStep.S3_Ambush2:
                    return "Another fragment is calling from the rocky ridge to the east.";
                case ObjectiveStep.S4_FindPainting:
                    return "Head west towards the stone circle where the forgotten painting rests.";
                case ObjectiveStep.S5_PaintingPuzzle:
                    return "The fragments seem to fit right into the sockets of the frame.";
                case ObjectiveStep.S6_GoToMangoTree:
                    return "Follow the trail north to the Great Mango Tree in the heart of the forest.";
                case ObjectiveStep.S7_BatSiege:
                    return "Watch the tree canopy! Aim up when the bats dive.";
                case ObjectiveStep.S8_FixFragment:
                    return "Take the green fragment and socket it into the tree roots to restore life!";
                case ObjectiveStep.S9_Restore:
                    return "The forest has awakened! The color thief has been driven away.";
                default:
                    return CurrentObjectiveText;
            }
        }
    }
}
