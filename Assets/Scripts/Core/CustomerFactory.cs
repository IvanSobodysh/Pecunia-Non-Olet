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
            return CreateSale(type, def, condition);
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

        public int PriceOf(ItemDef def, int condition)
        {
            float multiplier = def != null && rarities != null ? rarities.Multiplier(def.rarity) : 1f;
            return PriceCalculator.Calculate(def, condition, multiplier, null);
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
                else if (type.minRarityWanted > ItemRarity.White && def.rarity >= type.minRarityWanted)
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

            return preferred[rng.NextIndex(preferred.Count)];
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
            visit.patienceLeft = Mathf.Max(1, Mathf.RoundToInt(type.patience * 3f));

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

        HeroInstance MakeHero(HeroTypeDef type)
        {
            int min = Mathf.Min(type.budgetMin, type.budgetMax);
            int max = Mathf.Max(type.budgetMin, type.budgetMax);
            int money = min >= max ? min : rng.NextInt(min, max + 1);
            string name = type.displayName;
            if (type.namePool != null && type.namePool.Length > 0)
            {
                string picked = type.namePool[rng.NextIndex(type.namePool.Length)];
                if (!string.IsNullOrEmpty(picked))
                    name = picked;
            }

            return new HeroInstance
            {
                uid = System.Guid.NewGuid().ToString("N"),
                typeId = type.id,
                name = name,
                money = Mathf.Max(0, money),
                alive = true
            };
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
