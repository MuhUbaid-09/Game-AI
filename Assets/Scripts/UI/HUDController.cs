using TMPro;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;

namespace ValetNgebut.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private UnityEngine.UI.Image[] starIcons;
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI shiftNameText;
        [SerializeField] private GameObject rushHourBadge;
        [SerializeField] private GameObject lobbyOverflowBadge;
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private TextMeshProUGUI interactPromptText;

        [Header("Colors")]
        [SerializeField] private Color activeStarColor = new Color(1f, 0.82f, 0.12f, 1f);
        [SerializeField] private Color lostStarColor = new Color(0.25f, 0.25f, 0.28f, 0.55f);

        private PlayerInteractor _playerInteractor;
        private GameManager _gameManager;
        private EconomyManager _economyManager;

        private void Start()
        {
            _gameManager = FindFirstObjectByType<GameManager>();
            _economyManager = FindFirstObjectByType<EconomyManager>();

            if (_gameManager != null)
                HandleGameStateChanged(_gameManager.CurrentState);
            if (_economyManager != null)
            {
                HandleStarsChanged(_economyManager.Stars, 0);
                HandleMoneyChanged(_economyManager.Money, 0);
            }
        }

        public void Configure(
            GameObject root,
            UnityEngine.UI.Image[] stars,
            TextMeshProUGUI money,
            TextMeshProUGUI timer,
            TextMeshProUGUI shiftName,
            GameObject rushBadge,
            GameObject overflowBadge,
            GameObject promptRoot,
            TextMeshProUGUI promptText)
        {
            hudRoot = root;
            starIcons = stars;
            moneyText = money;
            timerText = timer;
            shiftNameText = shiftName;
            rushHourBadge = rushBadge;
            lobbyOverflowBadge = overflowBadge;
            interactPromptRoot = promptRoot;
            interactPromptText = promptText;
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnStarsChanged += HandleStarsChanged;
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnShiftStarted += HandleShiftStarted;
            GameEvents.OnShiftTimerUpdated += HandleShiftTimerUpdated;
            GameEvents.OnRushHourStarted += HandleRushHourStarted;
            GameEvents.OnLobbyOverflowChanged += HandleLobbyOverflowChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnStarsChanged -= HandleStarsChanged;
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnShiftStarted -= HandleShiftStarted;
            GameEvents.OnShiftTimerUpdated -= HandleShiftTimerUpdated;
            GameEvents.OnRushHourStarted -= HandleRushHourStarted;
            GameEvents.OnLobbyOverflowChanged -= HandleLobbyOverflowChanged;
        }

        private void Update()
        {
            if (hudRoot == null || !hudRoot.activeInHierarchy) return;

            if (_playerInteractor == null)
                _playerInteractor = FindFirstObjectByType<PlayerInteractor>();

            if (interactPromptRoot != null && _playerInteractor != null)
            {
                var target = _playerInteractor.NearestInteractable;
                bool show = target != null && target.CanInteract(_playerInteractor);
                interactPromptRoot.SetActive(show);
                if (show && interactPromptText != null)
                    interactPromptText.text = target.GetPromptText();
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (hudRoot != null)
                hudRoot.SetActive(state == GameState.ShiftActive || state == GameState.Paused);
        }

        private void HandleStarsChanged(int stars, int delta)
        {
            if (starIcons == null) return;
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] != null)
                    starIcons[i].color = i < stars ? activeStarColor : lostStarColor;
            }
        }

        private void HandleMoneyChanged(int money, int delta)
        {
            if (moneyText != null)
                moneyText.text = $"${money}";
        }

        private void HandleShiftStarted(ShiftConfigSO cfg)
        {
            if (shiftNameText != null && cfg != null)
                shiftNameText.text = $"Shift {cfg.shiftId}: {cfg.shiftName}";
            if (rushHourBadge != null) rushHourBadge.SetActive(false);
            if (lobbyOverflowBadge != null) lobbyOverflowBadge.SetActive(false);
        }

        private void HandleShiftTimerUpdated(float remaining, float total)
        {
            if (timerText == null) return;
            int sec = Mathf.CeilToInt(remaining);
            int m = sec / 60;
            int s = sec % 60;
            timerText.text = $"{m:00}:{s:00}";
        }

        private void HandleRushHourStarted()
        {
            if (rushHourBadge != null) rushHourBadge.SetActive(true);
        }

        private void HandleLobbyOverflowChanged(bool overflow)
        {
            if (lobbyOverflowBadge != null) lobbyOverflowBadge.SetActive(overflow);
        }
    }
}
