using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public sealed class CustomerFactory
    {
        readonly ItemCatalog items;
        readonly HeroCatalog heroes;
        readonly RarityTable rarities;
        readonly SeededRng rng;

        public CustomerFactory(ItemCatalog items, HeroCatalog heroes, RarityTable rarities, SeededRng rng)
        {
            this.items = items;
            this.heroes = heroes;
            this.rarities = rarities;
            this.rng = rng;
        }

        public HeroTypeDef FindHero(string id)
        {
            return heroes != null ? heroes.Find(id) : null;
        }

        public HeroTypeDef RollHero()
        {
            HeroTypeDef[] types = heroes != null ? heroes.types : null;
            if (types == null || types.Length == 0)
                return null;

            float total = 0f;
            for (int i = 0; i < types.Length; i++)
            {
                HeroTypeDef type = types[i];
                if (type != null && type.spawnWeight > 0f)
                    total += type.spawnWeight;
            }

            if (total <= 0f)
                return First(types);

            float roll = rng.NextFloat() * total;
            for (int i = 0; i < types.Length; i++)
            {
                HeroTypeDef type = types[i];
                if (type == null || type.spawnWeight <= 0f)
                    continue;

                roll -= type.spawnWeight;
                if (roll <= 0f)
                    return type;
            }

            return types[types.Length - 1];
        }

        public CustomerVisit CreateSale(HeroTypeDef type, ItemDef def, int condition)
        {
            if (type == null || def == null)
                return null;

            ItemInstance item = ItemFactory.Create(def, condition, 0);
            bool fake = type.plantsFakes;
            if (fake && string.IsNullOrEmpty(item.hiddenTrait))
                item.hiddenTrait = "фальшивка";

            int claimed = fake ? 100 : item.condition;
            int basis = fake ? 100 : item.condition;
            int price = Quote(PriceOf(def, basis), type.sellPriceMultiplier, type.priceKnowledge);
            return Visit(type, DealIntent.Sell, item, price, claimed);
        }

        public CustomerVisit CreateSaleFromCatalog(HeroTypeDef type)
        {
            ItemDef def = PickCatalog(type);
            if (type == null || def == null)
                return null;

            int condition = type.plantsFakes ? rng.NextInt(20, 46) : rng.NextInt(40, 101);
            // Добра репутація приносить кращий товар, погана — пошарпаний.
            if (Rating > 65 && rng.NextFloat() < 0.35f)
            {
                ItemDef better = PickWeighted(items.items);
                if (better != null && better.rarity > def.rarity)
                    def = better;
            }
            else if (Rating < 35)
                condition = Mathf.Max(5, condition - 15);

            CustomerVisit visit = CreateSale(type, def, Condition(condition));
            Disguise(type, def, visit);
            ApplyEventPrice(def, visit);
            return visit;
        }

        public CustomerVisit CreatePurchase(HeroTypeDef type, Inventory stock)
        {
            if (type == null || stock == null)
                return null;

            HeroInstance hero = MakeHero(type);
            var fits = new List<Offer>();
            IReadOnlyList<ItemInstance> stockItems = stock.Items;
            for (int i = 0; i < stockItems.Count; i++)
            {
                ItemInstance item = stockItems[i];
                ItemDef def = items != null ? items.Find(item.defId) : null;
                if (def == null)
                    continue;

                int truePrice = PriceOf(def, item.condition);
                if (type.maxBuyPrice > 0 && truePrice > type.maxBuyPrice)
                    continue;

                int price = Quote(truePrice, type.buyPriceMultiplier, type.priceKnowledge);
                if (price > hero.money)
                    continue;

                fits.Add(new Offer(item, def, price));
            }

            fits = Prefer(type, fits);
            if (type.minRarityWanted > ItemRarity.White)
            {
                var rare = new List<Offer>();
                for (int i = 0; i < fits.Count; i++)
                {
                    if (fits[i].Def.rarity >= type.minRarityWanted)
                        rare.Add(fits[i]);
                }

                if (rare.Count == 0)
                    return null;

                Offer rarest = Rarest(rare);
                return Haggle(type, new CustomerVisit
                {
                    hero = hero,
                    intent = DealIntent.Buy,
                    item = rarest.Item,
                    price = rarest.Price,
                    claimedCondition = rarest.Item.condition
                });
            }

            if (fits.Count == 0)
                return null;

            Offer pick = fits[rng.NextIndex(fits.Count)];

            return Haggle(type, new CustomerVisit
            {
                hero = hero,
                intent = DealIntent.Buy,
                item = pick.Item,
                price = pick.Price,
                claimedCondition = pick.Item.condition
            });
        }

        static int RollPlus(SeededRng roll)
        {
            float value = roll.NextFloat();
            return value < 0.6f ? 0 : value < 0.85f ? roll.NextInt(1, 4) : value < 0.97f ? roll.NextInt(4, 7) : roll.NextInt(7, 9);
        }

        // Заточка буває чесною або намальованою стразами.
        void Disguise(HeroTypeDef type, ItemDef def, CustomerVisit visit)
        {
            if (visit == null)
                return;

            ItemInstance item = visit.item;
            item.appraisalBias = rng.NextInt(20, 81) / 100f;
            if (Appraisal.IsGear(def))
            {
                bool fake = rng.NextFloat() < (type.plantsFakes ? 0.8f : 0.2f);
                item.plus = fake ? rng.NextInt(0, 3) : RollPlus(rng);
                item.shownPlus = fake ? Mathf.Min(Appraisal.MaxPlus, item.plus + rng.NextInt(4, 11)) : item.plus;
            }

            // Продавець просить від 60% до 130% ринкової ціни.
            float ask = Mathf.Clamp(type.sellPriceMultiplier, 0.6f, 1.3f) * (rng.NextInt(90, 111) / 100f);
            visit.price = Mathf.Max(1, Mathf.RoundToInt(PriceOf(def, item.condition, item.shownPlus) * ask));
            Haggle(type, visit);
        }

        public CustomerVisit CreateRequest(HeroTypeDef type, Inventory stock)
        {
            if (type == null)
                return null;

            ItemCategory want = (ItemCategory)ItemCategory.Weapon;
            ItemDef inStock = null;
            HeroInstance hero = MakeHero(type);
            var affordable = new List<ItemDef>();
            if (stock != null)
            {
                for (int i = 0; i < stock.Items.Count; i++)
                {
                    ItemDef def = items.Find(stock.Items[i].defId);
                    if (def != null && Suits(type, def, hero.discipline))
                        affordable.Add(def);
                }
            }

            if (affordable.Count > 0 && rng.NextFloat() < 0.75f)
                inStock = affordable[rng.NextIndex(affordable.Count)];

            if (inStock != null)
                want = inStock.category;
            else
            {
                ItemCategory[] gear = { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Trinket };
                want = gear[rng.NextIndex(gear.Length)];
            }

            string wanted = Specific(want) ? PickWanted(want, inStock, null) : null;
            ItemDef sample = wanted != null ? items.Find(wanted) : inStock ?? Sample(type, want, hero.discipline);
            int count = wanted != null ? rng.NextInt(2, 11) : 1;
            int price = (sample != null ? PriceOf(sample, 100, 0) : 50) * count;

            return new CustomerVisit
            {
                hero = hero,
                intent = DealIntent.Request,
                wantCategory = want,
                wantRarity = ItemRarity.White,
                levelMin = type.levelMin,
                levelMax = type.levelMax,
                // Бюджет округлений, щоб його було легко запам'ятати.
                budget = Mathf.Max(10, Mathf.RoundToInt(price * rng.NextInt(100, 161) / 1000f) * 10),
                patience = Mathf.Max(5f, type.waitSeconds),
                patienceMax = Mathf.Max(5f, type.waitSeconds),
                wantDefId = wanted,
                wantCount = count
            };
        }

        static bool Suits(HeroTypeDef type, ItemDef def, Discipline who)
        {
            return !Appraisal.IsGear(def) || (def.level >= type.levelMin && def.level <= type.levelMax
                && Wears(who, def));
        }

        public static bool Wears(Discipline who, ItemDef def)
        {
            return def.discipline == Discipline.Any || def.discipline == who;
        }

        ItemDef Sample(HeroTypeDef type, ItemCategory category, Discipline who)
        {
            var pool = new List<ItemDef>();
            foreach (ItemDef def in items.items)
            {
                if (def != null && def.category == category && Suits(type, def, who))
                    pool.Add(def);
            }

            return pool.Count > 0 ? PickWeighted(pool) : null;
        }

        public EventDef ActiveEvent { get; set; }
        readonly List<HeroInstance> known = new List<HeroInstance>();
        public IReadOnlyList<HeroInstance> Known => known;
        public int Rating { get; set; } = 50;

        int Condition(int value)
        {
            return Mathf.Clamp(value + (ActiveEvent != null ? ActiveEvent.conditionShift : 0), 5, 100);
        }

        void ApplyEventPrice(ItemDef def, CustomerVisit visit)
        {
            if (ActiveEvent == null || visit == null)
                return;

            float multiplier = ActiveEvent.PriceFor(ActiveEvent.sellerPrice, def.category);
            visit.price = Mathf.Max(1, Mathf.RoundToInt(visit.price * multiplier));
            visit.limit = Mathf.Max(1, Mathf.RoundToInt(visit.limit * multiplier));
        }

        // Тематичний мішок героя; головна річ візиту лежить першою.
        public void FillBag(CustomerVisit visit)
        {
            if (visit == null || visit.hero == null)
                return;

            visit.bag.Clear();
            if (visit.intent == DealIntent.Sell && visit.item != null)
                visit.bag.Add(visit.item);

            var theme = new List<ItemDef>();
            foreach (ItemDef def in items.items)
            {
                if (def != null && Carries(visit.hero.typeId, def.category))
                    theme.Add(def);
            }

            int count = rng.NextInt(5, 13);
            for (int i = 0; i < count && theme.Count > 0; i++)
            {
                ItemDef def = PickWeighted(theme);
                if (def != null)
                    {
                    ItemInstance extraItem = ItemFactory.Create(def, Condition(rng.NextInt(30, 101)), 0);
                    if (Appraisal.IsGear(def))
                        extraItem.plus = extraItem.shownPlus = RollPlus(rng);
                    visit.bag.Add(extraItem);
                    // Зілля та ресурси герої носять пачками.
                    for (int extra = Appraisal.IsGear(def) ? 0 : rng.NextInt(0, 4); extra > 0; extra--)
                        visit.bag.Add(ItemFactory.Create(def, 100, 0));
                }
            }

            // Герой сам викладає на поличку те, що хоче продати.
            visit.shelf.Clear();
            if (visit.intent != DealIntent.Sell || visit.item == null)
                return;

            visit.shelf.Add(visit.item);
            int shelfExtra = rng.NextInt(0, 3);
            for (int i = 1; i < visit.bag.Count && shelfExtra > 0; i++, shelfExtra--)
                visit.shelf.Add(visit.bag[i]);
        }

        // Зілля, матеріали й мотлох просять конкретні, спорядження будь-яке з категорії.
        static bool Specific(ItemCategory category)
        {
            return category == ItemCategory.Material || category == ItemCategory.Consumable
                || category == ItemCategory.Junk;
        }

        string PickWanted(ItemCategory category, ItemDef preferred, string except)
        {
            if (preferred != null && preferred.id != except && rng.NextFloat() < 0.75f)
                return preferred.id;

            var pool = new List<ItemDef>();
            foreach (ItemDef def in items.items)
            {
                if (def != null && def.category == category && def.id != except)
                    pool.Add(def);
            }

            ItemDef picked = pool.Count > 0 ? PickWeighted(pool) : null;
            return picked != null ? picked.id : null;
        }

        // Друге бажання: найчастіше зілля чи ресурси, інколи інше спорядження.
        public bool NewWish(CustomerVisit visit, HeroTypeDef type, Inventory stock)
        {
            ItemCategory old = visit.wantCategory;
            if (rng.NextFloat() < 0.65f)
            {
                ItemCategory category = rng.NextFloat() < 0.7f ? ItemCategory.Consumable : ItemCategory.Material;
                ItemDef onShelf = null;
                for (int i = 0; stock != null && i < stock.Items.Count && onShelf == null; i++)
                {
                    ItemDef def = items.Find(stock.Items[i].defId);
                    if (def != null && def.category == category && def.id != visit.wantDefId)
                        onShelf = def;
                }

                string id = PickWanted(category, onShelf, visit.wantDefId);
                ItemDef wanted = id != null ? items.Find(id) : null;
                if (wanted == null)
                    return false;

                visit.wantCategory = category;
                visit.wantDefId = id;
                visit.wantCount = rng.NextInt(2, 11);
                visit.budget = Budget(PriceOf(wanted, 100, 0) * visit.wantCount);
                return true;
            }

            ItemCategory[] gear = { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Trinket };
            ItemCategory next = gear[rng.NextIndex(gear.Length)];
            if (next == old)
                next = gear[((int)next + 1) % gear.Length];
            ItemDef sample = Sample(type, next, visit.hero.discipline);
            if (sample == null)
                return false;

            visit.wantCategory = next;
            visit.wantDefId = null;
            visit.wantCount = 1;
            visit.levelMin = type.levelMin;
            visit.levelMax = type.levelMax;
            visit.budget = Budget(PriceOf(sample, 100, 0));
            return true;
        }

        int Budget(int price)
        {
            return Mathf.Max(10, Mathf.RoundToInt(price * rng.NextInt(100, 161) / 1000f) * 10);
        }

        public ItemDef Find(string id)
        {
            return items.Find(id);
        }

        static bool Carries(string hero, ItemCategory category)
        {
            bool loot = category == ItemCategory.Material || category == ItemCategory.Consumable;
            switch (hero)
            {
                case "village": return category == ItemCategory.Junk || loot;
                case "mage": return category == ItemCategory.Trinket || loot;
                case "rogue": return category == ItemCategory.Trinket || category == ItemCategory.Junk || category == ItemCategory.Material;
                default: return category != ItemCategory.Junk;
            }
        }

        public int PriceOf(ItemDef def, int condition, int plus = 0)
        {
            return Appraisal.Value(def, condition, plus);
        }

        ItemDef PickCatalog(HeroTypeDef type)
        {
            ItemDef[] all = items != null ? items.items : null;
            if (type == null || all == null || all.Length == 0)
                return null;

            var preferred = new List<ItemDef>();
            for (int i = 0; i < all.Length; i++)
            {
                ItemDef def = all[i];
                if (def == null)
                    continue;
                if (type.prefersJunk && IsJunk(def))
                    preferred.Add(def);
            }

            if (preferred.Count == 0)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null)
                        preferred.Add(all[i]);
                }
            }

            if (preferred.Count == 0)
                return null;

            return PickWeighted(preferred);
        }

        static readonly int[] RarityWeights = { 40, 28, 17, 9, 4, 2 };

        // Рідкісне трапляється рідко.
        public ItemDef PickWeighted(IReadOnlyList<ItemDef> defs)
        {
            int total = 0;
            for (int i = 0; i < defs.Count; i++)
                total += defs[i] != null ? RarityWeights[(int)defs[i].rarity] : 0;
            if (total <= 0)
                return null;

            int roll = rng.NextInt(0, total);
            for (int i = 0; i < defs.Count; i++)
            {
                if (defs[i] == null)
                    continue;
                roll -= RarityWeights[(int)defs[i].rarity];
                if (roll < 0)
                    return defs[i];
            }

            return null;
        }

        int Quote(int truePrice, float bias, float knowledge)
        {
            float honest = truePrice * bias;
            float known = Mathf.Clamp01(knowledge);
            if (known >= 1f)
                return Mathf.Max(1, Mathf.RoundToInt(honest));

            float wild = truePrice * (rng.NextInt(50, 161) / 100f);
            float blended = wild + (honest - wild) * known;
            return Mathf.Max(1, Mathf.RoundToInt(blended));
        }

        CustomerVisit Visit(HeroTypeDef type, DealIntent intent, ItemInstance item, int price, int claimed)
        {
            return Haggle(type, new CustomerVisit
            {
                hero = MakeHero(type),
                intent = intent,
                item = item,
                price = price,
                claimedCondition = claimed
            });
        }

        // Прихована межа героя: чим краще знає ціни, тим менше поступається.
        static CustomerVisit Haggle(HeroTypeDef type, CustomerVisit visit)
        {
            float margin = Mathf.Lerp(0.35f, 0.08f, type.priceKnowledge);
            visit.patience = visit.patienceMax = Mathf.Max(5f, type.waitSeconds);

            if (visit.intent == DealIntent.Sell)
            {
                visit.limit = Mathf.Max(1, Mathf.RoundToInt(visit.price * (1f - margin)));
                return visit;
            }

            int limit = Mathf.RoundToInt(visit.price * (1f + margin));
            limit = Mathf.Min(limit, visit.hero.money);
            if (type.maxBuyPrice > 0)
                limit = Mathf.Min(limit, type.maxBuyPrice);
            visit.limit = Mathf.Max(visit.price, limit);
            return visit;
        }

        public HeroInstance Reserved { get; set; }

        public HeroInstance MakeHero(HeroTypeDef type)
        {
            if (Reserved != null && Reserved.typeId == type.id)
            {
                HeroInstance queued = Reserved;
                Reserved = null;
                return queued;
            }

            int min = Mathf.Min(type.budgetMin, type.budgetMax);
            int max = Mathf.Max(type.budgetMin, type.budgetMax);
            int money = min >= max ? min : rng.NextInt(min, max + 1);
            // Старі знайомі повертаються з тим самим ім'ям і виглядом.
            if (rng.NextFloat() < 0.55f)
            {
                List<HeroInstance> regulars = known.FindAll(h => h.alive && h.typeId == type.id);
                if (regulars.Count > 0)
                {
                    HeroInstance old = regulars[rng.NextIndex(regulars.Count)];
                    old.money = Mathf.Max(0, money);
                    return old;
                }
            }

            string name = type.displayName;
            if (type.namePool != null && type.namePool.Length > 0)
            {
                string picked = type.namePool[rng.NextIndex(type.namePool.Length)];
                if (!string.IsNullOrEmpty(picked))
                    name = picked;
            }

            var hero = new HeroInstance
            {
                uid = System.Guid.NewGuid().ToString("N"),
                typeId = type.id,
                name = name,
                money = Mathf.Max(0, money),
                alive = true,
                look = rng.NextInt(0, 1000000),
                trust = rng.NextInt(40, 61)
            };
            hero.discipline = type.id == "mage" ? Discipline.Mage
                : rng.NextFloat() < (type.id == "champion" ? 0.65f : 0.4f) ? Discipline.Warrior
                : type.id != "champion" && rng.NextFloat() < 0.4f ? Discipline.Mage : Discipline.Archer;
            hero.title = rng.NextInt(0, 5);
            // Дехто гніда від народження.
            hero.jerk = rng.NextFloat() < 0.12f;
            if (hero.jerk)
                hero.trust = 25;
            known.Add(hero);
            return hero;
        }

        static List<Offer> Prefer(HeroTypeDef type, List<Offer> fits)
        {
            if (!type.prefersJunk)
                return fits;

            var junk = new List<Offer>();
            for (int i = 0; i < fits.Count; i++)
            {
                if (IsJunk(fits[i].Def))
                    junk.Add(fits[i]);
            }

            return junk.Count > 0 ? junk : fits;
        }

        static Offer Rarest(List<Offer> fits)
        {
            Offer best = fits[0];
            for (int i = 1; i < fits.Count; i++)
            {
                if (fits[i].Def.rarity > best.Def.rarity)
                    best = fits[i];
            }

            return best;
        }

        static bool IsJunk(ItemDef def)
        {
            return def.category == ItemCategory.Junk || def.category == ItemCategory.Material;
        }

        static HeroTypeDef First(HeroTypeDef[] types)
        {
            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] != null)
                    return types[i];
            }

            return null;
        }

        readonly struct Offer
        {
            public readonly ItemInstance Item;
            public readonly ItemDef Def;
            public readonly int Price;

            public Offer(ItemInstance item, ItemDef def, int price)
            {
                Item = item;
                Def = def;
                Price = price;
            }
        }
    }
}
