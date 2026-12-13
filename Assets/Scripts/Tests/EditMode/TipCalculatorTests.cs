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
        public void DropOffTip_NormalAndVipAndBonusSlot_MatchesGddFormula()
        {
            Assert.AreEqual(10, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, false));
            Assert.AreEqual(13, TipCalculator.CalculateDropOffTip(_config, GuestType.Normal, true)); // 10 * 1.25 = 12.5 -> 13
            Assert.AreEqual(20, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, false));
            Assert.AreEqual(25, TipCalculator.CalculateDropOffTip(_config, GuestType.VIP, true)); // 20 * 1.25 = 25
        }

        [Test]
        public void PickUpTip_FiveStarsVsOneStar_ScalesByStarMultiplierRange()
        {
            int fiveStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 0f);
            int fiveStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 5, 100f, false, 1f);
            int oneStarMin = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 0f);
            int oneStarMax = TipCalculator.CalculatePickUpTip(_config, GuestType.Normal, 1, 100f, false, 1f);

            Assert.AreEqual(40, fiveStarMin);  // 40 * 1.00
            Assert.AreEqual(48, fiveStarMax);  // 40 * 1.20
            Assert.AreEqual(10, oneStarMin);   // 40 * 0.25
            Assert.AreEqual(18, oneStarMax);   // 40 * 0.45
        }

        [Test]
        public void PickUpTip_HealthAndCritAndVip_MatchesGddFormula()
        {
            // VIP base 80, 5 stars roll 0.0 -> 80, health 50% -> 40, crit 1.5x -> 60
            int tip = TipCalculator.CalculatePickUpTip(_config, GuestType.VIP, 5, 50f, true, 0f);
            Assert.AreEqual(60, tip);
        }

        [Test]
        public void CollisionDamage_HandlingUpgradeReducesDamage()
        {
            Assert.AreEqual(25f, TipCalculator.CalculateCollisionDamage(25f, 0f), 0.001f);
            Assert.AreEqual(13.75f, TipCalculator.CalculateCollisionDamage(25f, 0.45f), 0.001f);
        }
    }
}
