using System;
using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        public struct SfxEntry
        {
            public string key;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [Header("Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("BGM Clips")]
        [SerializeField] private AudioClip menuBgm;
        [SerializeField] private AudioClip gameplayBgm;
        [SerializeField] private AudioClip rushHourBgm;

        [Header("SFX Clips")]
        [SerializeField] private SfxEntry[] sfxEntries;

        private readonly Dictionary<string, SfxEntry> _sfxLookup = new Dictionary<string, SfxEntry>();
        private readonly Dictionary<string, AudioClip> _proceduralCache = new Dictionary<string, AudioClip>();

        private void Awake()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.volume = 0.35f;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.7f;
            }

            RebuildLookup();
        }

        private void OnEnable()
        {
            GameEvents.OnAudioSfxRequested += PlaySfx;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnRushHourStarted += HandleRushHour;
        }

        private void OnDisable()
        {
            GameEvents.OnAudioSfxRequested -= PlaySfx;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnRushHourStarted -= HandleRushHour;
        }

        public void PlaySfx(string key)
        {
            if (string.IsNullOrEmpty(key) || sfxSource == null) return;

            if (_sfxLookup.TryGetValue(key, out var entry) && entry.clip != null)
            {
                sfxSource.PlayOneShot(entry.clip, entry.volume > 0f ? entry.volume : 1f);
                return;
            }

            AudioClip fallback = GetOrCreateProceduralClip(key);
            if (fallback != null)
            {
                sfxSource.PlayOneShot(fallback, 0.35f);
            }
        }

        private AudioClip GetOrCreateProceduralClip(string key)
        {
            if (_proceduralCache.TryGetValue(key, out AudioClip cached))
                return cached;

            (float freqStart, float freqEnd, float duration, bool noise) spec = key switch
            {
                "KeyPickup" => (880f, 1320f, 0.12f, false),
                "ParkClink" => (1046f, 1568f, 0.15f, false),
                "TipKaching" => (987f, 1760f, 0.22f, false),
                "UpgradeBuy" => (523f, 1046f, 0.22f, false),
                "CarDoor" => (180f, 95f, 0.09f, false),
                "Crash" => (160f, 55f, 0.18f, true),
                "NPCHonk" => (410f, 395f, 0.22f, false),
                "StarLost" => (380f, 160f, 0.28f, false),
                "RushHourBell" => (1200f, 1200f, 0.25f, false),
                "ShiftEndBell" => (1320f, 988f, 0.35f, false),
                "Victory" => (523f, 1568f, 0.40f, false),
                "GameOver" => (300f, 110f, 0.45f, false),
                _ => (660f, 720f, 0.06f, false)
            };

            const int sampleRate = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * spec.duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = 1f - t;
                float freq = Mathf.Lerp(spec.freqStart, spec.freqEnd, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float tone = Mathf.Sin(phase);
                if (spec.noise)
                {
                    float n = Mathf.Sin(i * 12.9898f) * 43758.5453f;
                    n = (n - Mathf.Floor(n)) * 2f - 1f;
                    tone = Mathf.Lerp(tone, n, 0.65f);
                }
                data[i] = tone * env;
            }

            AudioClip clip = AudioClip.Create($"Proc_{key}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            _proceduralCache[key] = clip;
            return clip;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (bgmSource == null) return;

            AudioClip desired = state switch
            {
                GameState.ShiftActive => gameplayBgm,
                GameState.MainMenu or GameState.UpgradeShop or GameState.ShiftSummary => menuBgm,
                _ => null
            };

            if (desired != null && bgmSource.clip != desired)
            {
                bgmSource.clip = desired;
                bgmSource.Play();
            }
        }

        private void HandleRushHour()
        {
            if (bgmSource != null && rushHourBgm != null && bgmSource.clip != rushHourBgm)
            {
                bgmSource.clip = rushHourBgm;
                bgmSource.Play();
            }
        }

        private void RebuildLookup()
        {
            _sfxLookup.Clear();
            if (sfxEntries == null) return;
            foreach (var entry in sfxEntries)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    _sfxLookup[entry.key] = entry;
            }
        }
    }
}
