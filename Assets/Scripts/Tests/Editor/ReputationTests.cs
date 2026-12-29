using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class ReputationTests
    {
        [Test]
        public void CancellingHurtsHeroAndShop()
        {
            var counter = new Counter(ScriptableObject.CreateInstance<ItemCatalog>(), ScriptableObject.CreateInstance<HeroCatalog>(),
                ScriptableObject.CreateInstance<RarityTable>(), new SeededRng(1), 100);
            var hero = new HeroInstance { trust = 50 };
            counter.Present(new CustomerVisit { hero = hero, intent = DealIntent.Request });

            counter.Cancel();

            Assert.AreEqual(40, hero.trust);
            Assert.IsTrue(counter.Rating < 50);
        }
    }
}
