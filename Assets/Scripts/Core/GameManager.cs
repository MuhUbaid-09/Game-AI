using System.Collections;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.Input;

namespace ValetNgebut.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Shift Progression")]
        [SerializeField] private ShiftConfigSO[] shifts;
        [SerializeField] private float shiftIntroDuration = 2.4f;

        [Header("Dependencies")]
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private ShiftManager shiftManager;
        [SerializeField] private GameInputReader inputReader;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentShiftIndex { get; private set; }
        public ShiftConfigSO CurrentShiftConfig =>
            shifts != null && CurrentShiftIndex >= 0 && CurrentShiftIndex < shifts.Length
                ? shifts[CurrentShiftIndex]
                : null;

        private Coroutine _introCoroutine;

        private void Awake()
        {
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (shiftManager == null) shiftManager = FindFirstObjectByType<ShiftManager>();
            if (inputReader == null) inputReader = FindFirstObjectByType<GameInputReader>();
        }

        private void OnEnable()
        {
            if (inputReader != null) inputReader.OnPausePressed += HandlePausePressed;
            if (shiftManager != null) shiftManager.OnShiftTimeExpired += HandleShiftTimeExpired;
            GameEvents.OnStarsChanged += HandleStarsChanged;
        }

        private void OnDisable()
        {
            if (inputReader != null) inputReader.OnPausePressed -= HandlePausePressed;
            if (shiftManager != null) shiftManager.OnShiftTimeExpired -= HandleShiftTimeExpired;
            GameEvents.OnStarsChanged -= HandleStarsChanged;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            SetState(GameState.MainMenu);
        }

        public void Configure(ShiftConfigSO[] shiftConfigs, EconomyManager eco, ShiftManager shift, GameInputReader input)
        {
            if (inputReader != null) inputReader.OnPausePressed -= HandlePausePressed;
            if (shiftManager != null) shiftManager.OnShiftTimeExpired -= HandleShiftTimeExpired;

            shifts = shiftConfigs;
            economyManager = eco;
            shiftManager = shift;
            inputReader = input;

            if (isActiveAndEnabled)
            {
                if (inputReader != null) inputReader.OnPausePressed += HandlePausePressed;
                if (shiftManager != null) shiftManager.OnShiftTimeExpired += HandleShiftTimeExpired;
            }
        }

        public void SetShiftIntroDurationForTest(float seconds)
        {
            shiftIntroDuration = seconds;
        }

        public void StartNewGame()
        {
            CurrentShiftIndex = 0;
            economyManager?.ResetForNewGame();
            BeginShiftIntro(CurrentShiftIndex);
        }

        public void StartNextShift()
        {
            CurrentShiftIndex++;
            if (shifts == null || CurrentShiftIndex >= shifts.Length)
            {
                TriggerVictory();
                return;
            }
            BeginShiftIntro(CurrentShiftIndex);
        }

        public void OpenUpgradeShop()
        {
            if (shifts != null && CurrentShiftIndex >= shifts.Length - 1)
            {
                TriggerVictory();
                return;
            }
            SetState(GameState.UpgradeShop);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.ShiftActive)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.ShiftActive);
            }
        }

        public void ReturnToMainMenu()
        {
            if (_introCoroutine != null) StopCoroutine(_introCoroutine);
            shiftManager?.StopShift();
            SetState(GameState.MainMenu);
        }

        public void TriggerGameOver()
        {
            if (CurrentState == GameState.GameOver) return;
            shiftManager?.StopShift();
            GameEvents.RaiseAudioSfx("GameOver");
            SetState(GameState.GameOver);
        }

        public void TriggerVictory()
        {
            shiftManager?.StopShift();
            GameEvents.RaiseAudioSfx("Victory");
            SetState(GameState.Victory);
        }

        private void BeginShiftIntro(int index)
        {
            if (_introCoroutine != null) StopCoroutine(_introCoroutine);
            CurrentShiftIndex = index;
            if (economyManager != null)
            {
                economyManager.Progress.currentShiftIndex = index;
                economyManager.ResetForNewShift();
            }
            SetState(GameState.ShiftIntro);
            _introCoroutine = StartCoroutine(ShiftIntroRoutine());
        }

        private IEnumerator ShiftIntroRoutine()
        {
            yield return new WaitForSecondsRealtime(shiftIntroDuration);
            SetState(GameState.ShiftActive);
            shiftManager?.BeginShift(CurrentShiftConfig);
        }

        private void HandleShiftTimeExpired()
        {
            if (CurrentState != GameState.ShiftActive) return;
            GameEvents.RaiseAudioSfx("ShiftEndBell");
            SetState(GameState.ShiftSummary);
        }

        private void HandleStarsChanged(int newStars, int delta)
        {
            if (newStars <= 0 && CurrentState == GameState.ShiftActive)
            {
                TriggerGameOver();
            }
        }

        private void HandlePausePressed()
        {
            TogglePause();
        }

        private void SetState(GameState next)
        {
            CurrentState = next;
            bool gameplayActive = next == GameState.ShiftActive;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            inputReader?.SetGameplayEnabled(gameplayActive);
            GameEvents.RaiseGameStateChanged(next);
        }
    }
}
