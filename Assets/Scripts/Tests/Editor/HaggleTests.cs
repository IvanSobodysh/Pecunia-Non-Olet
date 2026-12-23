using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class HaggleTests
    {
        [Test]
        public void LowOfferGetsCounterThenDeal()
        {
            Counter counter = Setup(out CustomerVisit visit);

            Assert.AreEqual(OfferResult.Countered, counter.MakeOffer(visit.limit - 1));
            Assert.AreEqual(OfferResult.Accepted, counter.MakeOffer(visit.limit));
            Assert.AreEqual(1, counter.Stock.Items[0].ownerHistory.Count);
        }

        [Test]
        public void HeroLeavesWhenPatienceRunsOut()
        {
            Counter counter = Setup(out CustomerVisit visit);

            Assert.AreEqual(OfferResult.Countered, counter.MakeOffer(visit.limit - 1));
            Assert.AreEqual(OfferResult.Countered, counter.MakeOffer(visit.limit - 1));
            Assert.AreEqual(OfferResult.Left, counter.MakeOffer(visit.limit - 1));
            Assert.AreEqual(OfferResult.Invalid, counter.MakeOffer(visit.limit));
        }

        static Counter Setup(out CustomerVisit visit)
        {
            var sword = ScriptableObject.CreateInstance<ItemDef>();
            sword.id = "sword";
            sword.basePrice = 100;

            var hero = ScriptableObject.CreateInstance<HeroTypeDef>();
            hero.id = "hero";
            hero.priceKnowledge = 1f;
            hero.patience = 1f;

            var items = ScriptableObject.CreateInstance<ItemCatalog>();
            items.items = new[] { sword };
            var heroes = ScriptableObject.CreateInstance<HeroCatalog>();
            heroes.types = new[] { hero };
            var table = ScriptableObject.CreateInstance<RarityTable>();
            table.rules = new[] { new RarityRule { rarity = ItemRarity.White, priceMultiplier = 1f } };

            var counter = new Counter(items, heroes, table, new SeededRng(1), 500);
            visit = new CustomerFactory(items, heroes, table, new SeededRng(2)).CreateSale(hero, sword, 100);
            counter.Present(visit);
            return counter;
        }
    }
}
