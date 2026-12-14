using System;
using System.Collections.Generic;
using UnityEngine;

namespace ValetNgebut.Data
{
    [Serializable]
    public class PlayerProgressData
    {
        public const int DefaultMaxUpgradeLevel = 5;

        public int money;
        public int currentShiftIndex;
        public int starRepairPurchases;
        private readonly Dictionary<UpgradeType, int> _upgradeLevels = new Dictionary<UpgradeType, int>();
        private readonly Dictionary<UpgradeType, UpgradeDataSO> _upgradeCatalog = new Dictionary<UpgradeType, UpgradeDataSO>();

        public PlayerProgressData()
        {
            ResetProgress();
        }

        public void SetCatalog(IEnumerable<UpgradeDataSO> upgrades)
        {
            _upgradeCatalog.Clear();
            if (upgrades == null) return;
            foreach (var upg in upgrades)
            {
                if (upg != null)
                    _upgradeCatalog[upg.upgradeType] = upg;
            }
        }

        public void ResetProgress()
        {
            money = 0;
            currentShiftIndex = 0;
            starRepairPurchases = 0;
            _upgradeLevels[UpgradeType.Speed] = 0;
            _upgradeLevels[UpgradeType.Handling] = 0;
            _upgradeLevels[UpgradeType.Mood] = 0;
            _upgradeLevels[UpgradeType.Tip] = 0;
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            return _upgradeLevels.TryGetValue(type, out int level) ? level : 0;
        }

        public int GetMaxUpgradeLevel(UpgradeType type)
        {
            if (_upgradeCatalog.TryGetValue(type, out var data) && data != null && data.MaxLevel > 0)
                return data.MaxLevel;
            return DefaultMaxUpgradeLevel;
        }

        public void SetUpgradeLevel(UpgradeType type, int level)
        {
            int maxLv = GetMaxUpgradeLevel(type);
            _upgradeLevels[type] = Mathf.Clamp(level, 0, maxLv);
        }

        public float GetBonusRatio(UpgradeType type)
        {
            int level = GetUpgradeLevel(type);
            if (level <= 0) return 0f;

            if (_upgradeCatalog.TryGetValue(type, out var data) && data != null)
                return data.GetBonusAtLevel(level);

            return type switch
            {
                UpgradeType.Speed => level * 0.12f,
                UpgradeType.Handling => level * 0.12f,
                UpgradeType.Mood => level * 0.10f,
                UpgradeType.Tip => level >= 5 ? 1.30f : level * 0.25f,
                _ => 0f
            };
        }

        public float GetSpeedMultiplier() => 1f + GetBonusRatio(UpgradeType.Speed);
        public float GetCarSpeedMultiplier() => 1f + GetBonusRatio(UpgradeType.Speed) * 0.5f;
        public float GetHandlingBonusRatio() => GetBonusRatio(UpgradeType.Handling);
        public float GetMoodDrainMultiplier() => Mathf.Max(0.1f, 1f - GetBonusRatio(UpgradeType.Mood));
        public float GetTipBonusRatio() => GetBonusRatio(UpgradeType.Tip);
        public float GetCritChance() => GetUpgradeLevel(UpgradeType.Tip) * 0.05f;
    }
}
