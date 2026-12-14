using System.Collections;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.Input;

namespace ValetNgebut.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Wave Progression Presets (Waves 1..N, then Procedural Endless)")]
        [SerializeField] private ShiftConfigSO[] shifts;
        [SerializeField] private float shiftIntroDuration = 2.4f;

        [Header("Dependencies")]
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private ShiftManager shiftManager;
        [SerializeField] private GameInputReader inputReader;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentShiftIndex { get; private set; }
        public int CurrentWaveNumber => CurrentShiftIndex + 1;
        public ShiftConfigSO CurrentShiftConfig => GetOrCreateWaveConfig(CurrentWaveNumber);

        private Coroutine _introCoroutine;
        private ShiftConfigSO _proceduralWaveConfig;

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
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
                UpdateCursorLock(CurrentState);
        }

        private void OnDestroy()
        {
            if (_proceduralWaveConfig != null)
            {
                Destroy(_proceduralWaveConfig);
                _proceduralWaveConfig = null;
            }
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
            BeginShiftIntro(CurrentShiftIndex);
        }

        public void OpenUpgradeShop()
        {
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

        public void QuitGame()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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

        public ShiftConfigSO GetOrCreateWaveConfig(int waveNumber)
        {
            int idx = waveNumber - 1;
            if (shifts != null && idx >= 0 && idx < shifts.Length && shifts[idx] != null)
                return shifts[idx];

            if (_proceduralWaveConfig == null)
                _proceduralWaveConfig = ScriptableObject.CreateInstance<ShiftConfigSO>();

            PopulateProceduralWaveConfig(_proceduralWaveConfig, Mathf.Max(1, waveNumber));
            return _proceduralWaveConfig;
        }

        private static void PopulateProceduralWaveConfig(ShiftConfigSO cfg, int waveNumber)
        {
            bool isRainy = waveNumber % 3 == 0;
            cfg.shiftId = waveNumber;
            cfg.shiftName = isRainy ? $"Wave {waveNumber} — Hujan Deras" : $"Wave {waveNumber} — Jam Sibuk";
            cfg.totalGuests = 5 + (waveNumber - 1) * 2;
            cfg.rushHourTriggerRatio = 0.35f;
            cfg.spawnIntervalMin = Mathf.Max(6.5f, 14.0f - (waveNumber - 1) * 0.9f);
            cfg.spawnIntervalMax = cfg.spawnIntervalMin + 3.5f;
            cfg.allowedCarTypes = new[] { CarType.CityCar, CarType.Sport, CarType.SUV };
            float cityWeight = Mathf.Max(0.15f, 0.55f - (waveNumber - 1) * 0.07f);
            float hardWeight = (1f - cityWeight) * 0.5f;
            cfg.allowedCarWeights = new[] { cityWeight, hardWeight, hardWeight };
            cfg.vipChance = waveNumber <= 1 ? 0f : Mathf.Clamp(0.05f + (waveNumber - 1) * 0.06f, 0f, 0.50f);
            cfg.parkedDurationMin = Mathf.Max(12f, 28f - (waveNumber - 1) * 2.0f);
            cfg.parkedDurationMax = Mathf.Max(20f, 46f - (waveNumber - 1) * 2.8f);
            cfg.dropOffPatienceSec = Mathf.Max(18f, 30f - (waveNumber - 1) * 1.0f);
            cfg.pickUpPatienceSec = Mathf.Max(20f, 34f - (waveNumber - 1) * 1.0f);
            cfg.npcTrafficActive = true;
            cfg.npcSpawnIntervalMin = Mathf.Max(2.0f, 10.0f - (waveNumber - 1) * 0.85f);
            cfg.npcSpawnIntervalMax = cfg.npcSpawnIntervalMin + 2.0f;
            cfg.npcSpeedMin = Mathf.Min(3.4f, 2.0f + (waveNumber - 1) * 0.14f);
            cfg.npcSpeedMax = cfg.npcSpeedMin + 0.6f;
            cfg.rainFrictionPenalty = isRainy ? Mathf.Min(0.22f, 0.10f + (waveNumber / 3) * 0.03f) : 0f;
        }

        private void BeginShiftIntro(int index)
        {
            if (_introCoroutine != null) StopCoroutine(_introCoroutine);
            CurrentShiftIndex = index;
            if (economyManager != null)
            {
                economyManager.Progress.currentShiftIndex = index;
                economyManager.ResetShiftSummaryStats();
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
            UpdateCursorLock(next);
            GameEvents.RaiseGameStateChanged(next);
        }

        private static void UpdateCursorLock(GameState state)
        {
            bool lockCursor = state == GameState.ShiftActive;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
