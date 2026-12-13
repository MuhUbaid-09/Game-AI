using System;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    public class ShiftManager : MonoBehaviour
    {
        public ShiftConfigSO ActiveShift { get; private set; }
        public float RemainingTime { get; private set; }
        public bool IsShiftRunning { get; private set; }
        public bool IsRushHour { get; private set; }

        public event Action<CarType, GuestType> OnSpawnGuestCarRequested;
        public event Action OnSpawnNPCTrafficRequested;
        public event Action OnShiftTimeExpired;

        private float _guestSpawnTimer;
        private float _npcSpawnTimer;
        private bool _hasSpawnedFirstCar;

        public void BeginShift(ShiftConfigSO config)
        {
            ActiveShift = config;
            RemainingTime = config != null ? config.durationSec : 150f;
            IsShiftRunning = true;
            IsRushHour = false;
            _hasSpawnedFirstCar = false;
            _guestSpawnTimer = 1.0f; // First guest arrives quickly after shift start
            _npcSpawnTimer = config != null && config.npcTrafficActive ? 1.5f : 999f;

            GameEvents.RaiseShiftStarted(ActiveShift);
            GameEvents.RaiseShiftTimerUpdated(RemainingTime, ActiveShift != null ? ActiveShift.durationSec : 150f);
        }

        public void StopShift()
        {
            IsShiftRunning = false;
        }

        private void Update()
        {
            if (!IsShiftRunning || ActiveShift == null) return;

            float dt = Time.deltaTime;
            RemainingTime = Mathf.Max(0f, RemainingTime - dt);
            GameEvents.RaiseShiftTimerUpdated(RemainingTime, ActiveShift.durationSec);

            if (!IsRushHour && RemainingTime <= ActiveShift.rushHourRemainingSec)
            {
                IsRushHour = true;
                GameEvents.RaiseRushHourStarted();
                GameEvents.RaiseAudioSfx("RushHourBell");
            }

            if (RemainingTime <= 0f)
            {
                IsShiftRunning = false;
                OnShiftTimeExpired?.Invoke();
                return;
            }

            UpdateGuestSpawning(dt);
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

            OnSpawnGuestCarRequested?.Invoke(carType, guestType);

            float speedUp = IsRushHour ? 0.8f : 1.0f;
            float interval = UnityEngine.Random.Range(ActiveShift.spawnIntervalMin, ActiveShift.spawnIntervalMax) * speedUp;
            _guestSpawnTimer = _hasSpawnedFirstCar ? Mathf.Max(2.5f, interval) : interval;
            _hasSpawnedFirstCar = true;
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
