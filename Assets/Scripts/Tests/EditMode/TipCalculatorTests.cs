using NUnit.Framework;
using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Tests.EditMode
{
    public class TipCalculatorTests
    {
        private EconomyConfigSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EconomyConfigSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void DropOffTip_NormalAndVipAndBonusSlot_MatchesNewEconomy()
        {
            Assert.AreEqual(3, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, false));
            Assert.AreEqual(5, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, true)); // 3 * 1.5 = 4.5 -> 5
            Assert.AreEqual(6, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, false));
            Assert.AreEqual(9, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, true)); // 6 * 1.5 = 9
            Assert.AreEqual(5, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, false, 0.50f)); // 3 * 1.5 = 4.5 -> 5
        }

        [Test]
        public void PickUpTip_FiveStarsVsOneStar_ScalesByStarMultiplierRange()
        {
            int fiveStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 0f);
            int fiveStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 1f);
            int oneStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 0f);
            int oneStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 1f);

            Assert.AreEqual(7, fiveStarMin);  // 7 * 1.00
            Assert.AreEqual(9, fiveStarMax);  // 7 * 1.25 = 8.75 -> 9
            Assert.AreEqual(4, oneStarMin);   // 7 * 0.50 = 3.5 -> 4
            Assert.AreEqual(5, oneStarMax);   // 7 * 0.65 = 4.55 -> 5
        }

        [Test]
        public void PickUpTip_HealthAndCritAndVipAndTipUpgrade_MatchesFormula()
        {
            // VIP base 14, 5 stars roll 0.0 -> 14, health 50% -> 7, crit 1.5x -> 10.5 -> 11
            int tip = TipCalculator.CalculatePickUpTip(_config, GuestType.VIP, 5, 50f, true, 0f);
            Assert.AreEqual(11, tip);

            // Normal base 7, 5 stars roll 0.0 -> 7, tip upgrade +25% -> 8.75 -> 9
            int upgradedNormal = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 0f, 0.25f);
            Assert.AreEqual(9, upgradedNormal);
        }

        [Test]
        public void CollisionDamage_HandlingUpgradeReducesDamage()
        {
            Assert.AreEqual(25f, TipCalculator.CalculateCollisionDamage(25f, 0f), 0.001f);
            Assert.AreEqual(13.75f, TipCalculator.CalculateCollisionDamage(25f, 0.45f), 0.001f);
        }
    }
}
