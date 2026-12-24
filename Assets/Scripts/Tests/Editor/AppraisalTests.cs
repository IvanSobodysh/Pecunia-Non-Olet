using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;

namespace Pecunia.Tests
{
    public sealed class AppraisalTests
    {
        [Test]
        public void LoupeNarrowsToTruthAndExposesFake()
        {
            var item = new ItemInstance { apparentPower = 80, truePower = 3, appraisalBias = 0.5f };

            Assert.IsFalse(Appraisal.HasEvidence(item, 0));
            Assert.IsTrue(Appraisal.HasEvidence(item, 3));
            Appraisal.Range(item, Appraisal.Steps, out int low, out int high);
            Assert.AreEqual(3, low);
            Assert.AreEqual(3, high);
        }

        [Test]
        public void GenuineItemGivesNoEvidence()
        {
            var item = new ItemInstance { apparentPower = 20, truePower = 20, appraisalBias = 0.5f };

            for (int step = 1; step <= Appraisal.Steps; step++)
                Assert.IsFalse(Appraisal.HasEvidence(item, step));
        }
    }
}
