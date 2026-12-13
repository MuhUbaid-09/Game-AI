using System;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Input;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 0.95f;
        [SerializeField] private LayerMask interactableMask = ~0;
        [SerializeField] private GameInputReader inputReader;

        private PlayerMovement _movement;
        private Rigidbody2D _rb;
        private Transform _seatAnchor;

        public bool IsDriving { get; private set; }
        public IInteractable CurrentVehicle { get; private set; }
        public IInteractable NearestInteractable { get; private set; }

        public event Action<bool> OnDrivingStateChanged;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            if (inputReader == null) inputReader = FindFirstObjectByType<GameInputReader>();
            if (inputReader != null) inputReader.OnInteractPressed += HandleInteractPressed;
        }

        private void OnDisable()
        {
            if (inputReader != null) inputReader.OnInteractPressed -= HandleInteractPressed;
        }

        public void Configure(GameInputReader input)
        {
            if (inputReader != null) inputReader.OnInteractPressed -= HandleInteractPressed;
            inputReader = input;
            if (isActiveAndEnabled && inputReader != null)
                inputReader.OnInteractPressed += HandleInteractPressed;
        }

        private void Update()
        {
            if (IsDriving)
            {
                NearestInteractable = CurrentVehicle;
                return;
            }

            NearestInteractable = FindNearestInteractable();
        }

        private void LateUpdate()
        {
            if (IsDriving && _seatAnchor != null)
            {
                transform.position = _seatAnchor.position;
            }
        }

        public void EnterVehicle(Transform seatAnchor, IInteractable vehicle, Rigidbody2D vehicleBody)
        {
            IsDriving = true;
            CurrentVehicle = vehicle;
            _seatAnchor = seatAnchor;
            _movement.SetControlEnabled(false);
            OnDrivingStateChanged?.Invoke(true);
            GameEvents.RaiseCameraTargetChanged(vehicle.Transform, vehicleBody);
            GameEvents.RaiseAudioSfx("CarDoor");
        }

        public void ExitVehicle(Vector2 exitWorldPos)
        {
            IsDriving = false;
            CurrentVehicle = null;
            _seatAnchor = null;

            if (_rb != null)
            {
                _rb.position = exitWorldPos;
                _rb.linearVelocity = Vector2.zero;
            }
            transform.position = exitWorldPos;

            _movement.SetControlEnabled(true);
            OnDrivingStateChanged?.Invoke(false);
            GameEvents.RaiseCameraTargetChanged(transform, _rb);
            GameEvents.RaiseAudioSfx("CarDoor");
        }

        private void HandleInteractPressed()
        {
            if (IsDriving && CurrentVehicle != null)
            {
                if (CurrentVehicle.CanInteract(this))
                    CurrentVehicle.Interact(this);
                return;
            }

            var target = FindNearestInteractable();
            if (target != null && target.CanInteract(this))
            {
                target.Interact(this);
            }
        }

        private IInteractable FindNearestInteractable()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRadius, interactableMask);
            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                var interactable = hits[i].GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract(this)) continue;

                float distSq = ((Vector2)interactable.Transform.position - (Vector2)transform.position).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = interactable;
                }
            }

            return best;
        }
    }
}
