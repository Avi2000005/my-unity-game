using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Echoes.Painterly
{
    [AddComponentMenu("Echoes/Voiceover Manager")]
    public class VoiceoverManager : MonoBehaviour
    {
        private static VoiceoverManager _instance;
        public static VoiceoverManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<VoiceoverManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("VoiceoverManager");
                        _instance = go.AddComponent<VoiceoverManager>();
                    }
                }
                return _instance;
            }
        }

        private AudioSource _audioSource;
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly List<KeyValuePair<string, AudioClip>> _snippetMap = new List<KeyValuePair<string, AudioClip>>();
        private bool _isInitialized = false;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }

        public void Initialize()
        {
            if (_isInitialized) return;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }

            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 0.0f; // 2D clean voiceover
            _audioSource.volume = 1.0f;

            LoadAllVoiceClips();
            _isInitialized = true;
        }

        private void LoadAllVoiceClips()
        {
            _clipCache.Clear();
            _snippetMap.Clear();

            AudioClip[] loaded = Resources.LoadAll<AudioClip>("Audio/Voices");
            if (loaded != null)
            {
                foreach (var clip in loaded)
                {
                    if (clip == null) continue;
                    _clipCache[clip.name] = clip;
                }
            }

            Debug.Log($"[Echoes] VoiceoverManager loaded {_clipCache.Count} voice clips from Resources/Audio/Voices.");

            // Register specific text keywords and key phrases to voice clips
            MapSnippet("Light! I am finally awake", "mono_wake_01");
            MapSnippet("I felt it through the bark", "mono_wake_01");
            MapSnippet("Hello, I am Mono", "mono_wake_01");

            MapSnippet("magic painter's brush", "mono_wake_02");
            MapSnippet("power to restore our world", "mono_wake_02");
            MapSnippet("Fragment of Water", "mono_wake_02");

            MapSnippet("ancient stone wall ahead", "mono_wake_03");
            MapSnippet("restore the village fountain", "mono_wake_03");

            MapSnippet("eastern wall", "mono_look_eastern_wall");
            MapSnippet("bright red over there", "mono_look_eastern_wall");
            MapSnippet("bright blue over there", "mono_look_eastern_wall");

            MapSnippet("Watch out Ari! Ink Crawlers", "mono_crawler_ambush");
            MapSnippet("Ink Crawlers sent by the Color Thief", "mono_crawler_ambush");
            MapSnippet("hold SHIFT to sprint", "mono_crawler_ambush");

            MapSnippet("You got the red fragment", "mono_fragment_collected");
            MapSnippet("bring it to the fountain", "mono_fragment_collected");

            MapSnippet("water has returned to the fountain", "mono_fountain_restored");
            MapSnippet("vibrant color is restored", "mono_fountain_restored");

            // Level 2
            MapSnippet("forest was once full of life", "mono_l2_intro");
            MapSnippet("Follow the marker on the map", "mono_l2_intro");

            MapSnippet("Ink Crawler is approaching", "mono_l2_ambush1_w1");
            MapSnippet("Aim with your mouse and strike it with Key A", "mono_l2_ambush1_w1");

            MapSnippet("Great hit, Ari", "mono_l2_ambush1_w2");
            MapSnippet("crawler is coming from the trees", "mono_l2_ambush1_w2");

            MapSnippet("two down! Here comes the last one", "mono_l2_ambush1_w3");

            MapSnippet("All three crawlers are defeated", "mono_l2_ambush1_clear.mp3");
            MapSnippet("Painting Fragment appeared in the center", "mono_l2_ambush1_clear");

            MapSnippet("Fragment 1 of 3", "mono_l2_frag1_collect");
            MapSnippet("forest remembers a little more color", "mono_l2_frag1_collect");

            MapSnippet("Smudge Bat is swooping", "mono_l2_ambush2_w1");
            MapSnippet("Aim high and strike it when it dives", "mono_l2_ambush2_w1");

            MapSnippet("Another Smudge Bat is descending", "mono_l2_ambush2_w2");
            MapSnippet("screech telegraph", "mono_l2_ambush2_w2");

            MapSnippet("Only one Smudge Bat left", "mono_l2_ambush2_w3");
            MapSnippet("Dodge its swoop", "mono_l2_ambush2_w3");

            MapSnippet("ridge is clear", "mono_l2_ambush2_clear");
            MapSnippet("Puzzle Piece 2 has appeared", "mono_l2_ambush2_clear");

            MapSnippet("Puzzle Piece 2 of 3 collected", "mono_l2_frag2_collect");
            MapSnippet("head west towards the stone ruins", "mono_l2_frag2_collect");

            MapSnippet("Green Color is unlocked", "mono_green_unlocked");
            MapSnippet("forest's vibrant green pigment", "mono_green_unlocked");

            // Level 3
            MapSnippet("We have reached the ocean", "mono_l3_intro_01");
            MapSnippet("Color Thief has drained all vibrant colors from the sea", "mono_l3_intro_01");
            MapSnippet("dushman paas hain", "mono_l3_enemy_warning");
            MapSnippet("enemies are close", "mono_l3_enemy_warning");
            MapSnippet("Watch out Ari, enemies are close", "mono_l3_enemy_warning");
            MapSnippet("samundar ka rang wapas", "mono_l3_ocean_restored");
            MapSnippet("color of the ocean has returned", "mono_l3_ocean_restored");
            MapSnippet("Look Ari, the vibrant color of the ocean has returned", "mono_l3_ocean_restored");
        }

        private void MapSnippet(string phrase, string clipName)
        {
            if (_clipCache.TryGetValue(clipName, out AudioClip clip))
            {
                _snippetMap.Add(new KeyValuePair<string, AudioClip>(CleanText(phrase), clip));
            }
        }

        private static string CleanText(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return Regex.Replace(input.ToLowerInvariant(), @"[^a-z0-9]", "");
        }

        public AudioClip FindClip(string clipNameOrText)
        {
            if (string.IsNullOrEmpty(clipNameOrText)) return null;

            Initialize();

            // 1. Direct name lookup
            if (_clipCache.TryGetValue(clipNameOrText, out AudioClip directClip))
            {
                return directClip;
            }

            // 2. Lookup by clean string matching
            string clean = CleanText(clipNameOrText);
            foreach (var kvp in _snippetMap)
            {
                if (clean.Contains(kvp.Key) || kvp.Key.Contains(clean))
                {
                    return kvp.Value;
                }
            }

            return null;
        }

        public AudioClip PlayVoiceForLine(string speaker, string message, float volume = 1.0f)
        {
            AudioClip clip = FindClip(message);
            if (clip != null)
            {
                PlayClip(clip, volume);
            }
            return clip;
        }

        public AudioClip PlayVoice(string clipNameOrText, float volume = 1.0f)
        {
            AudioClip clip = FindClip(clipNameOrText);
            if (clip != null)
            {
                PlayClip(clip, volume);
            }
            return clip;
        }

        public void PlayClip(AudioClip clip, float volume = 1.0f)
        {
            if (clip == null) return;
            Initialize();

            _audioSource.Stop();
            _audioSource.clip = clip;
            _audioSource.volume = volume;
            _audioSource.Play();
        }

        public void StopVoice()
        {
            if (_audioSource != null && _audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        /// <summary>
        /// Calculates the exact typewriter interval per character so the text finishes
        /// typing at the exact moment the voice actor finishes speaking.
        /// </summary>
        public static float CalculateCharSpeed(AudioClip clip, string text, float fallback = 0.03f)
        {
            if (clip == null || clip.length <= 0.2f || string.IsNullOrEmpty(text))
            {
                return fallback;
            }

            // Leave a small 0.25s cushion at the end of speech so the complete sentence is visible
            float speakDuration = Mathf.Max(0.2f, clip.length - 0.25f);
            return speakDuration / Mathf.Max(1, text.Length);
        }
    }
}
