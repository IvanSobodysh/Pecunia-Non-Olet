using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class TradeTests
    {
        [Test]
        public void BoughtItemCanBeSoldToTheNextHero()
        {
            ItemDef sword = Item("sword", 40, ItemRarity.White, ItemCategory.Weapon);
            ItemCatalog catalog = Catalog(sword);
            RarityTable table = Whites();
            HeroTypeDef seller = Hero("seller", 1f, 1f, 1f);
            HeroTypeDef buyer = Hero("buyer", 1f, 1f, 1f);
            buyer.budgetMin = 100;
            buyer.budgetMax = 100;
            var factory = new CustomerFactory(catalog, Heroes(seller, buyer), table, new SeededRng(1));
            var counter = new Counter(catalog, Heroes(seller, buyer), table, new SeededRng(2), 100);

            CustomerVisit sale = factory.CreateSale(seller, sword, 100);
            counter.Present(sale);
            Assert.IsTrue(counter.TryAccept());
            Assert.AreEqual(60, counter.Money);
            Assert.AreEqual(sword.id, counter.Stock.Items[0].defId);

            CustomerVisit purchase = factory.CreatePurchase(buyer, counter.Stock);
            Assert.AreEqual(DealIntent.Buy, purchase.intent);
            Assert.AreEqual(sale.item.uid, purchase.item.uid);
            Assert.AreEqual(40, purchase.price);
            counter.Present(purchase);

            Assert.IsTrue(counter.TryAccept());
            Assert.AreEqual(100, counter.Money);
            Assert.AreEqual(0, counter.Stock.Items.Count);
            Assert.AreEqual("buy", counter.Journal.Entries[0].kind);
            Assert.AreEqual("sell", counter.Journal.Entries[1].kind);
        }

        [Test]
        public void RogueAsksThePriceOfAPristineFake()
        {
            ItemDef sword = Item("sword", 40, ItemRarity.White, ItemCategory.Weapon);
            HeroTypeDef rogue = Hero("rogue", 1f, 1f, 1f);
            rogue.plantsFakes = true;
            var factory = new CustomerFactory(Catalog(sword), Heroes(rogue), Whites(), new SeededRng(3));

            CustomerVisit visit = factory.CreateSale(rogue, sword, 30);

            Assert.AreEqual(30, visit.item.condition);
            Assert.AreEqual(100, visit.claimedCondition);
            Assert.AreEqual(40, visit.price);
            Assert.AreEqual("фальшивка", visit.item.hiddenTrait);
        }

        [Test]
        public void InspectionRevealsOneFactPerSecondAndRogueFlees()
        {
            ItemDef sword = Item("sword", 40, ItemRarity.White, ItemCategory.Weapon);
            HeroTypeDef rogue = Hero("rogue", 1f, 1f, 1f);
            rogue.inspectionNervePerSecond = 40f;
            var factory = new CustomerFactory(Catalog(sword), Heroes(rogue), Whites(), new SeededRng(4));
            var counter = new Counter(Catalog(sword), Heroes(rogue), Whites(), new SeededRng(5), 100);
            counter.Present(factory.CreateSale(rogue, sword, 80));

            counter.TickInspection(1f);
            Assert.AreEqual(1, counter.Visit.revealedFacts);
            Assert.AreEqual(40f, counter.Visit.nervousness);

            counter.TickInspection(2f);
            Assert.IsTrue(counter.Visit.fled);
            Assert.AreEqual("flee", counter.Journal.Entries[0].kind);
            Assert.IsFalse(counter.TryAccept());
        }

        [Test]
        public void VillageHeroWillNotBuyPastThePriceCap()
        {
            ItemDef cheap = Item("pelt", 10, ItemRarity.White, ItemCategory.Material);
            ItemDef dear = Item("amulet", 80, ItemRarity.White, ItemCategory.Trinket);
            HeroTypeDef village = Hero("village", 1f, 1f, 1f);
            village.budgetMin = 100;
            village.budgetMax = 100;
            village.maxBuyPrice = 20;
            var catalog = Catalog(cheap, dear);
            var factory = new CustomerFactory(catalog, Heroes(village), Whites(), new SeededRng(6));
            var stock = new Inventory();
            stock.Add(ItemFactory.Create(cheap, 100, 0));
            stock.Add(ItemFactory.Create(dear, 100, 0));

            CustomerVisit visit = factory.CreatePurchase(village, stock);

            Assert.AreEqual("pelt", visit.item.defId);
            Assert.IsNull(factory.CreatePurchase(village, StockOf(dear)));
        }

        static Inventory StockOf(ItemDef def)
        {
            var stock = new Inventory();
            stock.Add(ItemFactory.Create(def, 100, 0));
            return stock;
        }

        static ItemDef Item(string id, int price, ItemRarity rarity, ItemCategory category)
        {
            ItemDef def = ScriptableObject.CreateInstance<ItemDef>();
            def.id = id;
            def.basePrice = price;
            def.rarity = rarity;
            def.category = category;
            return def;
        }

        static ItemCatalog Catalog(params ItemDef[] items)
        {
            ItemCatalog catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            catalog.items = items;
            return catalog;
        }

        static RarityTable Whites()
        {
            RarityTable table = ScriptableObject.CreateInstance<RarityTable>();
            table.rules = new[]
            {
                new RarityRule { rarity = ItemRarity.White, priceMultiplier = 1f }
            };
            return table;
        }

        static HeroTypeDef Hero(string id, float knowledge, float sell, float buy)
        {
            HeroTypeDef type = ScriptableObject.CreateInstance<HeroTypeDef>();
            type.id = id;
            type.displayName = id;
            type.priceKnowledge = knowledge;
            type.sellPriceMultiplier = sell;
            type.buyPriceMultiplier = buy;
            type.budgetMin = 10;
            type.budgetMax = 10;
            type.spawnWeight = 1f;
            type.inspectionNervePerSecond = 10f;
            return type;
        }

        static HeroCatalog Heroes(params HeroTypeDef[] types)
        {
            HeroCatalog catalog = ScriptableObject.CreateInstance<HeroCatalog>();
            catalog.types = types;
            return catalog;
        }
    }
}
