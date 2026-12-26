using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class AppraisalTests
    {
        [Test]
        public void LoupeFindsFakePlus()
        {
            var item = new ItemInstance { shownPlus = 11, plus = 1, appraisalBias = 0.5f };

            Assert.IsFalse(Appraisal.HasEvidence(item, 0));
            Assert.IsTrue(Appraisal.HasEvidence(item, 3));
            Appraisal.Range(item, Appraisal.Steps, out int low, out int high);
            Assert.AreEqual(1, low);
            Assert.AreEqual(1, high);
        }

        [Test]
        public void GenuineItemGivesNoEvidence()
        {
            var item = new ItemInstance { shownPlus = 5, plus = 5, appraisalBias = 0.5f };

            for (int step = 1; step <= Appraisal.Steps; step++)
                Assert.IsFalse(Appraisal.HasEvidence(item, step));
        }

        [Test]
        public void PriceFollowsPlusAndCondition()
        {
            var sword = ScriptableObject.CreateInstance<ItemDef>();
            sword.basePrice = 500;

            Assert.AreEqual(500, Appraisal.Value(sword, 100, 0));
            Assert.AreEqual(680, Appraisal.Value(sword, 54, 4));
        }
    }
}
