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

        private UpgradeDataSO _data;
        private Action<UpgradeDataSO> _onBuy;

        private void Awake()
        {
            if (buyButton != null)
                buyButton.onClick.AddListener(HandleBuyClicked);
        }

        public void Configure(TextMeshProUGUI title, TextMeshProUGUI desc, TextMeshProUGUI level, TextMeshProUGUI price, UnityEngine.UI.Button btn)
        {
            titleText = title;
            descText = desc;
            levelText = level;
            priceText = price;
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleBuyClicked);
            buyButton = btn;
            if (buyButton != null) buyButton.onClick.AddListener(HandleBuyClicked);
        }

        public void Bind(UpgradeDataSO data, int currentLevel, int playerMoney, Action<UpgradeDataSO> onBuy)
        {
            _data = data;
            _onBuy = onBuy;
            if (data == null) return;

            if (titleText != null) titleText.text = data.title;
            if (descText != null) descText.text = data.description;
            if (levelText != null) levelText.text = $"Lv {currentLevel}/{data.MaxLevel}";

            bool isMax = currentLevel >= data.MaxLevel;
            int price = data.GetPriceForNextLevel(currentLevel);

            if (priceText != null)
                priceText.text = isMax ? "MAX" : $"${price}";

            if (buyButton != null)
                buyButton.interactable = !isMax && playerMoney >= price;
        }

        private void HandleBuyClicked()
        {
            if (_data != null)
                _onBuy?.Invoke(_data);
        }
    }
}
