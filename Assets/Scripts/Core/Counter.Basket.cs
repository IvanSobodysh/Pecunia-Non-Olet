using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    // Угода набором: кілька речей за одну ціну.
    public sealed partial class Counter
    {
        public ItemDef Def(ItemInstance item)
        {
            return item != null ? catalog.Find(item.defId) : null;
        }

        public int AskPrice(ItemInstance item)
        {
            CustomerVisit visit = Visit;
            ItemDef def = Def(item);
            if (visit == null || def == null)
                return 0;
            if (visit.intent == DealIntent.Sell && item == visit.item)
                return visit.price;

            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            float news = activeEvent != null ? activeEvent.PriceFor(activeEvent.sellerPrice, def.category) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(factory.PriceOf(def, item.condition, item.shownPlus) * news * Reputation.AskFactor(visit.hero)
                * Mathf.Clamp(type != null ? type.sellPriceMultiplier : 1f, 0.6f, 1.3f)));
        }

        public int AskTotal(IReadOnlyList<ItemInstance> basket)
        {
            int total = 0;
            foreach (ItemInstance item in basket)
                total += AskPrice(item);
            return total;
        }

        public OfferResult BuyBasket(IReadOnlyList<ItemInstance> basket, int offer)
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.served || basket.Count == 0 || offer <= 0)
                return OfferResult.Invalid;
            foreach (ItemInstance item in basket)
            {
                if (!visit.bag.Contains(item))
                    return OfferResult.Invalid;
            }
            if (offer > Money)
                return OfferResult.NotEnoughMoney;

            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            float margin = Mathf.Lerp(0.35f, 0.08f, type != null ? type.priceKnowledge : 0.5f);
            int asked = AskTotal(basket);
            int limit = 0;
            foreach (ItemInstance item in basket)
            {
                limit += visit.intent == DealIntent.Sell && item == visit.item
                    ? visit.limit : Mathf.Max(1, Mathf.RoundToInt(AskPrice(item) * (1f - margin)));
            }

            if (offer < Mathf.Min(limit, asked))
            {
                if (Patience.Hurt(visit, offer < limit * 0.5f ? Patience.Insult : Patience.BadOffer))
                {
                    Walk(basket[0]);
                    return OfferResult.Left;
                }

                visit.counterTotal = Mathf.Max(limit, (asked + offer) / 2);
                Changed?.Invoke();
                return OfferResult.Countered;
            }

            int paid = Mathf.Min(offer, asked);
            int market = 0;
            foreach (ItemInstance item in basket)
                market += SuggestedPrice(item);
            Trust(visit.hero, paid >= market * 0.95f ? Reputation.FairDeal
                : paid < market * 0.7f ? Reputation.Haggled : Reputation.GoodDeal);
            Money -= paid;
            visit.served = true;
            int left = paid;
            for (int i = 0; i < basket.Count; i++)
            {
                ItemInstance item = basket[i];
                int share = i == basket.Count - 1 ? left : Mathf.Min(left, paid * AskPrice(item) / Mathf.Max(1, asked));
                left -= share;
                item.buyPrice = share;
                if (item == visit.item)
                    item.studied = Mathf.Min(visit.revealedFacts, Appraisal.Steps);
                item.ownerHistory.Add(visit.hero.name);
                Record("buy", item, share);
            }

            foreach (ItemInstance item in new List<ItemInstance>(basket))
            {
                visit.bag.Remove(item);
                Stock.Add(item);
            }

            visit.counterTotal = 0;
            Changed?.Invoke();
            return OfferResult.Accepted;
        }

        public int SellTotal(IReadOnlyList<ItemInstance> basket)
        {
            int total = 0;
            foreach (ItemInstance item in basket)
                total += SuggestedPrice(item);
            return total;
        }

        public SaleResult SellBasket(IReadOnlyList<ItemInstance> basket, int ask)
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.served || visit.intent != DealIntent.Request
                || basket.Count == 0 || ask <= 0)
                return SaleResult.Invalid;

            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            if (type == null)
                return SaleResult.Invalid;
            foreach (ItemInstance item in basket)
            {
                ItemDef def = Def(item);
                bool fits = def != null && (string.IsNullOrEmpty(visit.wantDefId)
                    ? def.category == visit.wantCategory && (!Appraisal.IsGear(def)
                        || (CustomerFactory.Wears(visit.hero.discipline, def) && def.level >= visit.levelMin && def.level <= visit.levelMax && item.condition >= type.minCondition))
                    : def.id == visit.wantDefId);
                if (!fits)
                    return SaleResult.NotSuitable;
            }

            // Конкретний товар беруть рівно стільки штук, скільки просили.
            if (!string.IsNullOrEmpty(visit.wantDefId) && basket.Count != Mathf.Max(1, visit.wantCount))
                return SaleResult.NotSuitable;

            int suggested = SellTotal(basket);
            foreach (ItemInstance item in basket)
            {
                if (!Appraisal.IsFake(item) || !visit.checkedItems.Add(item.uid))
                    continue;

                float chance = type.vigilance * (0.3f + 0.5f * ask / Mathf.Max(1, suggested));
                if (activeEvent != null)
                    chance *= activeEvent.vigilance;
                if (rng.NextFloat() < chance)
                {
                    Walk(item);
                    Journal.Record("caught", visit, 0);
                    Trust(visit.hero, Reputation.Caught);
                    return SaleResult.Caught;
                }
            }

            // Охоче бере до ринкової з надбавкою, але не понад бюджет.
            int limit = Mathf.RoundToInt(suggested * Mathf.Lerp(1.6f, 1.1f, type.priceKnowledge)
                * Reputation.PayFactor(visit.hero, Rating));
            limit = Mathf.Min(limit, visit.budget > 0 ? visit.budget : visit.hero.money);

            if (ask > limit)
            {
                if (Patience.Hurt(visit, ask > limit * 1.5f ? Patience.Insult : Patience.BadOffer) || limit <= 0)
                {
                    Walk(basket[0]);
                    return SaleResult.Left;
                }

                visit.counterTotal = limit;
                Changed?.Invoke();
                return SaleResult.Countered;
            }

            Money += ask;
            visit.served = true;
            Trust(visit.hero, ask > suggested * 1.3f ? Reputation.Greedy
                : ask <= suggested * 1.05f ? Reputation.FairDeal : Reputation.GoodDeal);
            foreach (ItemInstance item in basket)
            {
                item.ownerHistory.Add(visit.hero.name);
                Record("sell", item, ask / basket.Count);
            }

            Equip(visit.hero, basket);
            foreach (ItemInstance item in new List<ItemInstance>(basket))
                Stock.Remove(item.uid);
            Changed?.Invoke();
            return SaleResult.Sold;
        }

        void Record(string kind, ItemInstance item, int price)
        {
            ItemInstance featured = Visit.item;
            Visit.item = item;
            Journal.Record(kind, Visit, price);
            Visit.item = featured;
        }

        void Walk(ItemInstance item)
        {
            Trust(Visit.hero, Reputation.Haggled);
            Visit.fled = true;
            Record("leave", item, 0);
            Changed?.Invoke();
        }

        int PowerOf(ItemInstance item)
        {
            return Appraisal.Power(Def(item), item.condition, item.plus);
        }

        // У похід іде найсильніша річ кожної категорії.
        void Equip(HeroInstance hero, IReadOnlyList<ItemInstance> basket)
        {
            var best = new Dictionary<ItemCategory, ItemInstance>();
            foreach (ItemInstance item in basket)
            {
                ItemDef def = Def(item);
                if (Appraisal.IsGear(def) && (!best.TryGetValue(def.category, out ItemInstance old) || PowerOf(item) > PowerOf(old)))
                    best[def.category] = item;
            }

            Expedition trip = null;
            foreach (ItemInstance item in best.Values)
            {
                if (trip == null)
                {
                    trip = new Expedition { hero = hero, item = item };
                    Departed.Add(trip);
                }
                else if (PowerOf(item) > PowerOf(trip.item))
                    trip.item = item;
                trip.power += PowerOf(item);
            }
        }
    }
}
