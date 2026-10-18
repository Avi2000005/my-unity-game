#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using Echoes.Painterly;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Editor.Tests
{
    [TestFixture]
    public class Level1CombatTests
    {
        private GameObject _ariGo;
        private AriMover _ari;
        private GameObject _crawlerGo1;
        private InkCrawler _crawler1;
        private GameObject _crawlerGo2;
        private InkCrawler _crawler2;

        [SetUp]
        public void SetUp()
        {
            _ariGo = new GameObject("Ari");
            _ariGo.tag = "Player";
            _ariGo.transform.position = Vector3.zero;
            _ari = _ariGo.AddComponent<AriMover>();
            _ariGo.AddComponent<AriHealth>();

            _crawlerGo1 = new GameObject("Beat5_Crawler_A");
            _crawlerGo1.transform.position = new Vector3(0f, 0f, 2.5f);
            var col1 = _crawlerGo1.AddComponent<CapsuleCollider>();
            col1.radius = 0.34f;
            col1.height = 0.96f;
            _crawler1 = _crawlerGo1.AddComponent<InkCrawler>();

            _crawlerGo2 = new GameObject("Beat5_Crawler_B");
            _crawlerGo2.transform.position = new Vector3(0.2f, 0f, 2.5f); // Very close
            var col2 = _crawlerGo2.AddComponent<CapsuleCollider>();
            col2.radius = 0.34f;
            col2.height = 0.96f;
            _crawler2 = _crawlerGo2.AddComponent<InkCrawler>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ariGo != null) Object.DestroyImmediate(_ariGo);
            if (_crawlerGo1 != null) Object.DestroyImmediate(_crawlerGo1);
            if (_crawlerGo2 != null) Object.DestroyImmediate(_crawlerGo2);
        }

        [Test]
        public void ColourFragment_Prompt_DisplaysCorrectText()
        {
            GameObject fragGo = new GameObject("TestColourFragment");
            try
            {
                var frag = fragGo.AddComponent<ColourFragment>();
                Assert.AreEqual("Press E to take that fragment", frag.Prompt, "ColourFragment prompt must be 'Press E to take that fragment'");
            }
            finally
            {
                Object.DestroyImmediate(fragGo);
            }
        }

        [Test]
        public void ColourFragment_IsRedColor_InLevel1()
        {
            Assert.Greater(AriHudOverlay.FragmentRed.r, 0.8f, "Fragment red channel must be vibrant red");
            Assert.Less(AriHudOverlay.FragmentRed.b, 0.4f, "Fragment blue channel must be low for red color");
        }

        [Test]
        public void FountainFix_Prompt_DisplaysCorrectText_WhenCarryingFragment()
        {
            GameObject fountGo = new GameObject("TestFountainFix");
            try
            {
                var fount = fountGo.AddComponent<FountainFix>();
                AriHudOverlay.CarryingFragment = true;
                Assert.AreEqual("Press E to set fragment in fountain", fount.Prompt, "FountainFix prompt when carrying fragment must be 'Press E to set fragment in fountain'");
            }
            finally
            {
                AriHudOverlay.CarryingFragment = false;
                Object.DestroyImmediate(fountGo);
            }
        }

        [Test]
        public void InkCrawler_DoesNotSlidePhysically_DuringAttack()
        {
            _crawler1.Aggro();
            Vector3 beforeAttackPos = _crawlerGo1.transform.position;
            
            // Invoke Attack
            _crawler1.SendMessage("BeginMagicAttack", SendMessageOptions.DontRequireReceiver);
            
            // Advance by delta
            _crawler1.SendMessage("Lunging", 0.1f, SendMessageOptions.DontRequireReceiver);

            Assert.AreEqual(beforeAttackPos.x, _crawlerGo1.transform.position.x, 0.01f, "Crawler should not slide physically across ground when casting ink magic");
            Assert.AreEqual(beforeAttackPos.z, _crawlerGo1.transform.position.z, 0.01f, "Crawler should not slide physically across ground when casting ink magic");
        }

        [Test]
        public void InkCrawler_FiresInkSplashProjectile_OnMagicAttack()
        {
            _crawler1.Aggro();
            _crawler1.SendMessage("BeginMagicAttack", SendMessageOptions.DontRequireReceiver);

            int projCountBefore = Object.FindObjectsByType<InkSplashProjectile>().Length;

            // Trigger projectile cast at ~0.3s
            _crawler1.SendMessage("Lunging", 0.35f, SendMessageOptions.DontRequireReceiver);

            int projCountAfter = Object.FindObjectsByType<InkSplashProjectile>().Length;
            Assert.Greater(projCountAfter, projCountBefore, "InkCrawler must launch InkSplashProjectile when attacking through ink magic");

            // Clean up spawned projectiles
            foreach (var p in Object.FindObjectsByType<InkSplashProjectile>())
            {
                Object.DestroyImmediate(p.gameObject);
            }
        }

        [Test]
        public void InkCrawlers_RepelEachOther_ToPreventOverlapping()
        {
            // Position them at nearly the same point
            _crawlerGo1.transform.position = new Vector3(0f, 0f, 5f);
            _crawlerGo2.transform.position = new Vector3(0.1f, 0f, 5f);

            _crawler1.Aggro();
            _crawler2.Aggro();

            // Run a few Closing simulation steps
            for (int i = 0; i < 5; i++)
            {
                _crawler1.SendMessage("Closing", 0.05f, SendMessageOptions.DontRequireReceiver);
                _crawler2.SendMessage("Closing", 0.05f, SendMessageOptions.DontRequireReceiver);
            }

            float distanceBetweenCrawlers = Vector3.Distance(_crawlerGo1.transform.position, _crawlerGo2.transform.position);
            Assert.Greater(distanceBetweenCrawlers, 0.2f, "Crawlers must push away from each other so they do not overlap into one");
        }
    }
}
#endif
