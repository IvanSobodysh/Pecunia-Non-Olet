using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class DayPhaseTests
    {
        [Test]
        public void DayGoesFromMorningToEvening()
        {
            var items = ScriptableObject.CreateInstance<ItemCatalog>();
            var heroes = ScriptableObject.CreateInstance<HeroCatalog>();
            var table = ScriptableObject.CreateInstance<RarityTable>();
            var counter = new Counter(items, heroes, table, new SeededRng(1), 100);
            var day = new DayCycle(counter, heroes, items, new SeededRng(2), 3, 10);

            day.CallCustomer();
            Assert.AreEqual(DayPhase.Morning, day.Phase);
            day.CallCustomer();
            Assert.AreEqual(DayPhase.Day, day.Phase);
            day.CallCustomer();
            Assert.AreEqual(DayPhase.Evening, day.Phase);
        }
    }
}
