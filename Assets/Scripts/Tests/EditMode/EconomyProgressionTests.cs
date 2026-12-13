using NUnit.Framework;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;

namespace ValetNgebut.Tests.EditMode
{
    public class EconomyProgressionTests
    {
        private GameObject _host;
        private EconomyManager _economy;
        private EconomyConfigSO _ecoConfig;
        private UpgradeDataSO _speedUpgrade;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _host = new GameObject("TestEconomy");
            _economy = _host.AddComponent<EconomyManager>();
            _ecoConfig = ScriptableObject.CreateInstance<EconomyConfigSO>();
            _speedUpgrade = ScriptableObject.CreateInstance<UpgradeDataSO>();
            _speedUpgrade.upgradeType = UpgradeType.Speed;
            _speedUpgrade.levelBonuses = new[] { 0.15f, 0.30f, 0.45f };
            _speedUpgrade.levelPrices = new[] { 60, 120, 200 };

            _economy.Configure(_ecoConfig, new[] { _speedUpgrade });
            _economy.ResetForNewGame();
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_ecoConfig);
            Object.DestroyImmediate(_speedUpgrade);
        }

        [Test]
        public void DeductStar_ReachingZero_ClampsAndRaisesEvent()
        {
            int lastObservedStars = -1;
            GameEvents.OnStarsChanged += (stars, delta) => lastObservedStars = stars;

            for (int i = 0; i < 6; i++)
            {
                _economy.DeductStar("Test", Vector3.zero);
            }

            Assert.AreEqual(0, _economy.Stars);
            Assert.AreEqual(0, lastObservedStars);
        }

        [Test]
        public void TryPurchaseUpgrade_ValidatesBalanceAndMaxLevel()
        {
            // Insufficient money initially ($0 < $60)
            Assert.IsFalse(_economy.TryPurchaseUpgrade(_speedUpgrade));
            Assert.AreEqual(0, _economy.Progress.GetUpgradeLevel(UpgradeType.Speed));

            // Earn money via Pick-Up tips until >= $380 (60 + 120 + 200)
            for (int i = 0; i < 10; i++)
            {
                _economy.AwardPickUpTip(GuestType.Normal, 100f, Vector3.zero, 0f, false); // +$40 each = $400
            }

            Assert.AreEqual(400, _economy.Money);
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 1 (-$60 -> $340)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 2 (-$120 -> $220)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 3 (-$200 -> $20)
            Assert.IsFalse(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Already max Lv 3

            Assert.AreEqual(3, _economy.Progress.GetUpgradeLevel(UpgradeType.Speed));
            Assert.AreEqual(20, _economy.Money);
            Assert.AreEqual(1.45f, _economy.Progress.GetSpeedMultiplier(), 0.001f);
        }
    }
}
