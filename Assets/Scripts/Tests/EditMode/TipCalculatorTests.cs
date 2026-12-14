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
            Assert.AreEqual(1, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, false));
            Assert.AreEqual(2, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, true)); // 1 * 1.5 = 1.5 -> 2
            Assert.AreEqual(2, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, false));
            Assert.AreEqual(3, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, true)); // 2 * 1.5 = 3
            Assert.AreEqual(2, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, false, 0.50f)); // 1 * 1.5 -> 2
        }

        [Test]
        public void PickUpTip_FiveStarsVsOneStar_ScalesByStarMultiplierRange()
        {
            int fiveStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 0f);
            int fiveStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 1f);
            int oneStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 0f);
            int oneStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 1f);

            Assert.AreEqual(2, fiveStarMin);  // 2 * 1.00
            Assert.AreEqual(3, fiveStarMax);  // 2 * 1.25 = 2.5 -> 3
            Assert.AreEqual(1, oneStarMin);   // 2 * 0.50 = 1
            Assert.AreEqual(1, oneStarMax);   // 2 * 0.65 = 1.3 -> 1
        }

        [Test]
        public void PickUpTip_HealthAndCritAndVipAndTipUpgrade_MatchesFormula()
        {
            // VIP base 4, 5 stars roll 0.0 -> 4, health 50% -> 2, crit 1.5x -> 3
            int tip = TipCalculator.CalculatePickUpTip(_config, GuestType.VIP, 5, 50f, true, 0f);
            Assert.AreEqual(3, tip);

            // Normal base 2, 5 stars roll 0.0 -> 2, tip upgrade +25% -> 2.5 -> 3
            int upgradedNormal = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 0f, 0.25f);
            Assert.AreEqual(3, upgradedNormal);
        }

        [Test]
        public void CollisionDamage_HandlingUpgradeReducesDamage()
        {
            Assert.AreEqual(25f, TipCalculator.CalculateCollisionDamage(25f, 0f), 0.001f);
            Assert.AreEqual(13.75f, TipCalculator.CalculateCollisionDamage(25f, 0.45f), 0.001f);
        }
    }
}
