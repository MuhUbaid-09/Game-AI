using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ValetNgebut.Input
{
    /// <summary>
    /// Single-responsibility input adapter wrapping Unity's Input System for Valet Ngebut.
    /// </summary>
    public class GameInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap _valetMap;
        private InputAction _moveAction;
        private InputAction _sprintDriftAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;

        private Vector2 _syntheticMove;
        private bool _useSynthetic;
        private bool _ownsFallbackMap;

        public Vector2 MoveInput => _useSynthetic
            ? _syntheticMove
            : (_moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero);

        public bool IsSprintHeld => _sprintDriftAction != null && _sprintDriftAction.IsPressed();

        public event Action OnInteractPressed;
        public event Action OnPausePressed;

        private void Awake()
        {
            InitializeActions();
        }

        private void OnEnable()
        {
            InitializeActions();
            _valetMap?.Enable();
            _pauseAction?.Enable();
        }

        private void OnDisable()
        {
            _valetMap?.Disable();
            _pauseAction?.Disable();
        }

        private void OnDestroy()
        {
            UnsubscribeCallbacks();
            if (_ownsFallbackMap && _valetMap != null)
            {
                _valetMap.Disable();
                _valetMap.Dispose();
            }
            _valetMap = null;
            _moveAction = null;
            _sprintDriftAction = null;
            _interactAction = null;
            _pauseAction = null;
            _ownsFallbackMap = false;
            OnInteractPressed = null;
            OnPausePressed = null;
        }

        public void SetInputAsset(InputActionAsset asset)
        {
            UnsubscribeCallbacks();
            if (_ownsFallbackMap && _valetMap != null)
            {
                _valetMap.Disable();
                _valetMap.Dispose();
            }
            _ownsFallbackMap = false;
            inputActions = asset;
            _valetMap = null;
            InitializeActions();
            _valetMap?.Enable();
            _pauseAction?.Enable();
        }

        public void SetGameplayEnabled(bool enabled)
        {
            if (_moveAction == null) return;
            if (enabled)
            {
                _moveAction.Enable();
                _sprintDriftAction?.Enable();
                _interactAction?.Enable();
            }
            else
            {
                _moveAction.Disable();
                _sprintDriftAction?.Disable();
                _interactAction?.Disable();
            }
        }

        /// <summary>
        /// Allows automated PlayMode tests to inject deterministic input without OS keyboard events.
        /// </summary>
        public void SetSyntheticMove(Vector2 move)
        {
            _useSynthetic = true;
            _syntheticMove = move;
        }

        public void ClearSyntheticInput()
        {
            _useSynthetic = false;
            _syntheticMove = Vector2.zero;
        }

        public void TriggerInteractForTest()
        {
            OnInteractPressed?.Invoke();
        }

        private void InitializeActions()
        {
            if (_valetMap != null) return;

            if (inputActions != null)
            {
                _valetMap = inputActions.FindActionMap("Valet", false) ?? inputActions.FindActionMap("Player", false);
                _ownsFallbackMap = false;
            }

            if (_valetMap == null)
            {
                _valetMap = BuildFallbackValetMap();
                _ownsFallbackMap = true;
            }

            _moveAction = _valetMap.FindAction("Move", false);
            _sprintDriftAction = _valetMap.FindAction("SprintDrift", false) ?? _valetMap.FindAction("Sprint", false);
            _interactAction = _valetMap.FindAction("Interact", false);
            _pauseAction = _valetMap.FindAction("Pause", false);

            SubscribeCallbacks();
        }

        private InputActionMap BuildFallbackValetMap()
        {
            var map = new InputActionMap("Valet");

            var move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            var sprint = map.AddAction("SprintDrift", InputActionType.Button);
            sprint.AddBinding("<Keyboard>/space");
            sprint.AddBinding("<Keyboard>/leftShift");

            var interact = map.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Keyboard>/enter");

            var pause = map.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Keyboard>/p");

            return map;
        }

        private void SubscribeCallbacks()
        {
            if (_interactAction != null)
                _interactAction.performed += HandleInteractPerformed;
            if (_pauseAction != null)
                _pauseAction.performed += HandlePausePerformed;
        }

        private void UnsubscribeCallbacks()
        {
            if (_interactAction != null)
                _interactAction.performed -= HandleInteractPerformed;
            if (_pauseAction != null)
                _pauseAction.performed -= HandlePausePerformed;
        }

        private void HandleInteractPerformed(InputAction.CallbackContext ctx)
        {
            OnInteractPressed?.Invoke();
        }

        private void HandlePausePerformed(InputAction.CallbackContext ctx)
        {
            OnPausePressed?.Invoke();
        }
    }
}
