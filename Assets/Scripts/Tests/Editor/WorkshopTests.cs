using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class WorkshopTests
    {
        [Test]
        public void AssortmentFollowsTheRatingTable()
        {
            Assert.AreEqual(2, Counter.MaxLevel(ItemRarity.White, 0));
            Assert.AreEqual(0, Counter.MaxLevel(ItemRarity.Green, 10));
            Assert.AreEqual(2, Counter.MaxLevel(ItemRarity.Green, 20));
            Assert.AreEqual(10, Counter.MaxLevel(ItemRarity.Purple, 100));
        }

        [Test]
        public void PotionsAreBoughtByTen()
        {
            var potion = ScriptableObject.CreateInstance<ItemDef>();
            potion.id = "potion";
            potion.category = ItemCategory.Consumable;
            potion.basePrice = 10;
            potion.level = 1;
            var items = ScriptableObject.CreateInstance<ItemCatalog>();
            items.items = new[] { potion };
            var counter = new Counter(items, ScriptableObject.CreateInstance<HeroCatalog>(),
                ScriptableObject.CreateInstance<RarityTable>(), new SeededRng(1), 100);

            Assert.IsTrue(counter.BuyFromMaster(Shop.Apothecary, potion));
            Assert.AreEqual(10, counter.Stock.Items.Count);
            Assert.AreEqual(20, counter.Money);
            Assert.AreEqual(3, counter.ShopRating(Shop.Apothecary));
        }
    }
}
