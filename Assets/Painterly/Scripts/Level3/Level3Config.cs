using UnityEngine;

namespace Echoes.Painterly.Level3
{
    [CreateAssetMenu(fileName = "Level3Config", menuName = "Echoes/Level 3 Config")]
    public class Level3Config : ScriptableObject
    {
        [Header("Bubble Shooter Board & Physics")]
        public int evenColumns = 8;
        public int oddColumns = 7;
        public int maxRows = 14;
        public int startingRows = 3;
        public int dangerRow = 11;
        public int targetPopCount = 0; // 0 means must clear full board to complete level
        public float rowPushInterval = 90.0f; // in both modes
        public float bubbleDiameter = 0.85f;
        public float shootSpeed = 16.0f;
        public int dangerDamage = 15;
        public float dangerScreenShake = 0.4f;

        [Header("Bubble Color Palette")]
        public Color blueColor = new Color(0.20f, 0.65f, 1.00f, 1.0f);
        public Color redColor = new Color(0.95f, 0.28f, 0.35f, 1.0f);
        public Color yellowColor = new Color(1.00f, 0.84f, 0.22f, 1.0f);
        public Color greenColor = new Color(0.25f, 0.88f, 0.45f, 1.0f);
        public Color purpleColor = new Color(0.72f, 0.35f, 0.95f, 1.0f);

        [Header("Enemy Waves & Spawner")]
        public float waveInterval = 30.0f;
        public int maxAliveEnemies = 3;
        public float enemyStaggerDelay = 2.0f; // 1-by-1 spawn delay in each wave
        public int enemiesPerWave = 2;
        public float spawnRadius = 12.0f;
        public float monoWarningDistance = 4.0f;

        [Header("Ocean Restoration")]
        public float restoreDuration = 8.0f;
        public Color waterDesaturatedShallow = new Color(0.48f, 0.50f, 0.52f, 0.88f);
        public Color waterDesaturatedDeep = new Color(0.22f, 0.23f, 0.25f, 0.98f);
        public Color waterRestoredShallow = new Color(0.12f, 0.78f, 0.88f, 0.78f);
        public Color waterRestoredDeep = new Color(0.015f, 0.12f, 0.36f, 0.94f);
        public Color fogDesaturatedColor = new Color(0.45f, 0.46f, 0.48f, 1.0f);
        public Color fogRestoredColor = new Color(0.28f, 0.62f, 0.74f, 1.0f);
        public Color ambientDesaturatedSky = new Color(0.38f, 0.40f, 0.42f, 1.0f);
        public Color ambientRestoredSky = new Color(0.55f, 0.78f, 0.98f, 1.0f);

        [Header("Dialogue Lines")]
        public string monoWarningNearEnemy = "Watch out Ari, enemies are close!";
        public string monoOceanRestored = "Look Ari, the vibrant color of the ocean has returned!";

        private static Level3Config _instance;
        public static Level3Config Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<Level3Config>("Level3Config");
                    if (_instance == null)
                    {
                        _instance = CreateInstance<Level3Config>();
                    }
                }
                return _instance;
            }
            set => _instance = value;
        }

        public Color GetColor(BubbleColor color)
        {
            switch (color)
            {
                case BubbleColor.Blue: return blueColor;
                case BubbleColor.Red: return redColor;
                case BubbleColor.Yellow: return yellowColor;
                case BubbleColor.Green: return greenColor;
                case BubbleColor.Purple: return purpleColor;
                default: return Color.clear;
            }
        }
    }
}
