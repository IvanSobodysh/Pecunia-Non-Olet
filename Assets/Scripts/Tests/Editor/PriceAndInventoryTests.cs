using System.Collections.Generic;
using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class PriceAndInventoryTests
    {
        [Test]
        public void FullConditionWhiteItemKeepsBasePrice()
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.basePrice = 100;

            int price = PriceCalculator.Calculate(def, 100, 1f, null);

            Assert.AreEqual(100, price);
        }

        [Test]
        public void BrokenConditionKeepsThirtyPercent()
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.basePrice = 100;

            int price = PriceCalculator.Calculate(def, 0, 1f, null);

            Assert.AreEqual(30, price);
        }

        [Test]
        public void ModifiersAddThenMultiply()
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.basePrice = 100;
            var modifiers = new List<PriceModifier>
            {
                new PriceModifier("bonus", ModifierOp.Add, 20f),
                new PriceModifier("forest", ModifierOp.Mul, 1.25f)
            };

            int price = PriceCalculator.Calculate(def, 100, 1f, modifiers);

            Assert.AreEqual(150, price);
        }

        [Test]
        public void InventoryAddFindRemoveRaisesChanged()
        {
            var inventory = new Inventory();
            int changes = 0;
            inventory.Changed += () => changes++;
            var item = new ItemInstance { uid = "a", defId = "sword", condition = 80 };

            inventory.Add(item);

            Assert.AreSame(item, inventory.Find("a"));
            Assert.IsTrue(inventory.Remove("a"));
            Assert.IsNull(inventory.Find("a"));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void FactoryCopiesLatentTraitAndClampsCondition()
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.id = "amulet";
            def.latentTrait = "теплий";

            ItemInstance item = ItemFactory.Create(def, 140, -5);

            Assert.AreEqual("amulet", item.defId);
            Assert.AreEqual(100, item.condition);
            Assert.AreEqual(0, item.buyPrice);
            Assert.AreEqual("теплий", item.hiddenTrait);
            Assert.IsFalse(string.IsNullOrEmpty(item.uid));
        }
    }
}
