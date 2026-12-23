using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class DayCycleTests
    {
        [Test]
        public void DayEndsAfterLimitAndRentIsPaid()
        {
            DayCycle day = Setup(100, out Counter counter);

            day.CallCustomer();
            day.CallCustomer();
            day.CallCustomer();
            Assert.AreEqual(2, day.Served);
            Assert.IsFalse(day.CanCallCustomer);

            day.EndDay();
            Assert.AreEqual(40, counter.Money);
            Assert.IsFalse(day.GameOver);

            day.StartNextDay();
            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(1, day.Served);
        }

        [Test]
        public void NoMoneyForRentEndsTheGame()
        {
            DayCycle day = Setup(10, out Counter counter);

            day.EndDay();
            day.StartNextDay();

            Assert.IsTrue(day.GameOver);
            Assert.AreEqual(1, day.Day);
            Assert.AreEqual(10, counter.Money);
        }

        static DayCycle Setup(int money, out Counter counter)
        {
            var items = ScriptableObject.CreateInstance<ItemCatalog>();
            var heroes = ScriptableObject.CreateInstance<HeroCatalog>();
            var table = ScriptableObject.CreateInstance<RarityTable>();
            counter = new Counter(items, heroes, table, new SeededRng(1), money);
            return new DayCycle(counter, heroes, items, new SeededRng(2), 2, 60);
        }
    }
}
