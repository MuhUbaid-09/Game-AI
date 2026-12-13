using NUnit.Framework;
using UnityEngine;
using ValetNgebut.World;

namespace ValetNgebut.Tests.EditMode
{
    public class AutoSnapCriteriaTests
    {
        [Test]
        public void EvaluateSnapCriteria_ForwardAlignedAndSlow_Passes()
        {
            bool canSnap = ParkingSlot.EvaluateSnapCriteria(
                new Vector2(5f, 2f), 0f,
                new Vector2(5.15f, 2.10f), 15f, 0.25f,
                out float targetRot);

            Assert.IsTrue(canSnap);
            Assert.AreEqual(0f, targetRot, 0.01f);
        }

        [Test]
        public void EvaluateSnapCriteria_Reverse180AlignedAndSlow_PassesAndSnapsTo180()
        {
            bool canSnap = ParkingSlot.EvaluateSnapCriteria(
                new Vector2(5f, 2f), 0f,
                new Vector2(5.10f, 1.90f), 192f, 0.20f,
                out float targetRot);

            Assert.IsTrue(canSnap);
            Assert.AreEqual(180f, targetRot, 0.01f);
        }

        [Test]
        public void EvaluateSnapCriteria_TooFastOrTooFarOrBadAngle_Fails()
        {
            // Too fast (>= 0.40)
            Assert.IsFalse(ParkingSlot.EvaluateSnapCriteria(
                Vector2.zero, 0f, Vector2.zero, 0f, 0.45f, out _));

            // Too far (> 0.28)
            Assert.IsFalse(ParkingSlot.EvaluateSnapCriteria(
                Vector2.zero, 0f, new Vector2(0.35f, 0f), 0f, 0.1f, out _));

            // Angle > 20 deg
            Assert.IsFalse(ParkingSlot.EvaluateSnapCriteria(
                Vector2.zero, 0f, Vector2.zero, 25f, 0.1f, out _));
        }
    }
}
