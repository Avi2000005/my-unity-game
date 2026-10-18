using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [CreateAssetMenu(fileName = "Level2Config", menuName = "Echoes/Level 2 Config")]
    public class Level2Config : ScriptableObject
    {
        [Header("Blue Splash Combat")]
        public float splashSpeed = 18f;
        public float splashRange = 12f;
        public int splashDamage = 10;
        public float splashCooldown = 0.55f;
        public float maxAimUpAngle = 65f;
        public float maxAimDownAngle = 45f;
        public float aimAssistConeAngle = 20f;

        [Header("Ari Player Stats")]
        public int ariMaxHealth = 100;
        public float ariInvulnerabilityDuration = 0.5f;

        [Header("Ink Crawler")]
        public int crawlerMaxHealth = 30; // 3 hits
        public float crawlerSurroundDistance = 3.5f;
        public float crawlerTelegraphSeconds = 0.8f;
        public float crawlerDashSpeed = 12f;
        public float crawlerDashDistance = 6f;
        public int crawlerDashDamage = 10;
        public float crawlerDashCooldown = 2.5f;

        [Header("Smudge Bat Combat")]
        public int batMaxHealth = 20; // 2 hits
        public int batDiveDamage = 8;
        public float batScreechSeconds = 1.0f;
        public float batShadowLockDelay = 0.5f;
        public float batRecoverVulnerableSeconds = 1.5f;
        public float batOrbitMinHeight = 4.0f;
        public float batOrbitMaxHeight = 7.0f;
        public float batDiveSpeed = 16f;
        public float batClimbSpeed = 9f;
        public float batOrbitSpeed = 2.5f;
        public float minBetweenDives = 1.5f;
        public float batMissCooldown = 3.0f;
        public int[] batWaveSizes = new int[] { 3, 4, 5 };
        public float batWaveBreakSeconds = 3.0f;

        [Header("World Locations (Relative to Start)")]
        public Vector3 startClearingPos = new Vector3(0f, 0f, 0f);
        public Vector3 ambush1Pos = new Vector3(0f, 0f, 150f);
        public Vector3 ambush2Pos = new Vector3(60f, 0f, 350f);
        public Vector3 paintingRuinsPos = new Vector3(-50f, 0f, 530f);
        public Vector3 mangoGrovePos = new Vector3(30f, 0f, 780f);

        [Header("Living Painting Animation")]
        public float desaturationTransitionSeconds = 3.0f;
        public float gardenerBreatheCycle = 4.0f;
        public float gardenerBreatheScale = 0.025f;
        public float canSwayAngle = 4.0f;
        public float leavesSwaySpeed = 1.4f;
        public float fireflyDriftSpeed = 0.8f;
        public float parallaxFactor = 0.08f;

        [Header("World Restoration")]
        public float worldRestoreDuration = 6.0f;
        public Color frozenWorldColor = new Color(0.72f, 0.82f, 0.95f);
        public Color restoredWorldColor = new Color(0.35f, 0.88f, 0.45f);

        private static Level2Config _instance;
        public static Level2Config Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<Level2Config>("Level2Config");
                    if (_instance == null)
                    {
                        _instance = CreateInstance<Level2Config>();
                    }
                }
                return _instance;
            }
            set => _instance = value;
        }
    }
}
