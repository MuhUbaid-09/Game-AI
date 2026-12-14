using TMPro;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;

namespace ValetNgebut.UI
{
    public class UpgradeShopUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI balanceText;
        [SerializeField] private UpgradeCardUI[] cards;
        [SerializeField] private UnityEngine.UI.Button nextShiftButton;

        [Header("Star Repair")]
        [SerializeField] private UnityEngine.UI.Button starRepairButton;
        [SerializeField] private TextMeshProUGUI starRepairPriceText;
        [SerializeField] private TextMeshProUGUI starRepairStatusText;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private EconomyManager economyManager;

        private void Awake()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (nextShiftButton != null)
                nextShiftButton.onClick.AddListener(HandleNextShiftClicked);
            if (starRepairButton != null)
            {
                starRepairButton.onClick.AddListener(HandleStarRepairClicked);
                starRepairButton.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnStarsChanged += HandleStarsChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnStarsChanged -= HandleStarsChanged;
        }

        private void Start()
        {
            if (gameManager != null)
                HandleGameStateChanged(gameManager.CurrentState);
        }

        public void Configure(GameObject root, TextMeshProUGUI balance, UpgradeCardUI[] upgradeCards, UnityEngine.UI.Button nextBtn, GameManager gm, EconomyManager eco)
        {
            panelRoot = root;
            balanceText = balance;
            cards = upgradeCards;
            if (nextShiftButton != null) nextShiftButton.onClick.RemoveListener(HandleNextShiftClicked);
            nextShiftButton = nextBtn;
            if (nextShiftButton != null) nextShiftButton.onClick.AddListener(HandleNextShiftClicked);
            gameManager = gm;
            economyManager = eco;
        }

        public void ConfigureStarRepair(UnityEngine.UI.Button repairBtn, TextMeshProUGUI priceLabel, TextMeshProUGUI statusLabel)
        {
            if (starRepairButton != null) starRepairButton.onClick.RemoveListener(HandleStarRepairClicked);
            starRepairButton = repairBtn;
            starRepairPriceText = priceLabel;
            starRepairStatusText = statusLabel;
            if (starRepairButton != null)
            {
                starRepairButton.onClick.AddListener(HandleStarRepairClicked);
                starRepairButton.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool active = state == GameState.UpgradeShop;
            if (panelRoot != null) panelRoot.SetActive(active);
            if (active) RefreshUI();
        }

        private void HandleMoneyChanged(int money, int delta)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void HandleStarsChanged(int stars, int delta)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void RefreshUI()
        {
            if (economyManager == null) return;

            if (balanceText != null)
                balanceText.text = $"Saldo: ${economyManager.Money}";

            if (starRepairStatusText != null)
                starRepairStatusText.text = $"Bintang: {economyManager.Stars}/5";

            if (starRepairPriceText != null)
            {
                starRepairPriceText.text = economyManager.Stars >= 5
                    ? "Bintang Penuh"
                    : $"+1 Bintang (${economyManager.GetNextStarRepairPrice()})";
            }

            if (starRepairButton != null)
                starRepairButton.interactable = economyManager.CanPurchaseStarRepair();

            var catalog = economyManager.UpgradeCatalog;
            if (cards == null || catalog == null) return;

            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                if (i < catalog.Length && catalog[i] != null)
                {
                    cards[i].gameObject.SetActive(true);
                    int lv = economyManager.Progress.GetUpgradeLevel(catalog[i].upgradeType);
                    cards[i].Bind(catalog[i], lv, economyManager.Money, OnBuyUpgrade);
                }
                else
                {
                    cards[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnBuyUpgrade(UpgradeDataSO data)
        {
            if (economyManager != null && economyManager.TryPurchaseUpgrade(data))
            {
                RefreshUI();
            }
            else
            {
                GameEvents.RaiseAudioSfx("UIError");
            }
        }

        private void HandleStarRepairClicked()
        {
            if (economyManager != null && economyManager.TryPurchaseStarRepair())
            {
                RefreshUI();
            }
            else
            {
                GameEvents.RaiseAudioSfx("UIError");
            }
        }

        private void HandleNextShiftClicked()
        {
            GameEvents.RaiseAudioSfx("UIClick");
            gameManager?.StartNextShift();
        }
    }
}
