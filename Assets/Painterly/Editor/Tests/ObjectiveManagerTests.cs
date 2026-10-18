using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Editor.Tests
{
    [TestFixture]
    public class ObjectiveManagerTests
    {
        private GameObject _holder;
        private ObjectiveManager _mgr;

        [SetUp]
        public void SetUp()
        {
            _holder = new GameObject("TestObjectiveManagerHolder");
            _mgr = _holder.AddComponent<ObjectiveManager>();
            _mgr.SetStep(ObjectiveStep.S0_Intro);
        }

        [TearDown]
        public void TearDown()
        {
            if (_holder != null)
            {
                UnityEngine.Object.DestroyImmediate(_holder);
            }
        }

        [Test]
        public void S0_InitialStateIsIntro()
        {
            Assert.AreEqual(ObjectiveStep.S0_Intro, _mgr.CurrentStep, "Default initial step should be S0_Intro.");
            Assert.IsNotEmpty(_mgr.CurrentObjectiveText, "CurrentObjectiveText should not be empty at S0.");
            Assert.IsFalse(_mgr.HasActiveMarker, "HasActiveMarker should be false during S0 Intro before dialogue completes.");
        }

        [Test]
        public void AdvanceStep_SequentiallyAdvancesS0ThroughS9()
        {
            ObjectiveStep[] expectedSteps = new ObjectiveStep[]
            {
                ObjectiveStep.S0_Intro,
                ObjectiveStep.S1_GoToAmbush1,
                ObjectiveStep.S2_Ambush1,
                ObjectiveStep.S3_Ambush2,
                ObjectiveStep.S4_FindPainting,
                ObjectiveStep.S5_PaintingPuzzle,
                ObjectiveStep.S6_GoToMangoTree,
                ObjectiveStep.S7_BatSiege,
                ObjectiveStep.S8_FixFragment,
                ObjectiveStep.S9_Restore
            };

            for (int i = 0; i < expectedSteps.Length; i++)
            {
                Assert.AreEqual(expectedSteps[i], _mgr.CurrentStep, $"Step index {i} should be {expectedSteps[i]}");
                if (i < expectedSteps.Length - 1)
                {
                    _mgr.AdvanceStep();
                }
            }

            // Advancing past S9 should stay clamped at S9
            _mgr.AdvanceStep();
            Assert.AreEqual(ObjectiveStep.S9_Restore, _mgr.CurrentStep, "Advancing past S9 should remain clamped at S9_Restore.");
        }

        [Test]
        public void DebugAdvance_FunctionsAsAdvanceStep()
        {
            _mgr.SetStep(ObjectiveStep.S1_GoToAmbush1);
            _mgr.DebugAdvance();
            Assert.AreEqual(ObjectiveStep.S2_Ambush1, _mgr.CurrentStep, "DebugAdvance() should advance S1 -> S2.");

            _mgr.DebugAdvance();
            Assert.AreEqual(ObjectiveStep.S3_Ambush2, _mgr.CurrentStep, "DebugAdvance() should advance S2 -> S3.");
        }

        [Test]
        public void SetStep_DirectTransitionsAndUpdateText()
        {
            _mgr.SetStep(ObjectiveStep.S4_FindPainting);
            Assert.AreEqual(ObjectiveStep.S4_FindPainting, _mgr.CurrentStep);
            Assert.IsTrue(_mgr.CurrentObjectiveText.ToLowerInvariant().Contains("ruins") || _mgr.CurrentObjectiveText.ToLowerInvariant().Contains("glade"));

            _mgr.SetStep(ObjectiveStep.S6_GoToMangoTree);
            Assert.AreEqual(ObjectiveStep.S6_GoToMangoTree, _mgr.CurrentStep);
            Assert.IsTrue(_mgr.CurrentObjectiveText.ToLowerInvariant().Contains("mango"));
        }

        [Test]
        public void PlaceholderTriggers_ExecuteCorrectTransitions()
        {
            _mgr.TriggerAmbush1Reached();
            Assert.AreEqual(ObjectiveStep.S2_Ambush1, _mgr.CurrentStep);

            _mgr.TriggerAmbush1Cleared();
            Assert.AreEqual(ObjectiveStep.S3_Ambush2, _mgr.CurrentStep);

            _mgr.TriggerAmbush2Cleared();
            Assert.AreEqual(ObjectiveStep.S4_FindPainting, _mgr.CurrentStep);

            _mgr.TriggerPaintingFound();
            Assert.AreEqual(ObjectiveStep.S5_PaintingPuzzle, _mgr.CurrentStep);

            _mgr.TriggerPaintingPuzzleSolved();
            Assert.AreEqual(ObjectiveStep.S6_GoToMangoTree, _mgr.CurrentStep);

            _mgr.TriggerMangoTreeReached();
            Assert.AreEqual(ObjectiveStep.S7_BatSiege, _mgr.CurrentStep);

            _mgr.TriggerBatSiegeDefeated();
            Assert.AreEqual(ObjectiveStep.S8_FixFragment, _mgr.CurrentStep);

            _mgr.TriggerFragmentRestored();
            Assert.AreEqual(ObjectiveStep.S9_Restore, _mgr.CurrentStep);
        }

        [Test]
        public void OnObjectiveStepChanged_EventFiresOnStepTransition()
        {
            ObjectiveStep receivedStep = ObjectiveStep.S0_Intro;
            bool eventFired = false;

            Action<ObjectiveStep> handler = (step) =>
            {
                receivedStep = step;
                eventFired = true;
            };

            ObjectiveManager.OnObjectiveStepChanged += handler;
            try
            {
                _mgr.SetStep(ObjectiveStep.S3_Ambush2);
                Assert.IsTrue(eventFired, "OnObjectiveStepChanged event should fire on SetStep.");
                Assert.AreEqual(ObjectiveStep.S3_Ambush2, receivedStep, "Received step in event should match S3_Ambush2.");
            }
            finally
            {
                ObjectiveManager.OnObjectiveStepChanged -= handler;
            }
        }

        [Test]
        public void GetHintForCurrentStep_ReturnsValidNonEmptyHintsForAllSteps()
        {
            foreach (ObjectiveStep step in Enum.GetValues(typeof(ObjectiveStep)))
            {
                _mgr.SetStep(step);
                string hint = _mgr.GetHintForCurrentStep();
                Assert.IsNotNull(hint, $"Hint for {step} must not be null.");
                Assert.IsNotEmpty(hint.Trim(), $"Hint for {step} must not be empty.");
            }
        }

        [Test]
        public void MapMarker_RegistrationAndObjectiveTargeting()
        {
            GameObject poiObj = new GameObject("TestPOI_Ambush1");
            poiObj.transform.position = new Vector3(0f, 0f, 32f);
            MapMarker marker = poiObj.AddComponent<MapMarker>();
            marker.poiType = POIType.Ambush1;
            marker.poiName = "Test Ambush 1";

            try
            {
                _mgr.RegisterMarker(marker);

                // Transition to S1 which targets Ambush1
                _mgr.SetStep(ObjectiveStep.S1_GoToAmbush1);

                Assert.AreEqual(marker, _mgr.CurrentMapMarker, "CurrentMapMarker should be the registered Ambush1 marker.");
                Assert.IsTrue(_mgr.HasActiveMarker, "HasActiveMarker should be true at S1 with registered marker.");
                Assert.IsTrue(marker.isCurrentObjective, "marker.isCurrentObjective should be marked true.");
                Assert.AreEqual(new Vector3(0f, 0f, 32f), _mgr.CurrentTargetPosition, "CurrentTargetPosition should match marker position.");

                // Changing to S4 should unflag Ambush1 marker as current objective
                _mgr.SetStep(ObjectiveStep.S4_FindPainting);
                Assert.IsFalse(marker.isCurrentObjective, "Ambush1 marker should no longer be current objective at S4.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(poiObj);
            }
        }

        [Test]
        public void Ambush1_DeathReset_RevertsToS1()
        {
            _mgr.SetStep(ObjectiveStep.S2_Ambush1);
            Assert.AreEqual(ObjectiveStep.S2_Ambush1, _mgr.CurrentStep);

            _mgr.ResetCurrentEncounterOnDeath();
            Assert.AreEqual(ObjectiveStep.S1_GoToAmbush1, _mgr.CurrentStep, "Dying during S2_Ambush1 must cleanly revert to S1_GoToAmbush1.");

            // Dying at S3 should not revert to S1
            _mgr.SetStep(ObjectiveStep.S3_Ambush2);
            _mgr.ResetCurrentEncounterOnDeath();
            Assert.AreEqual(ObjectiveStep.S3_Ambush2, _mgr.CurrentStep, "Dying after Ambush 1 is cleared must stay at current encounter.");
        }

        [Test]
        public void Ambush1_Cleared_AdvancesToAmbush2AndUpdatesTarget()
        {
            GameObject amb2Obj = new GameObject("TestPOI_Ambush2");
            amb2Obj.transform.position = new Vector3(20f, 0f, 50f);
            MapMarker amb2Marker = amb2Obj.AddComponent<MapMarker>();
            amb2Marker.poiType = POIType.Ambush2;

            try
            {
                _mgr.RegisterMarker(amb2Marker);
                _mgr.SetStep(ObjectiveStep.S2_Ambush1);

                _mgr.TriggerAmbush1Cleared();
                Assert.AreEqual(ObjectiveStep.S3_Ambush2, _mgr.CurrentStep, "TriggerAmbush1Cleared must advance to S3_Ambush2.");
                Assert.AreEqual(amb2Marker, _mgr.CurrentMapMarker, "Current marker must point to Ambush 2.");
                Assert.AreEqual(new Vector3(20f, 0f, 50f), _mgr.CurrentTargetPosition, "Target position must match Ambush 2 position.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(amb2Obj);
            }
        }
    }
}