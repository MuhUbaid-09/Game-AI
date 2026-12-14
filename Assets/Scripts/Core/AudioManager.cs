using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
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
        [SerializeField] private AudioSource uiSfxSource;
        [SerializeField] private AudioSource engineSource;
        [SerializeField] private AudioSource screechSource;

        [Header("Optional Mixer Routing")]
        [SerializeField] private AudioMixerGroup bgmMixerGroup;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;
        [SerializeField] private AudioMixerGroup uiMixerGroup;
        [SerializeField] private AudioMixerGroup vehicleMixerGroup;

        [Header("BGM Clips")]
        [SerializeField] private AudioClip menuBgm;
        [SerializeField] private AudioClip gameplayBgm;
        [SerializeField] private AudioClip rushHourBgm;

        [Header("Vehicle Loop Clips")]
        [SerializeField] private AudioClip engineLoopClip;
        [SerializeField] private AudioClip tireScreechClip;

        [Header("SFX Clips")]
        [SerializeField] private SfxEntry[] sfxEntries;

        [Header("Mixing & Tuning")]
        [SerializeField, Range(0f, 1f)] private float bgmBaseVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float pausedBgmDuckMultiplier = 0.35f;
        [SerializeField] private float bgmFadeSpeed = 3.5f;
        [SerializeField, Range(0f, 1f)] private float engineIdleVolume = 0.14f;
        [SerializeField, Range(0f, 1f)] private float engineMaxVolume = 0.34f;
        [SerializeField] private float engineMinPitch = 0.85f;
        [SerializeField] private float engineMaxPitch = 1.48f;
        [SerializeField, Range(0f, 1f)] private float screechMaxVolume = 0.28f;
        [SerializeField] private float screechFadeSpeed = 10f;

        private readonly Dictionary<string, SfxEntry> _sfxLookup = new Dictionary<string, SfxEntry>();
        private readonly Dictionary<string, AudioClip> _proceduralCache = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastPlayTimeByKey = new Dictionary<string, float>();

        private GameState _currentState = GameState.MainMenu;
        private bool _isRushHourActive;
        private AudioClip _desiredBgmClip;
        private float _targetBgmVolume;

        private bool _vehicleActive;
        private float _vehicleSpeedRatio;
        private bool _vehicleDrifting;
        private CarType _vehicleCarType = CarType.CityCar;
        private float _lastVehicleTelemetryTime = -999f;

        private void Awake()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
                bgmSource.volume = 0f;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.75f;
            }
            if (uiSfxSource == null)
            {
                uiSfxSource = gameObject.AddComponent<AudioSource>();
                uiSfxSource.playOnAwake = false;
                uiSfxSource.volume = 0.75f;
            }
            if (engineSource == null)
            {
                engineSource = gameObject.AddComponent<AudioSource>();
                engineSource.loop = true;
                engineSource.playOnAwake = false;
                engineSource.volume = 0f;
            }
            if (screechSource == null)
            {
                screechSource = gameObject.AddComponent<AudioSource>();
                screechSource.loop = true;
                screechSource.playOnAwake = false;
                screechSource.volume = 0f;
            }

            ApplyMixerGroups();
            RebuildLookup();
        }

        private void Start()
        {
            var gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                HandleGameStateChanged(gm.CurrentState);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnAudioSfxRequested += PlaySfx;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnRushHourStarted += HandleRushHour;
            GameEvents.OnVehicleAudioUpdated += HandleVehicleAudioUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnAudioSfxRequested -= PlaySfx;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnRushHourStarted -= HandleRushHour;
            GameEvents.OnVehicleAudioUpdated -= HandleVehicleAudioUpdated;
            StopVehicleLoopsImmediate();
        }

        private void Update()
        {
            UpdateBgmTransition();
            UpdateVehicleLoops();
        }

        public void PlaySfx(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (!CanPlayKeyWithCooldown(key)) return;

            AudioSource targetSource = IsUiOrBellKey(key) && uiSfxSource != null ? uiSfxSource : sfxSource;
            if (targetSource == null) return;

            float pitch = 1f;
            if (!IsUiOrBellKey(key) && IsPitchJitteredKey(key))
            {
                pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            }
            targetSource.pitch = pitch;

            if (_sfxLookup.TryGetValue(key, out var entry) && entry.clip != null)
            {
                targetSource.PlayOneShot(entry.clip, entry.volume > 0f ? entry.volume : 1f);
                return;
            }

            AudioClip fallback = GetOrCreateProceduralClip(key);
            if (fallback != null)
            {
                float fallbackVol = key == "CarDoor" ? 0.16f : 0.35f;
                targetSource.PlayOneShot(fallback, fallbackVol);
            }
        }

        private void HandleVehicleAudioUpdated(bool active, float speedRatio01, bool isDrifting, CarType carType)
        {
            _vehicleActive = active;
            _vehicleSpeedRatio = Mathf.Clamp01(speedRatio01);
            _vehicleDrifting = active && isDrifting;
            _vehicleCarType = carType;
            if (active)
            {
                _lastVehicleTelemetryTime = Time.unscaledTime;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            _currentState = state;

            if (state == GameState.MainMenu ||
                state == GameState.ShiftIntro ||
                state == GameState.ShiftSummary ||
                state == GameState.GameOver ||
                state == GameState.Victory)
            {
                _isRushHourActive = false;
            }

            if (state != GameState.ShiftActive)
            {
                _vehicleActive = false;
                _vehicleDrifting = false;
                _vehicleSpeedRatio = 0f;
                StopVehicleLoopsImmediate();
            }

            if (bgmSource == null) return;

            switch (state)
            {
                case GameState.MainMenu:
                case GameState.ShiftSummary:
                case GameState.UpgradeShop:
                    _desiredBgmClip = menuBgm;
                    _targetBgmVolume = _desiredBgmClip != null ? bgmBaseVolume : 0f;
                    break;

                case GameState.ShiftActive:
                    _desiredBgmClip = (_isRushHourActive && rushHourBgm != null) ? rushHourBgm : gameplayBgm;
                    _targetBgmVolume = _desiredBgmClip != null ? bgmBaseVolume : 0f;
                    break;

                case GameState.Paused:
                    _targetBgmVolume = bgmSource.clip != null ? bgmBaseVolume * pausedBgmDuckMultiplier : 0f;
                    break;

                case GameState.ShiftIntro:
                case GameState.GameOver:
                case GameState.Victory:
                default:
                    _desiredBgmClip = null;
                    _targetBgmVolume = 0f;
                    break;
            }
        }

        private void HandleRushHour()
        {
            _isRushHourActive = true;
            if (_currentState == GameState.ShiftActive && rushHourBgm != null)
            {
                _desiredBgmClip = rushHourBgm;
                _targetBgmVolume = bgmBaseVolume;
            }
        }

        private void UpdateBgmTransition()
        {
            if (bgmSource == null) return;

            float dt = Time.unscaledDeltaTime;

            if (_desiredBgmClip == null)
            {
                if (bgmSource.isPlaying)
                {
                    bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, 0f, dt * bgmFadeSpeed);
                    if (bgmSource.volume <= 0.004f)
                    {
                        bgmSource.Stop();
                        bgmSource.clip = null;
                    }
                }
                return;
            }

            if (bgmSource.clip != _desiredBgmClip)
            {
                if (bgmSource.isPlaying && bgmSource.volume > 0.01f)
                {
                    bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, 0f, dt * bgmFadeSpeed * 2.5f);
                    return;
                }

                bgmSource.clip = _desiredBgmClip;
                bgmSource.volume = 0f;
                bgmSource.Play();
            }
            else if (!bgmSource.isPlaying && _targetBgmVolume > 0f)
            {
                bgmSource.Play();
            }

            bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, _targetBgmVolume, dt * bgmFadeSpeed);
        }

        private void UpdateVehicleLoops()
        {
            if (_vehicleActive && Time.unscaledTime - _lastVehicleTelemetryTime > 0.15f)
            {
                _vehicleActive = false;
                _vehicleDrifting = false;
                _vehicleSpeedRatio = 0f;
            }

            bool allowVehicleAudio = _currentState == GameState.ShiftActive && Time.timeScale > 0f && _vehicleActive;
            if (!allowVehicleAudio)
            {
                StopVehicleLoopsImmediate();
                return;
            }

            float dt = Time.deltaTime;

            if (engineSource != null && engineLoopClip != null)
            {
                if (engineSource.clip != engineLoopClip)
                {
                    engineSource.clip = engineLoopClip;
                }
                if (!engineSource.isPlaying)
                {
                    engineSource.volume = 0f;
                    engineSource.Play();
                }

                float carPitchScale = _vehicleCarType switch
                {
                    CarType.Sport => 1.12f,
                    CarType.SUV => 0.86f,
                    _ => 1.0f
                };

                float targetPitch = Mathf.Lerp(engineMinPitch, engineMaxPitch, _vehicleSpeedRatio) * carPitchScale;
                float targetVol = Mathf.Lerp(engineIdleVolume, engineMaxVolume, _vehicleSpeedRatio);
                engineSource.pitch = Mathf.MoveTowards(engineSource.pitch, targetPitch, dt * 6f);
                engineSource.volume = Mathf.MoveTowards(engineSource.volume, targetVol, dt * 4f);
            }

            if (screechSource != null && tireScreechClip != null)
            {
                float targetScreechVol = _vehicleDrifting
                    ? screechMaxVolume * Mathf.Clamp01(0.45f + _vehicleSpeedRatio * 0.55f)
                    : 0f;

                if (targetScreechVol > 0.005f)
                {
                    if (screechSource.clip != tireScreechClip)
                    {
                        screechSource.clip = tireScreechClip;
                    }
                    if (!screechSource.isPlaying)
                    {
                        screechSource.volume = 0f;
                        screechSource.Play();
                    }
                }

                screechSource.volume = Mathf.MoveTowards(screechSource.volume, targetScreechVol, dt * screechFadeSpeed);
                if (!_vehicleDrifting && screechSource.volume <= 0.002f && screechSource.isPlaying)
                {
                    screechSource.Stop();
                }
            }
        }

        private void StopVehicleLoopsImmediate()
        {
            if (engineSource != null)
            {
                engineSource.volume = 0f;
                if (engineSource.isPlaying) engineSource.Stop();
            }
            if (screechSource != null)
            {
                screechSource.volume = 0f;
                if (screechSource.isPlaying) screechSource.Stop();
            }
        }

        private bool CanPlayKeyWithCooldown(string key)
        {
            float cooldown = key switch
            {
                "NPCHonk" => 0.40f,
                "CrashLight" or "CrashHeavy" or "Crash" => 0.10f,
                "UIError" => 0.25f,
                "UIClick" => 0.04f,
                _ => 0f
            };

            if (cooldown <= 0f) return true;

            float now = Time.unscaledTime;
            if (_lastPlayTimeByKey.TryGetValue(key, out float lastTime) && (now - lastTime) < cooldown)
            {
                return false;
            }

            _lastPlayTimeByKey[key] = now;
            return true;
        }

        private static bool IsUiOrBellKey(string key)
        {
            return key == "UIClick" ||
                   key == "UIError" ||
                   key == "UpgradeBuy" ||
                   key == "ShiftStartBell" ||
                   key == "RushHourBell" ||
                   key == "ShiftEndBell" ||
                   key == "ParkClink" ||
                   key == "TipKaching" ||
                   key == "StarLost" ||
                   key == "Victory" ||
                   key == "GameOver";
        }

        private static bool IsPitchJitteredKey(string key)
        {
            return key == "NPCHonk" || key == "CrashLight" || key == "CrashHeavy" || key == "Crash";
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
                "UIClick" => (760f, 920f, 0.05f, false),
                "UIError" => (240f, 150f, 0.16f, false),
                "CarDoor" => (180f, 95f, 0.09f, false),
                "Crash" or "CrashLight" => (160f, 65f, 0.16f, true),
                "CrashHeavy" => (135f, 45f, 0.24f, true),
                "NPCHonk" => (410f, 395f, 0.22f, false),
                "StarLost" => (380f, 160f, 0.28f, false),
                "ShiftStartBell" => (1046f, 1046f, 0.25f, false),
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

        private void ApplyMixerGroups()
        {
            if (bgmSource != null && bgmMixerGroup != null) bgmSource.outputAudioMixerGroup = bgmMixerGroup;
            if (sfxSource != null && sfxMixerGroup != null) sfxSource.outputAudioMixerGroup = sfxMixerGroup;
            if (uiSfxSource != null && uiMixerGroup != null) uiSfxSource.outputAudioMixerGroup = uiMixerGroup;
            if (engineSource != null && vehicleMixerGroup != null) engineSource.outputAudioMixerGroup = vehicleMixerGroup;
            if (screechSource != null && vehicleMixerGroup != null) screechSource.outputAudioMixerGroup = vehicleMixerGroup;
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
