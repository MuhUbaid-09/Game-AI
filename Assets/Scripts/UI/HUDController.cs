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

        [Header("Enhanced Visuals")]
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private UnityEngine.UI.Image weatherIconImage;
        [SerializeField] private Sprite sunSprite;
        [SerializeField] private Sprite rainSprite;
        [SerializeField] private Sprite activeStarSprite;
        [SerializeField] private Sprite emptyStarSprite;
        [SerializeField] private RectTransform moneyPunchTarget;
        [SerializeField] private Color normalTimerColor = new Color(0.96f, 0.93f, 0.88f, 1f);
        [SerializeField] private Color urgentTimerColor = new Color(0.95f, 0.28f, 0.24f, 1f);

        private PlayerInteractor _playerInteractor;
        private GameManager _gameManager;
        private EconomyManager _economyManager;
        private float _moneyPunchTimer;
        private bool _isUrgentTimer;

        private void Awake()
        {
            WirePauseButton();
        }

        private void Start()
        {
            _gameManager = FindFirstObjectByType<GameManager>();
            _economyManager = FindFirstObjectByType<EconomyManager>();
            WirePauseButton();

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

        public void ConfigureExtras(
            UnityEngine.UI.Button pauseBtn,
            UnityEngine.UI.Image weatherIcon,
            Sprite sun,
            Sprite rain,
            Sprite starActive,
            Sprite starEmpty,
            RectTransform moneyTarget)
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);
            pauseButton = pauseBtn;
            weatherIconImage = weatherIcon;
            sunSprite = sun;
            rainSprite = rain;
            activeStarSprite = starActive;
            emptyStarSprite = starEmpty;
            moneyPunchTarget = moneyTarget;
            WirePauseButton();
        }

        private void WirePauseButton()
        {
            if (pauseButton == null) return;
            pauseButton.onClick.RemoveListener(HandlePauseClicked);
            pauseButton.onClick.AddListener(HandlePauseClicked);
        }

        private void HandlePauseClicked()
        {
            GameEvents.RaiseAudioSfx("UIClick");
            if (_gameManager == null) _gameManager = FindFirstObjectByType<GameManager>();
            _gameManager?.TogglePause();
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnStarsChanged += HandleStarsChanged;
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnShiftStarted += HandleShiftStarted;
            GameEvents.OnShiftTimerUpdated += HandleShiftTimerUpdated;
            GameEvents.OnWaveProgressUpdated += HandleWaveProgressUpdated;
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
            GameEvents.OnWaveProgressUpdated -= HandleWaveProgressUpdated;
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
                {
                    string prompt = target.GetPromptText() ?? string.Empty;
                    if (prompt.StartsWith("[E] "))
                        prompt = prompt.Substring(4);
                    interactPromptText.text = prompt;
                }
            }

            if (moneyPunchTarget != null)
            {
                if (_moneyPunchTimer > 0f)
                {
                    _moneyPunchTimer = Mathf.Max(0f, _moneyPunchTimer - Time.unscaledDeltaTime);
                    float p = _moneyPunchTimer / 0.22f;
                    moneyPunchTarget.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.16f);
                }
                else
                {
                    moneyPunchTarget.localScale = Vector3.one;
                }
            }

            if (timerText != null && _isUrgentTimer)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.08f;
                timerText.rectTransform.localScale = Vector3.one * s;
            }
            else if (timerText != null)
            {
                timerText.rectTransform.localScale = Vector3.one;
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
                if (starIcons[i] == null) continue;
                bool active = i < stars;
                if (activeStarSprite != null && emptyStarSprite != null)
                {
                    starIcons[i].sprite = active ? activeStarSprite : emptyStarSprite;
                    starIcons[i].color = active ? Color.white : new Color(0.85f, 0.85f, 0.9f, 0.75f);
                }
                else
                {
                    starIcons[i].color = active ? activeStarColor : lostStarColor;
                }
            }
        }

        private void HandleMoneyChanged(int money, int delta)
        {
            if (moneyText != null)
                moneyText.text = $"${money}";
            if (delta != 0)
                _moneyPunchTimer = 0.22f;
        }

        private void HandleShiftStarted(ShiftConfigSO cfg)
        {
            if (shiftNameText != null && cfg != null)
                shiftNameText.text = $"Wave {cfg.shiftId}: {cfg.shiftName}";
            if (weatherIconImage != null && cfg != null)
            {
                bool rainy = cfg.rainFrictionPenalty > 0f;
                Sprite s = rainy ? rainSprite : sunSprite;
                weatherIconImage.gameObject.SetActive(s != null);
                if (s != null) weatherIconImage.sprite = s;
            }
            _isUrgentTimer = false;
            if (timerText != null) timerText.color = normalTimerColor;
            if (rushHourBadge != null) rushHourBadge.SetActive(false);
            if (lobbyOverflowBadge != null) lobbyOverflowBadge.SetActive(false);
        }

        private void HandleWaveProgressUpdated(int resolved, int total, int active)
        {
            if (timerText == null) return;
            timerText.text = $"Tamu: {resolved}/{total}";
            _isUrgentTimer = (rushHourBadge != null && rushHourBadge.activeSelf) || ((total - resolved) <= 1 && active > 0);
            timerText.color = _isUrgentTimer ? urgentTimerColor : normalTimerColor;
        }

        private void HandleShiftTimerUpdated(float remaining, float total)
        {
            // Kept for backward compatibility if any test emits timer updates directly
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
