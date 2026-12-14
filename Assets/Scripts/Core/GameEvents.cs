using System;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    public static class GameEvents
    {
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<ShiftConfigSO> OnShiftStarted;
        public static event Action<float, float> OnShiftTimerUpdated;
        public static event Action<int, int, int> OnWaveProgressUpdated;
        public static event Action OnRushHourStarted;

        public static event Action<int, int> OnMoneyChanged;
        public static event Action<int, int> OnStarsChanged;

        public static event Action<GuestType, bool, int, Vector3> OnCarParked;
        public static event Action<GuestType, float, int, bool, Vector3> OnCarPickedUp;
        public static event Action<float, float, Vector3> OnCarDamaged;
        public static event Action<GuestMode, string, Vector3> OnGuestRageQuit;
        public static event Action<Vector3> OnNPCAngry;
        public static event Action<bool> OnLobbyOverflowChanged;

        public static event Action<string, Color, Vector3> OnFloatingTextRequested;
        public static event Action<Transform, Rigidbody2D> OnCameraTargetChanged;
        public static event Action<float, float> OnCameraShakeRequested;
        public static event Action<string> OnAudioSfxRequested;
        public static event Action<bool, float, bool, CarType> OnVehicleAudioUpdated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAll()
        {
            OnGameStateChanged = null;
            OnShiftStarted = null;
            OnShiftTimerUpdated = null;
            OnWaveProgressUpdated = null;
            OnRushHourStarted = null;
            OnMoneyChanged = null;
            OnStarsChanged = null;
            OnCarParked = null;
            OnCarPickedUp = null;
            OnCarDamaged = null;
            OnGuestRageQuit = null;
            OnNPCAngry = null;
            OnLobbyOverflowChanged = null;
            OnFloatingTextRequested = null;
            OnCameraTargetChanged = null;
            OnCameraShakeRequested = null;
            OnAudioSfxRequested = null;
            OnVehicleAudioUpdated = null;
        }

        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaiseShiftStarted(ShiftConfigSO cfg) => OnShiftStarted?.Invoke(cfg);
        public static void RaiseShiftTimerUpdated(float remaining, float total) => OnShiftTimerUpdated?.Invoke(remaining, total);
        public static void RaiseWaveProgressUpdated(int resolved, int total, int active) => OnWaveProgressUpdated?.Invoke(resolved, total, active);
        public static void RaiseRushHourStarted() => OnRushHourStarted?.Invoke();

        public static void RaiseMoneyChanged(int newMoney, int delta) => OnMoneyChanged?.Invoke(newMoney, delta);
        public static void RaiseStarsChanged(int newStars, int delta) => OnStarsChanged?.Invoke(newStars, delta);

        public static void RaiseCarParked(GuestType guest, bool isBonus, int tip, Vector3 pos) => OnCarParked?.Invoke(guest, isBonus, tip, pos);
        public static void RaiseCarPickedUp(GuestType guest, float health, int tip, bool isCrit, Vector3 pos) => OnCarPickedUp?.Invoke(guest, health, tip, isCrit, pos);
        public static void RaiseCarDamaged(float newHealth, float damage, Vector3 pos) => OnCarDamaged?.Invoke(newHealth, damage, pos);
        public static void RaiseGuestRageQuit(GuestMode mode, string reason, Vector3 pos) => OnGuestRageQuit?.Invoke(mode, reason, pos);
        public static void RaiseNPCAngry(Vector3 pos) => OnNPCAngry?.Invoke(pos);
        public static void RaiseLobbyOverflowChanged(bool overflow) => OnLobbyOverflowChanged?.Invoke(overflow);

        public static void RaiseFloatingText(string text, Color color, Vector3 pos) => OnFloatingTextRequested?.Invoke(text, color, pos);
        public static void RaiseCameraTargetChanged(Transform target, Rigidbody2D body = null) => OnCameraTargetChanged?.Invoke(target, body);
        public static void RaiseCameraShake(float intensity, float duration) => OnCameraShakeRequested?.Invoke(intensity, duration);
        public static void RaiseAudioSfx(string key) => OnAudioSfxRequested?.Invoke(key);
        public static void RaiseVehicleAudioUpdated(bool active, float speedRatio01, bool isDrifting, CarType carType)
            => OnVehicleAudioUpdated?.Invoke(active, speedRatio01, isDrifting, carType);
    }
}
