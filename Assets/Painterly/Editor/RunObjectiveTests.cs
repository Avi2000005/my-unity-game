#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Echoes.Painterly.Editor.Tests;

namespace Echoes.Painterly.Editor
{
    [InitializeOnLoad]
    public static class RunObjectiveTests
    {
        static RunObjectiveTests()
        {
            EditorApplication.delayCall += ExecuteAllTestsOnce;
        }

        [MenuItem("Echoes/Run ObjectiveManager Tests")]
        public static void ExecuteAllTestsOnce()
        {
            var tests = new ObjectiveManagerTests();
            int passed = 0;
            int total = 0;

            void RunOne(string name, Action test)
            {
                total++;
                tests.SetUp();
                try
                {
                    test();
                    passed++;
                    Debug.Log($"[TEST PASSED] {name}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TEST FAILED] {name}: {ex.Message}\n{ex.StackTrace}");
                }
                finally
                {
                    tests.TearDown();
                }
            }

            Debug.Log("[Echoes] Running ObjectiveManager EditMode Test Suite...");
            RunOne("S0_InitialStateIsIntro", tests.S0_InitialStateIsIntro);
            RunOne("AdvanceStep_SequentiallyAdvancesS0ThroughS9", tests.AdvanceStep_SequentiallyAdvancesS0ThroughS9);
            RunOne("DebugAdvance_FunctionsAsAdvanceStep", tests.DebugAdvance_FunctionsAsAdvanceStep);
            RunOne("SetStep_DirectTransitionsAndUpdateText", tests.SetStep_DirectTransitionsAndUpdateText);
            RunOne("PlaceholderTriggers_ExecuteCorrectTransitions", tests.PlaceholderTriggers_ExecuteCorrectTransitions);
            RunOne("OnObjectiveStepChanged_EventFiresOnStepTransition", tests.OnObjectiveStepChanged_EventFiresOnStepTransition);
            RunOne("GetHintForCurrentStep_ReturnsValidNonEmptyHintsForAllSteps", tests.GetHintForCurrentStep_ReturnsValidNonEmptyHintsForAllSteps);
            RunOne("MapMarker_RegistrationAndObjectiveTargeting", tests.MapMarker_RegistrationAndObjectiveTargeting);
            RunOne("Ambush1_DeathReset_RevertsToS1", tests.Ambush1_DeathReset_RevertsToS1);
            RunOne("Ambush1_Cleared_AdvancesToAmbush2AndUpdatesTarget", tests.Ambush1_Cleared_AdvancesToAmbush2AndUpdatesTarget);

            var combatTests = new CombatAttackTests();
            void RunCombat(string name, Action test)
            {
                total++;
                combatTests.SetUp();
                try
                {
                    test();
                    passed++;
                    Debug.Log($"[TEST PASSED] {name}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TEST FAILED] {name}: {ex.Message}\n{ex.StackTrace}");
                }
                finally
                {
                    combatTests.TearDown();
                }
            }

            RunCombat("InkCrawler_SpawnsWalking_InOneByOneCombat", combatTests.InkCrawler_SpawnsWalking_InOneByOneCombat);
            RunCombat("InkCrawler_TakesDamage_FromPlayerAttacks", combatTests.InkCrawler_TakesDamage_FromPlayerAttacks);
            RunCombat("BlueBrushShooter_HasCooldownAndCanShoot", combatTests.BlueBrushShooter_HasCooldownAndCanShoot);
            RunCombat("BlueSplashProjectile_Initialization_SetsParametersCorrectly", combatTests.BlueSplashProjectile_Initialization_SetsParametersCorrectly);
            RunCombat("InkCrawler_FacesAri_DirectlyTowardsPlayer", combatTests.InkCrawler_FacesAri_DirectlyTowardsPlayer);
            RunCombat("Ari_HealthDecreases_WhenAttackedByCrawler", combatTests.Ari_HealthDecreases_WhenAttackedByCrawler);
            RunCombat("MasterPaintingCanvas_SlotsPiecesAndCompletes", combatTests.MasterPaintingCanvas_SlotsPiecesAndCompletes);

            // Ambush 2 Smudge Bat Combat Tests
            RunCombat("SmudgeBat_SpawnsInFlyingState_InOneByOneCombat", combatTests.SmudgeBat_SpawnsInFlyingState_InOneByOneCombat);
            RunCombat("SmudgeBat_TakesDamage_FromPlayerAttacks", combatTests.SmudgeBat_TakesDamage_FromPlayerAttacks);
            RunCombat("SmudgeBat_ScreechAndDive_TransitionsAndDealsDamageToAri", combatTests.SmudgeBat_ScreechAndDive_TransitionsAndDealsDamageToAri);
            RunCombat("SmudgeBat_DiesAndPlaysDeathState_WhenHealthZero", combatTests.SmudgeBat_DiesAndPlaysDeathState_WhenHealthZero);

            // Level 1 Combat, Animation & Interaction Tests
            var l1Tests = new Level1CombatTests();
            void RunL1(string name, Action test)
            {
                total++;
                l1Tests.SetUp();
                try
                {
                    test();
                    passed++;
                    Debug.Log($"[TEST PASSED] {name}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TEST FAILED] {name}: {ex.Message}\n{ex.StackTrace}");
                }
                finally
                {
                    l1Tests.TearDown();
                }
            }

            RunL1("ColourFragment_Prompt_DisplaysCorrectText", l1Tests.ColourFragment_Prompt_DisplaysCorrectText);
            RunL1("ColourFragment_IsRedColor_InLevel1", l1Tests.ColourFragment_IsRedColor_InLevel1);
            RunL1("FountainFix_Prompt_DisplaysCorrectText_WhenCarryingFragment", l1Tests.FountainFix_Prompt_DisplaysCorrectText_WhenCarryingFragment);
            RunL1("InkCrawler_DoesNotSlidePhysically_DuringAttack", l1Tests.InkCrawler_DoesNotSlidePhysically_DuringAttack);
            RunL1("InkCrawler_FiresInkSplashProjectile_OnMagicAttack", l1Tests.InkCrawler_FiresInkSplashProjectile_OnMagicAttack);
            RunL1("InkCrawlers_RepelEachOther_ToPreventOverlapping", l1Tests.InkCrawlers_RepelEachOther_ToPreventOverlapping);

            // Level 3 Bubble Shooter Core Tests
            var bubbleTests = new BubbleGameCoreTests();
            void RunBubble(string name, Action test)
            {
                total++;
                bubbleTests.SetUp();
                try
                {
                    test();
                    passed++;
                    Debug.Log($"[TEST PASSED] {name}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TEST FAILED] {name}: {ex.Message}\n{ex.StackTrace}");
                }
            }

            RunBubble("HexGrid_Neighbors_CorrectForEvenAndOddRows", bubbleTests.HexGrid_Neighbors_CorrectForEvenAndOddRows);
            RunBubble("Match3_MatchesAndPops_WhenThreeIdenticalColorsConnect", bubbleTests.Match3_MatchesAndPops_WhenThreeIdenticalColorsConnect);
            RunBubble("Match3_DoesNotPop_WhenFewerThanThreeColorsConnect", bubbleTests.Match3_DoesNotPop_WhenFewerThanThreeColorsConnect);
            RunBubble("OrphanDetection_DropsDisconnectedBubbles_WhenRootIsSevered", bubbleTests.OrphanDetection_DropsDisconnectedBubbles_WhenRootIsSevered);
            RunBubble("RowPush_ShiftsRowsDown_AndInsertsNewRowAtCeiling", bubbleTests.RowPush_ShiftsRowsDown_AndInsertsNewRowAtCeiling);
            RunBubble("DangerLine_TriggersPenaltyAndClearsBottomRows_WhenBubblesReachDangerRow", bubbleTests.DangerLine_TriggersPenaltyAndClearsBottomRows_WhenBubblesReachDangerRow);

            Echoes.Painterly.EditorTools.CreateBatPrefabTool.CreatePrefab();
            Debug.Log($"[Echoes Test Suite] Result: {passed}/{total} tests PASSED.");
        }
    }
}
#endif
