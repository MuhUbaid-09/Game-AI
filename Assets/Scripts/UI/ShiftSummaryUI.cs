using TMPro;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;

namespace ValetNgebut.UI
{
    public class ShiftSummaryUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private UnityEngine.UI.Button continueButton;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private EconomyManager economyManager;

        private void Awake()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (continueButton != null)
                continueButton.onClick.AddListener(HandleContinueClicked);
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

        public void Configure(GameObject root, TextMeshProUGUI title, TextMeshProUGUI stats, UnityEngine.UI.Button contBtn, GameManager gm, EconomyManager eco)
        {
            panelRoot = root;
            titleText = title;
            statsText = stats;
            if (continueButton != null) continueButton.onClick.RemoveListener(HandleContinueClicked);
            continueButton = contBtn;
            if (continueButton != null) continueButton.onClick.AddListener(HandleContinueClicked);
            gameManager = gm;
            economyManager = eco;
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool active = state == GameState.ShiftSummary;
            if (panelRoot != null) panelRoot.SetActive(active);
            if (!active || economyManager == null) return;

            ShiftSummaryStats summary = economyManager.GetShiftSummary();
            if (titleText != null)
                titleText.text = $"Shift {(gameManager != null ? gameManager.CurrentShiftIndex + 1 : 1)} Selesai!";

            if (statsText != null)
            {
                statsText.text =
                    $"Mobil Diparkir: {summary.carsParked}  (+${summary.dropOffTips})\n" +
                    $"Mobil Diambil: {summary.carsPickedUp}  (+${summary.pickUpTips})\n" +
                    $"Total Pendapatan Shift: +${summary.totalShiftEarnings}\n" +
                    $"Bintang Hilang: {summary.starsLost}   |   Rating Akhir: {summary.finalStars}/5\n" +
                    $"Saldo Total: ${economyManager.Money}";
            }
        }

        private void HandleContinueClicked()
        {
            GameEvents.RaiseAudioSfx("UIClick");
            gameManager?.OpenUpgradeShop();
        }
    }
}
