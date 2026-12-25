using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class PatienceTests
    {
        [Test]
        public void CustomerLeavesWhenTimeRunsOut()
        {
            Counter counter = Setup();
            counter.Present(new CustomerVisit { intent = DealIntent.Request, patience = 10f, patienceMax = 10f });

            counter.TickPatience(9f);
            Assert.IsFalse(counter.Visit.fled);
            counter.TickPatience(2f);
            Assert.IsTrue(counter.Visit.fled);
        }

        [Test]
        public void SecondNoStockSendsCustomerAway()
        {
            Counter counter = Setup();
            counter.Present(new CustomerVisit { intent = DealIntent.Request, patience = 10f, patienceMax = 10f });

            Assert.IsTrue(counter.SayNoStock());
            Assert.IsFalse(counter.SayNoStock());
            Assert.IsTrue(counter.Visit.fled);
        }

        static Counter Setup()
        {
            return new Counter(ScriptableObject.CreateInstance<ItemCatalog>(), ScriptableObject.CreateInstance<HeroCatalog>(),
                ScriptableObject.CreateInstance<RarityTable>(), new SeededRng(1), 100);
        }
    }
}
