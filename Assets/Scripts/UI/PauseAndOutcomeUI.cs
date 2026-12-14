using TMPro;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;

namespace ValetNgebut.UI
{
    public class PauseAndOutcomeUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject shiftIntroPanel;
        [SerializeField] private TextMeshProUGUI shiftIntroText;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button startGameButton;
        [SerializeField] private UnityEngine.UI.Button exitGameButton;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseMenuButton;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button gameOverMenuButton;
        [SerializeField] private UnityEngine.UI.Button victoryMenuButton;

        [SerializeField] private GameManager gameManager;

        private void Awake()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            WireButtons();
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Start()
        {
            if (gameManager != null)
                HandleGameStateChanged(gameManager.CurrentState);
        }

        public void Configure(
            GameObject mainMenu,
            GameObject intro,
            TextMeshProUGUI introLabel,
            GameObject pause,
            GameObject gameOver,
            GameObject victory,
            UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Button resumeBtn,
            UnityEngine.UI.Button menuBtn,
            UnityEngine.UI.Button retryBtn,
            UnityEngine.UI.Button playAgainBtn,
            GameManager gm)
        {
            mainMenuPanel = mainMenu;
            shiftIntroPanel = intro;
            shiftIntroText = introLabel;
            pausePanel = pause;
            gameOverPanel = gameOver;
            victoryPanel = victory;
            startGameButton = startBtn;
            resumeButton = resumeBtn;
            pauseMenuButton = menuBtn;
            retryButton = retryBtn;
            playAgainButton = playAgainBtn;
            gameManager = gm;
            WireButtons();
        }

        public void ConfigureExtraButtons(UnityEngine.UI.Button gameOverMenuBtn, UnityEngine.UI.Button victoryMenuBtn)
        {
            gameOverMenuButton = gameOverMenuBtn;
            victoryMenuButton = victoryMenuBtn;
            WireButtons();
        }

        public void ConfigureExitButton(UnityEngine.UI.Button exitBtn)
        {
            exitGameButton = exitBtn;
            WireButtons();
        }

        private void WireButtons()
        {
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
                startGameButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.StartNewGame(); });
            }
            if (exitGameButton != null)
            {
                exitGameButton.onClick.RemoveAllListeners();
                exitGameButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.QuitGame(); });
            }
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.TogglePause(); });
            }
            if (pauseMenuButton != null)
            {
                pauseMenuButton.onClick.RemoveAllListeners();
                pauseMenuButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.ReturnToMainMenu(); });
            }
            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.StartNewGame(); });
            }
            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.StartNewGame(); });
            }
            if (gameOverMenuButton != null)
            {
                gameOverMenuButton.onClick.RemoveAllListeners();
                gameOverMenuButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.ReturnToMainMenu(); });
            }
            if (victoryMenuButton != null)
            {
                victoryMenuButton.onClick.RemoveAllListeners();
                victoryMenuButton.onClick.AddListener(() => { GameEvents.RaiseAudioSfx("UIClick"); gameManager?.ReturnToMainMenu(); });
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (shiftIntroPanel != null) shiftIntroPanel.SetActive(state == GameState.ShiftIntro);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
            if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);

            if (state == GameState.ShiftIntro && shiftIntroText != null && gameManager != null)
            {
                var cfg = gameManager.CurrentShiftConfig;
                shiftIntroText.text = cfg != null
                    ? $"WAVE {cfg.shiftId}\n{cfg.shiftName}\nSIAP KERJA!"
                    : "SIAP KERJA!";
            }
        }
    }
}
