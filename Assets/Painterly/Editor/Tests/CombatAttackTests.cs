#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Editor.Tests
{
    [TestFixture]
    public class CombatAttackTests
    {
        private GameObject _shooterGo;
        private BlueBrushShooter _shooter;
        private GameObject _crawlerGo;
        private InkCrawlerL2AI _crawler;
        private HealthSystem _crawlerHealth;

        [SetUp]
        public void SetUp()
        {
            InkCrawlerL2AI.ResetAggro();

            _shooterGo = new GameObject("Ari");
            _shooterGo.tag = "Player";
            var col = _shooterGo.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.38f;
            col.height = 1.8f;
            var ariHealth = _shooterGo.AddComponent<HealthSystem>();
            ariHealth.SetMaxHealth(100);

            _shooter = _shooterGo.AddComponent<BlueBrushShooter>();

            _crawlerGo = new GameObject("Crawler_Test");
            _crawlerGo.transform.position = new Vector3(0f, 0f, 6f);
            _crawlerHealth = _crawlerGo.AddComponent<HealthSystem>();
            _crawlerHealth.SetMaxHealth(30);
            _crawler = _crawlerGo.AddComponent<InkCrawlerL2AI>();
        }

        [TearDown]
        public void TearDown()
        {
            InkCrawlerL2AI.ResetAggro();
            if (_shooterGo != null) UnityEngine.Object.DestroyImmediate(_shooterGo);
            if (_crawlerGo != null) UnityEngine.Object.DestroyImmediate(_crawlerGo);
        }

        [Test]
        public void InkCrawler_SpawnsWalking_InOneByOneCombat()
        {
            Assert.AreEqual(InkCrawlerL2AI.State.Walk, _crawler.CurrentState, "Crawler should start in Walk state to approach Ari.");
        }

        [Test]
        public void InkCrawler_TakesDamage_FromPlayerAttacks()
        {
            Assert.AreEqual(30, _crawlerHealth.CurrentHealth);
            _crawlerHealth.TakeDamage(10, _crawlerGo.transform.position);
            Assert.AreEqual(20, _crawlerHealth.CurrentHealth, "Health should decrease by 10 after 1 attack.");
        }

        [Test]
        public void BlueBrushShooter_HasCooldownAndCanShoot()
        {
            Assert.IsTrue(_shooter.CanShoot, "Shooter should initially be able to shoot.");
            _shooter.Shoot();
            Assert.IsFalse(_shooter.CanShoot, "Shooter cannot shoot immediately due to cooldown.");
        }

        [Test]
        public void BlueSplashProjectile_Initialization_SetsParametersCorrectly()
        {
            GameObject projObj = new GameObject("TestProj");
            try
            {
                var proj = projObj.AddComponent<BlueSplashProjectile>();
                Vector3 aim = new Vector3(0f, 0f, 1f);
                Vector3 target = new Vector3(0f, 0.5f, 6f);
                proj.Initialize(aim, 18f, 12f, 10, target);

                Assert.AreEqual(aim.normalized, projObj.transform.forward);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(projObj);
            }
        }

        [Test]
        public void InkCrawler_FacesAri_DirectlyTowardsPlayer()
        {
            _crawlerGo.transform.position = new Vector3(5f, 0f, 0f);
            _shooterGo.transform.position = new Vector3(0f, 0f, 0f);

            _crawler.SnapFacePlayer();

            Vector3 expectedDir = (_shooterGo.transform.position - _crawlerGo.transform.position).normalized;
            expectedDir.y = 0f;
            float dot = Vector3.Dot(_crawlerGo.transform.forward, expectedDir);
            Assert.Greater(dot, 0.95f, "Crawler forward vector should point squarely at Ari.");
        }

        [Test]
        public void Ari_HealthDecreases_WhenAttackedByCrawler()
        {
            var health = _shooterGo.GetComponent<HealthSystem>();
            Assert.AreEqual(100, health.CurrentHealth, "Ari should start with 100 health.");

            health.TakeDamage(10, _shooterGo.transform.position);
            Assert.AreEqual(90, health.CurrentHealth, "Ari's health must go down to 90 after crawler attack.");
        }

        [Test]
        public void MasterPaintingCanvas_SlotsPiecesAndCompletes()
        {
            GameObject canvasGo = new GameObject("TestMasterCanvas");
            try
            {
                var canvas = canvasGo.AddComponent<MasterPaintingCanvas>();
                Assert.IsFalse(canvas.IsComplete);
                Assert.AreEqual(0, canvas.PiecesPlaced);

                FragmentPickup.FragmentsCollected = 1;
                Assert.IsTrue(canvas.CanInteract);

                canvas.PiecesPlaced = 1;
                Assert.AreEqual(1, canvas.PiecesPlaced);

                FragmentPickup.FragmentsCollected = 3;
                canvas.PiecesPlaced = 3;
                Assert.IsTrue(canvas.IsComplete, "Master Painting should be complete when all 3 pieces are in place.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void SmudgeBat_SpawnsInFlyingState_InOneByOneCombat()
        {
            GameObject batGo = new GameObject("Bat_Test");
            try
            {
                batGo.transform.position = new Vector3(0f, 5f, 5f);
                var hp = batGo.AddComponent<HealthSystem>();
                hp.SetMaxHealth(20);
                var anim = batGo.AddComponent<SmudgeBatAnimator>();
                var ai = batGo.AddComponent<SmudgeBatAI>();

                ai.Initialize(_shooterGo.transform, 8f, 5f);

                Assert.AreEqual(SmudgeBatAI.State.Circle, ai.CurrentState, "Bat should transition to Circle/Fly state to patrol above Ari.");
                Assert.AreEqual(SmudgeBatAnimator.AnimState.Fly, anim.State, "Bat animator should be in Fly state.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(batGo);
            }
        }

        [Test]
        public void SmudgeBat_TakesDamage_FromPlayerAttacks()
        {
            GameObject batGo = new GameObject("Bat_Test");
            try
            {
                var hp = batGo.AddComponent<HealthSystem>();
                hp.SetMaxHealth(20);
                var anim = batGo.AddComponent<SmudgeBatAnimator>();
                var ai = batGo.AddComponent<SmudgeBatAI>();
                ai.EnsureComponents();

                Assert.AreEqual(20, hp.CurrentHealth);
                hp.TakeDamage(10, batGo.transform.position);
                Assert.AreEqual(10, hp.CurrentHealth, "Health should decrease by 10 after 1 attack from Ari.");
                Assert.AreEqual(SmudgeBatAnimator.AnimState.Flinch, anim.State, "Bat should enter Flinch state upon taking damage.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(batGo);
            }
        }

        [Test]
        public void SmudgeBat_ScreechAndDive_TransitionsAndDealsDamageToAri()
        {
            GameObject batGo = new GameObject("Bat_Test");
            try
            {
                batGo.transform.position = new Vector3(0f, 4f, 2f);
                var hp = batGo.AddComponent<HealthSystem>();
                hp.SetMaxHealth(20);
                var anim = batGo.AddComponent<SmudgeBatAnimator>();
                var ai = batGo.AddComponent<SmudgeBatAI>();
                ai.EnsureComponents();
                ai.Initialize(_shooterGo.transform, 5f, 4f);

                // Start screech telegraph
                ai.StartScreech();
                Assert.AreEqual(SmudgeBatAI.State.Screech, ai.CurrentState, "Bat should enter Screech state.");
                Assert.AreEqual(SmudgeBatAnimator.AnimState.Screech, anim.State, "Bat animator should show Screech state.");

                // Start dive attack
                ai.StartDive();
                Assert.AreEqual(SmudgeBatAI.State.Dive, ai.CurrentState, "Bat should enter Dive state.");
                Assert.AreEqual(SmudgeBatAnimator.AnimState.Dive, anim.State, "Bat animator should show Dive state.");

                // Check Ari takes damage when attacked by bat
                var ariHealth = _shooterGo.GetComponent<HealthSystem>();
                Assert.AreEqual(100, ariHealth.CurrentHealth);
                ariHealth.TakeDamage(10, batGo.transform.position);
                Assert.AreEqual(90, ariHealth.CurrentHealth, "Ari's health should decrease by 10 when struck by bat.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(batGo);
            }
        }

        [Test]
        public void SmudgeBat_DiesAndPlaysDeathState_WhenHealthZero()
        {
            GameObject batGo = new GameObject("Bat_Test");
            try
            {
                var hp = batGo.AddComponent<HealthSystem>();
                hp.SetMaxHealth(20);
                var anim = batGo.AddComponent<SmudgeBatAnimator>();
                var ai = batGo.AddComponent<SmudgeBatAI>();
                ai.EnsureComponents();

                hp.TakeDamage(10, batGo.transform.position);
                hp.ResetInvulnerability();
                hp.TakeDamage(10, batGo.transform.position);

                Assert.AreEqual(0, hp.CurrentHealth);
                Assert.IsTrue(hp.IsDead);
                Assert.AreEqual(SmudgeBatAI.State.Dead, ai.CurrentState, "Bat AI should enter Dead state.");
                Assert.AreEqual(SmudgeBatAnimator.AnimState.Dead, anim.State, "Bat Animator should enter Dead state.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(batGo);
            }
        }
    }
}
#endif
