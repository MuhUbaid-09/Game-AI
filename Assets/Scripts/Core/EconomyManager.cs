using System;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    [Serializable]
    public struct ShiftSummaryStats
    {
        public int dropOffTips;
        public int pickUpTips;
        public int carsParked;
        public int carsPickedUp;
        public int starsLost;
        public int finalStars;
        public int totalShiftEarnings => dropOffTips + pickUpTips;
    }

    public class EconomyManager : MonoBehaviour
    {
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private UpgradeDataSO[] upgradeCatalog;

        public PlayerProgressData Progress { get; } = new PlayerProgressData();
        public int Stars { get; private set; } = 5;
        public int Money => Progress.money;
        public EconomyConfigSO Config => economyConfig;
        public UpgradeDataSO[] UpgradeCatalog => upgradeCatalog;

        private ShiftSummaryStats _currentShiftStats;

        public void Configure(EconomyConfigSO config, UpgradeDataSO[] upgrades)
        {
            economyConfig = config;
            upgradeCatalog = upgrades;
            Progress.SetCatalog(upgrades);
        }

        public void ResetForNewGame()
        {
            Progress.ResetProgress();
            Progress.SetCatalog(upgradeCatalog);
            Stars = 5;
            ResetShiftSummaryStats();
            GameEvents.RaiseStarsChanged(Stars, 0);
            GameEvents.RaiseMoneyChanged(Progress.money, 0);
        }

        public void ResetForNewShift()
        {
            Stars = 5;
            ResetShiftSummaryStats();
            GameEvents.RaiseStarsChanged(Stars, 0);
        }

        public void ResetShiftSummaryStats()
        {
            _currentShiftStats = new ShiftSummaryStats { finalStars = Stars };
        }

        public int AwardDropOffTip(GuestType guestType, bool isBonusSlot, Vector3 worldPos)
        {
            int tip = TipCalculator.CalculateDropOffTip(economyConfig, guestType, isBonusSlot, Progress.GetTipBonusRatio());
            AddMoney(tip);
            _currentShiftStats.dropOffTips += tip;
            _currentShiftStats.carsParked++;

            GameEvents.RaiseCarParked(guestType, isBonusSlot, tip, worldPos);
            GameEvents.RaiseFloatingText($"+${tip}" + (isBonusSlot ? " BONUS!" : ""), new Color(0.35f, 0.95f, 0.45f), worldPos);
            GameEvents.RaiseAudioSfx("ParkClink");
            return tip;
        }

        public int AwardPickUpTip(GuestType guestType, float carHealth, Vector3 worldPos, float? overrideRoll01 = null, bool? overrideCrit = null)
        {
            float critChance = Progress.GetCritChance();
            bool isCrit = overrideCrit ?? (UnityEngine.Random.value < critChance);
            float roll = overrideRoll01 ?? UnityEngine.Random.value;

            int tip = TipCalculator.CalculatePickUpTip(
                economyConfig,
                guestType,
                Stars,
                carHealth,
                isCrit,
                roll,
                Progress.GetTipBonusRatio());
            AddMoney(tip);
            _currentShiftStats.pickUpTips += tip;
            _currentShiftStats.carsPickedUp++;

            GameEvents.RaiseCarPickedUp(guestType, carHealth, tip, isCrit, worldPos);
            string label = isCrit ? $"CRIT! +${tip}" : $"+${tip}";
            Color col = isCrit ? new Color(1f, 0.85f, 0.15f) : new Color(0.35f, 0.95f, 0.45f);
            GameEvents.RaiseFloatingText(label, col, worldPos);
            GameEvents.RaiseAudioSfx("TipKaching");
            return tip;
        }

        public void DeductStar(string reason, Vector3 worldPos)
        {
            if (Stars <= 0) return;

            Stars = Mathf.Max(0, Stars - 1);
            _currentShiftStats.starsLost++;
            _currentShiftStats.finalStars = Stars;

            GameEvents.RaiseStarsChanged(Stars, -1);
            GameEvents.RaiseFloatingText("-1 Bintang!", new Color(1f, 0.3f, 0.25f), worldPos);
            GameEvents.RaiseAudioSfx("StarLost");
        }

        public bool TryPurchaseUpgrade(UpgradeDataSO upgrade)
        {
            if (upgrade == null) return false;
            int currentLv = Progress.GetUpgradeLevel(upgrade.upgradeType);
            if (currentLv >= upgrade.MaxLevel) return false;

            int price = upgrade.GetPriceForNextLevel(currentLv);
            if (Progress.money < price) return false;

            Progress.money -= price;
            Progress.SetUpgradeLevel(upgrade.upgradeType, currentLv + 1);
            GameEvents.RaiseMoneyChanged(Progress.money, -price);
            GameEvents.RaiseAudioSfx("UpgradeBuy");
            return true;
        }

        public int GetNextStarRepairPrice()
        {
            int basePrice = economyConfig != null ? economyConfig.starRepairBasePrice : 18;
            int step = economyConfig != null ? economyConfig.starRepairPriceStep : 8;
            return basePrice + Progress.starRepairPurchases * step;
        }

        public bool CanPurchaseStarRepair()
        {
            return Stars < 5 && Progress.money >= GetNextStarRepairPrice();
        }

        public bool TryPurchaseStarRepair()
        {
            if (!CanPurchaseStarRepair()) return false;

            int price = GetNextStarRepairPrice();
            Progress.money -= price;
            Progress.starRepairPurchases++;
            Stars = Mathf.Min(5, Stars + 1);
            _currentShiftStats.finalStars = Stars;

            GameEvents.RaiseMoneyChanged(Progress.money, -price);
            GameEvents.RaiseStarsChanged(Stars, 1);
            GameEvents.RaiseAudioSfx("UpgradeBuy");
            return true;
        }

        public ShiftSummaryStats GetShiftSummary()
        {
            _currentShiftStats.finalStars = Stars;
            return _currentShiftStats;
        }

        private void AddMoney(int amount)
        {
            if (amount <= 0) return;
            Progress.money += amount;
            GameEvents.RaiseMoneyChanged(Progress.money, amount);
        }
    }
}
