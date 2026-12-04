using UnityEngine;

namespace Echoes.Painterly
{
    /// <summary>
    /// Handles persistent progress: unlocked levels, collected colors, audio settings.
    /// </summary>
    public static class GameSaveManager
    {
        private const string KEY_HIGHEST_LEVEL = "Echoes_HighestUnlockedLevel";
        private const string KEY_MUSIC_VOL = "Echoes_MusicVolume";
        private const string KEY_SFX_VOL = "Echoes_SFXVolume";
        private const string KEY_MUTED = "Echoes_IsMuted";
        private const string KEY_RED_COLOR = "Echoes_RedColorCollected";
        private const string KEY_GREEN_COLOR = "Echoes_GreenColorCollected";
        private const string KEY_BLUE_COLOR = "Echoes_BlueColorCollected";

        public static int HighestUnlockedLevel
        {
            get => PlayerPrefs.GetInt(KEY_HIGHEST_LEVEL, 1); // Default Level 1 is unlocked
            set
            {
                PlayerPrefs.SetInt(KEY_HIGHEST_LEVEL, Mathf.Max(1, value));
                PlayerPrefs.Save();
            }
        }

        public static bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber <= HighestUnlockedLevel;
        }

        public static void UnlockLevel(int levelNumber)
        {
            if (levelNumber > HighestUnlockedLevel)
            {
                HighestUnlockedLevel = levelNumber;
            }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KEY_MUSIC_VOL, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(KEY_MUSIC_VOL, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                ApplyAudio();
            }
        }

        public static float SFXVolume
        {
            get => PlayerPrefs.GetFloat(KEY_SFX_VOL, 0.85f);
            set
            {
                PlayerPrefs.SetFloat(KEY_SFX_VOL, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(KEY_MUTED, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KEY_MUTED, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyAudio();
            }
        }

        public static bool HasRedColor
        {
            get => PlayerPrefs.GetInt(KEY_RED_COLOR, 1) == 1;
            set => PlayerPrefs.SetInt(KEY_RED_COLOR, value ? 1 : 0);
        }

        public static bool HasGreenColor
        {
            get => PlayerPrefs.GetInt(KEY_GREEN_COLOR, 1) == 1;
            set => PlayerPrefs.SetInt(KEY_GREEN_COLOR, value ? 1 : 0);
        }

        public static bool HasBlueColor
        {
            get => PlayerPrefs.GetInt(KEY_BLUE_COLOR, 1) == 1;
            set => PlayerPrefs.SetInt(KEY_BLUE_COLOR, value ? 1 : 0);
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = IsMuted ? 0f : MusicVolume;
        }

        public static void UnlockAllLevelsForTesting()
        {
            HighestUnlockedLevel = 3;
            HasRedColor = true;
            HasGreenColor = true;
            HasBlueColor = true;
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            HighestUnlockedLevel = 1;
            PlayerPrefs.Save();
        }
    }
}
