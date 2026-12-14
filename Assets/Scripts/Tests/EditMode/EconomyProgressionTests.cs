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
            _speedUpgrade.levelBonuses = new[] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f };
            _speedUpgrade.levelPrices = new[] { 8, 18, 32, 52, 78 };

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
        public void TryPurchaseUpgrade_SupportsFiveLevels_AndScalesFootAndCarSpeed()
        {
            // Insufficient money initially ($0 < $8)
            Assert.IsFalse(_economy.TryPurchaseUpgrade(_speedUpgrade));
            Assert.AreEqual(0, _economy.Progress.GetUpgradeLevel(UpgradeType.Speed));

            // Earn money via VIP Pick-Up tips ($4 each at roll 0) until >= $188 (8+18+32+52+78)
            for (int i = 0; i < 48; i++)
            {
                _economy.AwardPickUpTip(GuestType.VIP, 100f, Vector3.zero, 0f, false); // +$4 each = $192
            }

            Assert.AreEqual(192, _economy.Money);
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 1 (-$8)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 2 (-$18)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 3 (-$32)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 4 (-$52)
            Assert.IsTrue(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Lv 5 (-$78)
            Assert.IsFalse(_economy.TryPurchaseUpgrade(_speedUpgrade)); // Already max Lv 5

            Assert.AreEqual(5, _economy.Progress.GetUpgradeLevel(UpgradeType.Speed));
            Assert.AreEqual(4, _economy.Money);
            Assert.AreEqual(1.60f, _economy.Progress.GetSpeedMultiplier(), 0.001f);
            Assert.AreEqual(1.30f, _economy.Progress.GetCarSpeedMultiplier(), 0.001f);
        }

        [Test]
        public void StarRepair_EscalatesPrice_AndCapsAtFiveStars()
        {
            _economy.DeductStar("Mistake 1", Vector3.zero);
            _economy.DeductStar("Mistake 2", Vector3.zero);
            Assert.AreEqual(3, _economy.Stars);

            // Earn $32 (enough for 1st repair $12 and 2nd repair $18)
            for (int i = 0; i < 16; i++)
                _economy.AwardDropOffTip(GuestType.VIP, false, Vector3.zero); // +$2 each = $32

            Assert.AreEqual(12, _economy.GetNextStarRepairPrice());
            Assert.IsTrue(_economy.TryPurchaseStarRepair());
            Assert.AreEqual(4, _economy.Stars);
            Assert.AreEqual(20, _economy.Money);

            Assert.AreEqual(18, _economy.GetNextStarRepairPrice());
            Assert.IsTrue(_economy.TryPurchaseStarRepair());
            Assert.AreEqual(5, _economy.Stars);
            Assert.AreEqual(2, _economy.Money);

            // Cannot purchase when already at 5 stars
            Assert.IsFalse(_economy.CanPurchaseStarRepair());
            Assert.IsFalse(_economy.TryPurchaseStarRepair());
        }

        [Test]
        public void ResetShiftSummaryStats_CarriesStarsAcrossWaves()
        {
            _economy.DeductStar("Wave 1 loss", Vector3.zero);
            Assert.AreEqual(4, _economy.Stars);

            _economy.ResetShiftSummaryStats();
            Assert.AreEqual(4, _economy.Stars, "Stars must persist across waves.");

            _economy.ResetForNewGame();
            Assert.AreEqual(5, _economy.Stars, "New game must reset Stars back to 5.");
        }
    }
}
