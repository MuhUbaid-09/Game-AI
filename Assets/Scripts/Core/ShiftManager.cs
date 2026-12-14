using System;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    public class ShiftManager : MonoBehaviour
    {
        public ShiftConfigSO ActiveShift { get; private set; }
        public float ElapsedWaveTime { get; private set; }
        public float RemainingTime { get; private set; }
        public bool IsShiftRunning { get; private set; }
        public bool IsRushHour { get; private set; }

        public int TotalGuestsInWave { get; private set; }
        public int SpawnedGuests { get; private set; }
        public int ResolvedGuests { get; private set; }
        public int ActiveGuests => Mathf.Max(0, SpawnedGuests - ResolvedGuests);
        public bool IsSpawningComplete => SpawnedGuests >= TotalGuestsInWave;

        public event Action<CarType, GuestType> OnSpawnGuestCarRequested;
        public event Action OnSpawnNPCTrafficRequested;
        public event Action OnShiftTimeExpired;
        public event Action OnWaveCompleted;

        private float _guestSpawnTimer;
        private float _npcSpawnTimer;
        private bool _hasSpawnedFirstCar;

        public void BeginShift(ShiftConfigSO config)
        {
            ActiveShift = config;
            TotalGuestsInWave = config != null ? Mathf.Max(1, config.totalGuests) : 5;
            SpawnedGuests = 0;
            ResolvedGuests = 0;
            ElapsedWaveTime = 0f;
            RemainingTime = config != null ? config.durationSec : 150f;
            IsShiftRunning = true;
            IsRushHour = false;
            _hasSpawnedFirstCar = false;
            _guestSpawnTimer = 1.0f; // First guest arrives quickly after wave start
            _npcSpawnTimer = config != null && config.npcTrafficActive ? 1.5f : 999f;

            GameEvents.RaiseShiftStarted(ActiveShift);
            GameEvents.RaiseWaveProgressUpdated(ResolvedGuests, TotalGuestsInWave, ActiveGuests);
            GameEvents.RaiseShiftTimerUpdated(RemainingTime, ActiveShift != null ? ActiveShift.durationSec : 150f);
        }

        public void StopShift()
        {
            IsShiftRunning = false;
        }

        public void NotifyGuestSpawned()
        {
            if (!IsShiftRunning || ActiveShift == null) return;
            SpawnedGuests = Mathf.Min(TotalGuestsInWave, SpawnedGuests + 1);

            int remainingToSpawn = Mathf.Max(0, TotalGuestsInWave - SpawnedGuests);
            int rushThreshold = Mathf.Max(1, Mathf.CeilToInt(TotalGuestsInWave * ActiveShift.rushHourTriggerRatio));
            if (!IsRushHour && TotalGuestsInWave > 1 && remainingToSpawn > 0 && remainingToSpawn <= rushThreshold)
            {
                IsRushHour = true;
                GameEvents.RaiseRushHourStarted();
                GameEvents.RaiseAudioSfx("RushHourBell");
            }

            GameEvents.RaiseWaveProgressUpdated(ResolvedGuests, TotalGuestsInWave, ActiveGuests);
        }

        public void DeferGuestSpawn(float retryDelaySec = 1.0f)
        {
            _guestSpawnTimer = Mathf.Max(0.25f, retryDelaySec);
        }

        public void NotifyGuestResolved()
        {
            if (!IsShiftRunning) return;
            ResolvedGuests = Mathf.Min(TotalGuestsInWave, ResolvedGuests + 1);
            GameEvents.RaiseWaveProgressUpdated(ResolvedGuests, TotalGuestsInWave, ActiveGuests);

            if (IsSpawningComplete && ActiveGuests <= 0)
            {
                CompleteWave();
            }
        }

        private void CompleteWave()
        {
            if (!IsShiftRunning) return;
            IsShiftRunning = false;
            OnWaveCompleted?.Invoke();
            OnShiftTimeExpired?.Invoke();
        }

        private void Update()
        {
            if (!IsShiftRunning || ActiveShift == null) return;

            float dt = Time.deltaTime;
            ElapsedWaveTime += dt;

            if (!IsSpawningComplete)
            {
                UpdateGuestSpawning(dt);
            }

            UpdateNPCSpawning(dt);
        }

        private void UpdateGuestSpawning(float dt)
        {
            _guestSpawnTimer -= dt;
            if (_guestSpawnTimer > 0f) return;

            var allowed = ActiveShift.allowedCarTypes;
            CarType carType = (allowed != null && allowed.Length > 0)
                ? allowed[UnityEngine.Random.Range(0, allowed.Length)]
                : CarType.CityCar;

            GuestType guestType = UnityEngine.Random.value < ActiveShift.vipChance
                ? GuestType.VIP
                : GuestType.Normal;

            float speedUp = IsRushHour ? 0.78f : 1.0f;
            float interval = UnityEngine.Random.Range(ActiveShift.spawnIntervalMin, ActiveShift.spawnIntervalMax) * speedUp;
            _guestSpawnTimer = _hasSpawnedFirstCar ? Mathf.Max(2.5f, interval) : interval;
            _hasSpawnedFirstCar = true;

            OnSpawnGuestCarRequested?.Invoke(carType, guestType);
        }

        private void UpdateNPCSpawning(float dt)
        {
            if (!ActiveShift.npcTrafficActive) return;

            _npcSpawnTimer -= dt;
            if (_npcSpawnTimer > 0f) return;

            OnSpawnNPCTrafficRequested?.Invoke();
            _npcSpawnTimer = UnityEngine.Random.Range(ActiveShift.npcSpawnIntervalMin, ActiveShift.npcSpawnIntervalMax);
        }
    }
}
