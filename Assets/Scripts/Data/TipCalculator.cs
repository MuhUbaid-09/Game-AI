using System;
using UnityEngine;

namespace ValetNgebut.Data
{
    /// <summary>
    /// Pure stateless economy & damage formulas matching the GDD specifications.
    /// </summary>
    public static class TipCalculator
    {
        public static int CalculateDropOffTip(EconomyConfigSO cfg, GuestType guestType, bool isBonusSlot, float tipBonusRatio = 0f)
        {
            if (cfg == null) return 0;

            float baseTip = guestType == GuestType.VIP ? cfg.baseDropOffVip : cfg.baseDropOffNormal;
            float slotMult = isBonusSlot ? cfg.bonusSlotMultiplier : 1.0f;
            float upgradeMult = 1f + Mathf.Max(0f, tipBonusRatio);
            return (int)Math.Round(baseTip * slotMult * upgradeMult, MidpointRounding.AwayFromZero);
        }

        public static int CalculatePickUpTip(
            EconomyConfigSO cfg,
            GuestType guestType,
            int stars,
            float carHealth,
            bool isCrit,
            float randomRoll01,
            float tipBonusRatio = 0f)
        {
            if (cfg == null || stars <= 0) return 0;

            float basePickUp = guestType == GuestType.VIP ? cfg.basePickUpVip : cfg.basePickUpNormal;
            cfg.GetStarMultiplierRange(stars, out float minMult, out float maxMult);

            float t = Mathf.Clamp01(randomRoll01);
            float baseRoll = Mathf.Lerp(basePickUp * minMult, basePickUp * maxMult, t);

            float healthRatio = Mathf.Clamp01(carHealth / 100f);
            float upgradeMult = 1f + Mathf.Max(0f, tipBonusRatio);
            float critMult = isCrit ? cfg.critMultiplier : 1.0f;

            return (int)Math.Round(baseRoll * healthRatio * upgradeMult * critMult, MidpointRounding.AwayFromZero);
        }

        public static float CalculateCollisionDamage(float baseDamage, float handlingReductionRatio)
        {
            float clampedReduction = Mathf.Clamp(handlingReductionRatio, 0f, 0.9f);
            return Mathf.Max(0f, baseDamage * (1f - clampedReduction));
        }
    }
}
