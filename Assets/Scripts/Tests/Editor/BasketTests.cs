using System.Collections.Generic;
using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class BasketTests
    {
        [Test]
        public void TwoItemsAreBoughtForOnePrice()
        {
            var sword = ScriptableObject.CreateInstance<ItemDef>();
            sword.id = "sword";
            sword.basePrice = 100;
            var hero = ScriptableObject.CreateInstance<HeroTypeDef>();
            hero.id = "hero";
            var items = ScriptableObject.CreateInstance<ItemCatalog>();
            items.items = new[] { sword };
            var heroes = ScriptableObject.CreateInstance<HeroCatalog>();
            heroes.types = new[] { hero };
            var table = ScriptableObject.CreateInstance<RarityTable>();
            table.rules = new[] { new RarityRule { rarity = ItemRarity.White, priceMultiplier = 1f } };

            var counter = new Counter(items, heroes, table, new SeededRng(1), 1000);
            CustomerVisit visit = new CustomerFactory(items, heroes, table, new SeededRng(2)).CreateSale(hero, sword, 100);
            visit.bag.Add(visit.item);
            visit.bag.Add(ItemFactory.Create(sword, 100, 0));
            counter.Present(visit);

            var lot = new List<ItemInstance>(visit.bag);
            int total = counter.AskTotal(lot);

            Assert.AreEqual(OfferResult.Accepted, counter.BuyBasket(lot, total));
            Assert.AreEqual(2, counter.Stock.Items.Count);
            Assert.AreEqual(1000 - total, counter.Money);
        }
    }
}
