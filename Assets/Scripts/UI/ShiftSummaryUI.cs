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

        [Header("Visual Extras")]
        [SerializeField] private UnityEngine.UI.Image[] summaryStars;
        [SerializeField] private Sprite activeStarSprite;
        [SerializeField] private Sprite emptyStarSprite;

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

        public void ConfigureVisuals(UnityEngine.UI.Image[] stars, Sprite activeStar, Sprite emptyStar)
        {
            summaryStars = stars;
            activeStarSprite = activeStar;
            emptyStarSprite = emptyStar;
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool active = state == GameState.ShiftSummary;
            if (panelRoot != null) panelRoot.SetActive(active);
            if (!active || economyManager == null) return;

            ShiftSummaryStats summary = economyManager.GetShiftSummary();
            if (titleText != null)
                titleText.text = $"Wave {(gameManager != null ? gameManager.CurrentWaveNumber : 1)} Selesai!";

            if (statsText != null)
            {
                statsText.text =
                    $"Mobil Diparkir: {summary.carsParked}  (+${summary.dropOffTips})\n" +
                    $"Mobil Diambil: {summary.carsPickedUp}  (+${summary.pickUpTips})\n" +
                    $"Total Pendapatan Wave: +${summary.totalShiftEarnings}\n" +
                    $"Bintang Hilang: {summary.starsLost}   |   Rating Saat Ini: {summary.finalStars}/5\n" +
                    $"Saldo Total: ${economyManager.Money}";
            }

            if (summaryStars != null)
            {
                for (int i = 0; i < summaryStars.Length; i++)
                {
                    if (summaryStars[i] == null) continue;
                    bool starOn = i < summary.finalStars;
                    if (activeStarSprite != null && emptyStarSprite != null)
                    {
                        summaryStars[i].sprite = starOn ? activeStarSprite : emptyStarSprite;
                        summaryStars[i].color = starOn ? Color.white : new Color(0.85f, 0.85f, 0.9f, 0.75f);
                    }
                    else
                    {
                        summaryStars[i].color = starOn ? new Color(1f, 0.82f, 0.12f, 1f) : new Color(0.25f, 0.25f, 0.28f, 0.55f);
                    }
                }
            }
        }

        private void HandleContinueClicked()
        {
            GameEvents.RaiseAudioSfx("UIClick");
            gameManager?.OpenUpgradeShop();
        }
    }
}
