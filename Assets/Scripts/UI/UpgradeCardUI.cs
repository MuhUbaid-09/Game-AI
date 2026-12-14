using System;
using TMPro;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.UI
{
    public class UpgradeCardUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private UnityEngine.UI.Button buyButton;

        [Header("Visual Extras")]
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private UnityEngine.UI.Image[] levelPips;
        [SerializeField] private GameObject upgradableBadge;
        [SerializeField] private Color filledPipColor = new Color(0.90f, 0.72f, 0.29f, 1f);
        [SerializeField] private Color emptyPipColor = new Color(0.16f, 0.20f, 0.27f, 0.85f);

        private UpgradeDataSO _data;
        private Action<UpgradeDataSO> _onBuy;

        private void Awake()
        {
            if (buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClicked);
                buyButton.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
            }
        }

        public void Configure(TextMeshProUGUI title, TextMeshProUGUI desc, TextMeshProUGUI level, TextMeshProUGUI price, UnityEngine.UI.Button btn)
        {
            titleText = title;
            descText = desc;
            levelText = level;
            priceText = price;
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleBuyClicked);
            buyButton = btn;
            if (buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClicked);
                buyButton.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
            }
        }

        public void ConfigureVisuals(UnityEngine.UI.Image icon, UnityEngine.UI.Image[] pips, Color filledCol, Color emptyCol)
        {
            iconImage = icon;
            levelPips = pips;
            filledPipColor = filledCol;
            emptyPipColor = emptyCol;
        }

        public void ConfigureUpgradableBadge(GameObject badge)
        {
            upgradableBadge = badge;
        }

        public void Bind(UpgradeDataSO data, int currentLevel, int playerMoney, Action<UpgradeDataSO> onBuy)
        {
            _data = data;
            _onBuy = onBuy;
            if (data == null) return;

            if (iconImage != null)
            {
                iconImage.sprite = data.icon;
                iconImage.enabled = data.icon != null;
            }

            if (levelPips != null && levelPips.Length > 0)
            {
                if (levelPips.Length < data.MaxLevel)
                    EnsurePipCount(data.MaxLevel);

                for (int i = 0; i < levelPips.Length; i++)
                {
                    if (levelPips[i] == null) continue;
                    levelPips[i].gameObject.SetActive(i < data.MaxLevel);
                    levelPips[i].color = i < currentLevel ? filledPipColor : emptyPipColor;
                }
            }

            if (titleText != null) titleText.text = data.title;
            if (descText != null) descText.text = data.description;
            if (levelText != null) levelText.text = $"Lv {currentLevel}/{data.MaxLevel}";

            bool isMax = currentLevel >= data.MaxLevel;
            int price = data.GetPriceForNextLevel(currentLevel);
            bool canAfford = !isMax && playerMoney >= price;

            if (priceText != null)
                priceText.text = isMax ? "MAX" : $"${price}";

            if (buyButton != null)
                buyButton.interactable = canAfford;

            if (upgradableBadge != null)
                upgradableBadge.SetActive(canAfford);
        }

        private void HandleBuyClicked()
        {
            if (_data != null)
                _onBuy?.Invoke(_data);
        }

        private void EnsurePipCount(int targetCount)
        {
            if (levelPips == null || levelPips.Length == 0 || targetCount <= levelPips.Length) return;
            var template = levelPips[levelPips.Length - 1];
            if (template == null) return;

            var expanded = new UnityEngine.UI.Image[targetCount];
            for (int i = 0; i < levelPips.Length; i++)
                expanded[i] = levelPips[i];

            bool nestedTrack = template.transform.parent != null &&
                               template.transform.parent != transform &&
                               template.transform.parent.name.StartsWith("PipTrack");
            Transform cloneParent = nestedTrack ? template.transform.parent.parent : template.transform.parent;
            GameObject cloneSource = nestedTrack ? template.transform.parent.gameObject : template.gameObject;

            for (int i = levelPips.Length; i < targetCount; i++)
            {
                var clone = Instantiate(cloneSource, cloneParent);
                clone.name = nestedTrack ? $"PipTrack_{i}" : $"Pip_{i + 1}";
                expanded[i] = nestedTrack
                    ? clone.GetComponentInChildren<UnityEngine.UI.Image>(true)
                    : clone.GetComponent<UnityEngine.UI.Image>();
            }
            levelPips = expanded;
        }
    }
}
