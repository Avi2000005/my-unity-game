using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly
{
    /// <summary>
    /// CombatAudioManager - Unified audio system for Background Music, Enemy Ambient Loops,
    /// and Prioritized Combat SFX throughout Echoes of the Forgotten Painter.
    /// 
    /// Hierarchy & Rules:
    /// 1. Power Priority: Void Brut (3) > Smudge Bat (2) > Ink Crawler (1).
    ///    When multiple enemies attack, attack sounds do NOT overlap; higher-power attacks take precedence!
    /// 2. Ambient Loops: Plays background presence loops for Crawlers, Bats, and Void Brut while alive,
    ///    stopping/fading out as soon as they are defeated.
    /// 3. Level Music: Automatically manages Main Menu, Level 1, Level 2, and Level 3 background music.
    /// </summary>
    [AddComponentMenu("Echoes/Combat Audio Manager")]
    public class CombatAudioManager : MonoBehaviour
    {
        public enum EnemyPowerLevel
        {
            Crawler = 1,
            Bat = 2,
            VoidBrut = 3
        }

        public static CombatAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        private AudioSource _bgmSource;
        private AudioSource _attackSfxSource;
        private AudioSource _crawlerLoopSource;
        private AudioSource _batLoopSource;
        private AudioSource _voidBrutLoopSource;

        [Header("Music Clips")]
        private AudioClip _bgmMainMenu;
        private AudioClip _bgmLevel1;
        private AudioClip _bgmLevel2;
        private AudioClip _bgmLevel3;

        [Header("Attack SFX Clips")]
        private AudioClip _sfxCrawlerAttack;
        private AudioClip _sfxBatAttack;
        private AudioClip _sfxVoidBrutAttack;

        [Header("Ambient Presence Loop Clips")]
        private AudioClip _loopCrawlerPresence;
        private AudioClip _loopBatPresence;
        private AudioClip _loopVoidBrutPresence;

        // Attack SFX Priority Tracking
        private int _currentAttackPriority = 0;
        private float _priorityLockTimer = 0f;
        private float _lastCrawlerAttackTime = -1f;
        private float _lastBatAttackTime = -1f;
        private float _lastVoidBrutAttackTime = -1f;

        // Presence loop target volumes
        private float _crawlerTargetVol = 0f;
        private float _batTargetVol = 0f;
        private float _voidBrutTargetVol = 0f;

        private string _currentSceneName = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("[CombatAudioManager]");
                Instance = go.AddComponent<CombatAudioManager>();
                DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupAudioSources();
            LoadAudioClips();

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void SetupAudioSources()
        {
            // 1. Background Music Source
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f; // 2D BGM
            _bgmSource.volume = 0.35f;

            // 2. Attack SFX Source (Priority Gate)
            _attackSfxSource = gameObject.AddComponent<AudioSource>();
            _attackSfxSource.playOnAwake = false;
            _attackSfxSource.loop = false;
            _attackSfxSource.spatialBlend = 0f; // Clear audible 2D/global combat audio
            _attackSfxSource.volume = 1.0f;

            // 3. Crawler Presence Loop Source
            _crawlerLoopSource = gameObject.AddComponent<AudioSource>();
            _crawlerLoopSource.playOnAwake = false;
            _crawlerLoopSource.loop = true;
            _crawlerLoopSource.spatialBlend = 0f;
            _crawlerLoopSource.volume = 0f;

            // 4. Bat Presence Loop Source
            _batLoopSource = gameObject.AddComponent<AudioSource>();
            _batLoopSource.playOnAwake = false;
            _batLoopSource.loop = true;
            _batLoopSource.spatialBlend = 0f;
            _batLoopSource.volume = 0f;

            // 5. Void Brut Presence Loop Source
            _voidBrutLoopSource = gameObject.AddComponent<AudioSource>();
            _voidBrutLoopSource.playOnAwake = false;
            _voidBrutLoopSource.loop = true;
            _voidBrutLoopSource.spatialBlend = 0f;
            _voidBrutLoopSource.volume = 0f;
        }

        private void LoadAudioClips()
        {
            // Music
            _bgmMainMenu = Resources.Load<AudioClip>("Audio/Music/bgm_main_menu");
            _bgmLevel1    = Resources.Load<AudioClip>("Audio/Music/bgm_level1");
            _bgmLevel2    = Resources.Load<AudioClip>("Audio/Music/bgm_level2");
            _bgmLevel3    = Resources.Load<AudioClip>("Audio/Music/bgm_level3");

            // Attack SFX
            _sfxCrawlerAttack  = Resources.Load<AudioClip>("Audio/SFX/sfx_crawler_attack");
            _sfxBatAttack      = Resources.Load<AudioClip>("Audio/SFX/sfx_bat_attack");
            _sfxVoidBrutAttack = Resources.Load<AudioClip>("Audio/SFX/sfx_void_brut_attack");

            // Ambient Loops
            _loopCrawlerPresence  = Resources.Load<AudioClip>("Audio/SFX/loop_crawler_presence");
            _loopBatPresence      = Resources.Load<AudioClip>("Audio/SFX/loop_bat_presence");
            _loopVoidBrutPresence = Resources.Load<AudioClip>("Audio/SFX/loop_void_brut_presence");

            if (_loopCrawlerPresence != null) _crawlerLoopSource.clip = _loopCrawlerPresence;
            if (_loopBatPresence != null) _batLoopSource.clip = _loopBatPresence;
            if (_loopVoidBrutPresence != null) _voidBrutLoopSource.clip = _loopVoidBrutPresence;

            Debug.Log("[Echoes] CombatAudioManager successfully loaded all BGM, Attack SFX, and Ambient Loops.");
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _currentSceneName = scene.name;
            Debug.Log($"[Echoes] CombatAudioManager switching to scene: {_currentSceneName}");

            AudioClip targetBgm = null;
            float targetVolume = 0.35f;

            if (_currentSceneName.Equals("MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                targetBgm = _bgmMainMenu;
                targetVolume = 0.40f;
            }
            else if (_currentSceneName.Equals("SampleScene", StringComparison.OrdinalIgnoreCase))
            {
                targetBgm = _bgmLevel1;
                targetVolume = 0.35f;
            }
            else if (_currentSceneName.Equals("Level2", StringComparison.OrdinalIgnoreCase))
            {
                targetBgm = _bgmLevel2;
                targetVolume = 0.35f;
            }
            else if (_currentSceneName.Equals("Level3", StringComparison.OrdinalIgnoreCase))
            {
                targetBgm = _bgmLevel3;
                targetVolume = 0.38f;
            }

            if (targetBgm != null && _bgmSource.clip != targetBgm)
            {
                StartCoroutine(CrossFadeBgmRoutine(targetBgm, targetVolume));
            }

            // Reset attack priority on scene change
            _currentAttackPriority = 0;
            _priorityLockTimer = 0f;
        }

        private IEnumerator CrossFadeBgmRoutine(AudioClip nextClip, float targetVol)
        {
            if (_bgmSource.isPlaying)
            {
                float startVol = _bgmSource.volume;
                for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
                {
                    _bgmSource.volume = Mathf.Lerp(startVol, 0f, t / 0.6f);
                    yield return null;
                }
                _bgmSource.Stop();
            }

            _bgmSource.clip = nextClip;
            _bgmSource.Play();

            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                _bgmSource.volume = Mathf.Lerp(0f, targetVol, t / 0.8f);
                yield return null;
            }
            _bgmSource.volume = targetVol;
        }

        private void Update()
        {
            UpdatePriorityTimers();
            UpdateAmbientPresenceLoops();
        }

        private void UpdatePriorityTimers()
        {
            if (_priorityLockTimer > 0f)
            {
                _priorityLockTimer -= Time.deltaTime;
                if (_priorityLockTimer <= 0f)
                {
                    _currentAttackPriority = 0;
                }
            }
        }

        private void UpdateAmbientPresenceLoops()
        {
            // Do not play monster presence in MainMenu
            if (_currentSceneName.Equals("MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                StopAllPresenceLoops();
                return;
            }

            // 1. Check alive enemy counts
            int crawlerCount = 0;
            int batCount = 0;
            int voidBrutCount = 0;

            // Ink Crawlers (Level 2/3 and Level 1)
            var crawlersL2 = FindObjectsByType<Level2.InkCrawlerL2AI>();
            for (int i = 0; i < crawlersL2.Length; i++)
            {
                if (crawlersL2[i] != null && !crawlersL2[i].IsDead) crawlerCount++;
            }
            var crawlersL1 = FindObjectsByType<InkCrawler>();
            for (int i = 0; i < crawlersL1.Length; i++)
            {
                if (crawlersL1[i] != null && !crawlersL1[i].IsDead) crawlerCount++;
            }

            // Smudge Bats
            var bats = FindObjectsByType<Level2.SmudgeBatAI>();
            for (int i = 0; i < bats.Length; i++)
            {
                if (bats[i] != null && !bats[i].IsDead) batCount++;
            }

            // Void Brut
            var bruts = FindObjectsByType<Level3.VoidBrutAI>();
            for (int i = 0; i < bruts.Length; i++)
            {
                if (bruts[i] != null && !bruts[i].IsDead) voidBrutCount++;
            }

            // Target volumes based on presence & priority
            bool brutAlive = voidBrutCount > 0;
            _voidBrutTargetVol = brutAlive ? 0.42f : 0f;

            // Duck crawler & bat presence slightly when giant Void Brut is active
            _crawlerTargetVol = (crawlerCount > 0) ? (brutAlive ? 0.20f : 0.30f) : 0f;
            _batTargetVol     = (batCount > 0)     ? (brutAlive ? 0.25f : 0.35f) : 0f;

            // Smooth volume interpolation
            SmoothLoopSource(_voidBrutLoopSource, _voidBrutTargetVol);
            SmoothLoopSource(_batLoopSource, _batTargetVol);
            SmoothLoopSource(_crawlerLoopSource, _crawlerTargetVol);
        }

        private void SmoothLoopSource(AudioSource src, float targetVol)
        {
            if (src == null || src.clip == null) return;

            if (targetVol > 0.001f)
            {
                if (!src.isPlaying) src.Play();
                src.volume = Mathf.MoveTowards(src.volume, targetVol, 0.8f * Time.deltaTime);
            }
            else
            {
                if (src.isPlaying)
                {
                    src.volume = Mathf.MoveTowards(src.volume, 0f, 1.2f * Time.deltaTime);
                    if (src.volume <= 0.001f) src.Pause();
                }
            }
        }

        private void StopAllPresenceLoops()
        {
            if (_crawlerLoopSource.isPlaying) _crawlerLoopSource.Stop();
            if (_batLoopSource.isPlaying) _batLoopSource.Stop();
            if (_voidBrutLoopSource.isPlaying) _voidBrutLoopSource.Stop();
        }

        #region Prioritized Enemy Attack Audio System
        /// <summary>
        /// Plays attack audio for an enemy based on the power priority rule:
        /// Void Brut (3) > Smudge Bat (2) > Ink Crawler (1).
        /// When multiple enemies attack, they do not overlap; higher power attacks take precedence!
        /// </summary>
        public static void PlayEnemyAttackSound(EnemyPowerLevel level)
        {
            if (Instance == null)
            {
                AutoInitialize();
            }
            if (Instance != null)
            {
                Instance.TriggerEnemyAttack(level);
            }
        }

        public void TriggerEnemyAttack(EnemyPowerLevel level)
        {
            int priority = (int)level;

            // Priority Gate: If a higher-power enemy is currently roaring/attacking, lower-power sounds CANNOT overlap!
            if (priority < _currentAttackPriority && _priorityLockTimer > 0f)
            {
                // Silently block lower priority sound from drowning out higher power villain
                return;
            }

            float now = Time.time;

            // Anti-spam per enemy type
            if (level == EnemyPowerLevel.Crawler)
            {
                if (now - _lastCrawlerAttackTime < 0.5f) return;
                _lastCrawlerAttackTime = now;
            }
            else if (level == EnemyPowerLevel.Bat)
            {
                if (now - _lastBatAttackTime < 0.7f) return;
                _lastBatAttackTime = now;
            }
            else if (level == EnemyPowerLevel.VoidBrut)
            {
                _lastVoidBrutAttackTime = now;
            }

            AudioClip clip = null;
            float lockDuration = 1.0f;
            float volume = 0.9f;

            switch (level)
            {
                case EnemyPowerLevel.VoidBrut:
                    clip = _sfxVoidBrutAttack;
                    lockDuration = 2.4f; // Epic Dragon Roar window
                    volume = 1.0f;
                    break;

                case EnemyPowerLevel.Bat:
                    clip = _sfxBatAttack;
                    lockDuration = 1.1f; // Bat Attack Swoop window
                    volume = 0.88f;
                    break;

                case EnemyPowerLevel.Crawler:
                    clip = _sfxCrawlerAttack;
                    lockDuration = 0.65f; // Worm Crawl Attack window
                    volume = 0.82f;
                    break;
            }

            if (clip == null) return;

            // If a lower-priority sound is currently playing, interrupt it immediately for the stronger attack!
            if (_attackSfxSource.isPlaying && priority >= _currentAttackPriority)
            {
                _attackSfxSource.Stop();
            }

            _currentAttackPriority = priority;
            _priorityLockTimer = lockDuration;

            _attackSfxSource.clip = clip;
            _attackSfxSource.volume = volume;
            _attackSfxSource.Play();

            Debug.Log($"[Echoes] CombatAudioManager played {level} attack SFX (Priority: {priority}, Lock: {lockDuration:F1}s).");
        }
        #endregion
    }
}
