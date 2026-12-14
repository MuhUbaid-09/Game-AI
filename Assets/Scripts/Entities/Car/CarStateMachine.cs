using System;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    public class CarStateMachine : MonoBehaviour
    {
        [Header("Timers (Seconds)")]
        [SerializeField] private float minParkedDuration = 15f;
        [SerializeField] private float maxParkedDuration = 35f;
        [SerializeField] private float abandonedTowDuration = 15f;

        public CarState CurrentState { get; private set; } = CarState.IncomingLobby;
        public CarDataSO CarData { get; private set; }
        public GuestType GuestType { get; private set; } = GuestType.Normal;
        public Color CarColor { get; private set; } = Color.white;

        public LobbyZone LobbyZone { get; set; }
        public PickUpZone PickUpZone { get; set; }
        public ParkingSlot AssignedSlot { get; set; }
        public int ReservedLobbySlotIndex { get; set; } = -1;
        public int ReservedPickUpQueueIndex { get; set; } = -1;
        public bool IsWaitingInOverflow { get; set; }

        private float _stateTimer;
        private bool _waitingForPickUpQueue;

        public event Action<CarState, CarState> OnStateChanged;
        public event Action<Transform> OnPickUpRequested;

        public void Initialize(CarDataSO data, GuestType guestType, Color color, LobbyZone lobby, PickUpZone pickUp)
        {
            CarData = data;
            GuestType = guestType;
            CarColor = color;
            LobbyZone = lobby;
            PickUpZone = pickUp;
            TransitionTo(CarState.IncomingLobby);
        }

        public void SetParkedDurationForTest(float seconds)
        {
            minParkedDuration = seconds;
            maxParkedDuration = seconds;
        }

        public void SetParkedDurationRange(float minSeconds, float maxSeconds)
        {
            minParkedDuration = Mathf.Max(2f, minSeconds);
            maxParkedDuration = Mathf.Max(minParkedDuration, maxSeconds);
        }

        public void TransitionTo(CarState next)
        {
            CarState prev = CurrentState;
            CurrentState = next;
            _waitingForPickUpQueue = false;

            if (next == CarState.Parked)
            {
                _stateTimer = UnityEngine.Random.Range(minParkedDuration, maxParkedDuration);
            }
            else if (next == CarState.AbandonedLocked)
            {
                _stateTimer = abandonedTowDuration;
            }
            else
            {
                _stateTimer = 0f;
            }

            OnStateChanged?.Invoke(prev, next);
        }

        private void Update()
        {
            if (CurrentState == CarState.Parked)
            {
                if (_waitingForPickUpQueue)
                {
                    TryEnterRequestedPickUp();
                    return;
                }

                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    _waitingForPickUpQueue = true;
                    TryEnterRequestedPickUp();
                }
            }
            else if (CurrentState == CarState.AbandonedLocked)
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    if (AssignedSlot != null)
                    {
                        AssignedSlot.Release();
                        AssignedSlot = null;
                    }
                    Destroy(gameObject);
                }
            }
        }

        private void TryEnterRequestedPickUp()
        {
            if (PickUpZone == null)
            {
                TransitionTo(CarState.RequestedPickUp);
                OnPickUpRequested?.Invoke(null);
                return;
            }

            if (PickUpZone.TryReserveWaitPoint(out int idx, out Transform waitPoint))
            {
                ReservedPickUpQueueIndex = idx;
                _waitingForPickUpQueue = false;
                TransitionTo(CarState.RequestedPickUp);
                OnPickUpRequested?.Invoke(waitPoint);
            }
        }
    }
}
