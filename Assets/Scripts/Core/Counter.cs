using System;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public sealed partial class Counter
    {
        readonly CustomerFactory factory;
        readonly SeededRng rng;
        readonly ItemCatalog catalog;

        public Inventory Stock { get; }
        public Journal Journal { get; }
        public int Money { get; private set; }
        public CustomerVisit Visit { get; private set; }
        public event Action Changed;

        EventDef activeEvent;
        public EventDef ActiveEvent
        {
            get => activeEvent;
            set { activeEvent = value; factory.ActiveEvent = value; }
        }
        public System.Collections.Generic.List<Expedition> Departed { get; } = new System.Collections.Generic.List<Expedition>();

        public bool Pay(int amount)
        {
            if (amount < 0 || Money < amount)
                return false;

            Money -= amount;
            Changed?.Invoke();
            return true;
        }

        public Counter(ItemCatalog catalog, HeroCatalog heroes, RarityTable rarities, SeededRng rng, int startingMoney)
        {
            this.catalog = catalog;
            this.rng = rng;
            factory = new CustomerFactory(catalog, heroes, rarities, rng);
            Stock = new Inventory();
            Journal = new Journal();
            Money = Mathf.Max(0, startingMoney);
            Stock.Changed += HandleStock;
        }

        public void NextCustomer(float buyShare = 0.5f)
        {
            HeroTypeDef type = factory.RollHero();
            if (type == null)
            {
                Visit = null;
                Changed?.Invoke();
                return;
            }

            CustomerVisit visit = null;
            bool wantsToBuy = Stock.Items.Count > 0 && rng.NextFloat() < buyShare;
            if (wantsToBuy)
                visit = factory.CreateRequest(type, Stock);
            if (visit == null)
                visit = factory.CreateSaleFromCatalog(type);

            factory.FillBag(visit);
            Visit = visit;
            Changed?.Invoke();
        }

        // Герой, що вижив у поході, приносить лут.
        public void Welcome(Expedition trip)
        {
            HeroTypeDef type = factory.FindHero(trip.hero.typeId);
            CustomerVisit visit = factory.CreateSaleFromCatalog(type);
            if (visit == null)
                return;

            visit.hero = trip.hero;
            visit.greeting = Loc.T("greeting.return");
            factory.FillBag(visit);
            Present(visit);
        }

        public void Present(CustomerVisit visit)
        {
            Visit = visit;
            Changed?.Invoke();
        }

        public OfferResult MakeOffer(int offer)
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.item == null || visit.hero == null || offer <= 0)
                return OfferResult.Invalid;

            bool heroSells = visit.intent == DealIntent.Sell;
            if (heroSells && offer > Money)
                return OfferResult.NotEnoughMoney;

            bool fits = heroSells ? offer >= visit.limit : offer <= visit.limit;
            if (fits)
            {
                int asked = visit.price;
                visit.price = offer;
                if (TryAccept())
                    return OfferResult.Accepted;

                visit.price = asked;
                return OfferResult.Invalid;
            }

            bool insult = heroSells ? offer < visit.limit * 0.5f : offer > visit.limit * 1.5f;
            if (Patience.Hurt(visit, insult ? Patience.Insult : Patience.BadOffer))
            {
                visit.fled = true;
                Journal.Record("leave", visit, 0);
                Changed?.Invoke();
                return OfferResult.Left;
            }

            visit.price = heroSells
                ? Mathf.Max(visit.limit, (visit.price + offer + 1) / 2)
                : Mathf.Min(visit.limit, (visit.price + offer) / 2);
            Changed?.Invoke();
            return OfferResult.Countered;
        }

        public int SuggestedPrice(ItemInstance item)
        {
            CustomerVisit visit = Visit;
            ItemDef def = item != null && catalog != null ? catalog.Find(item.defId) : null;
            if (visit == null || visit.hero == null || def == null)
                return 1;

            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            int value = Appraisal.Value(factory.PriceOf(def, item.condition), def, item.condition, item.apparentPower);
            float news = activeEvent != null ? activeEvent.PriceFor(activeEvent.buyerPrice, def.category) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(value * news * (type != null ? type.buyPriceMultiplier : 1f)));
        }

        public SaleResult SellRequested(string uid, int ask)
        {
            CustomerVisit visit = Visit;
            ItemInstance item = Stock.Find(uid);
            if (visit == null || visit.fled || visit.intent != DealIntent.Request || item == null || ask <= 0)
                return SaleResult.Invalid;

            ItemDef def = catalog.Find(item.defId);
            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            if (def == null || type == null)
                return SaleResult.Invalid;
            if (def.category != visit.wantCategory || def.rarity < visit.wantRarity)
                return SaleResult.NotSuitable;

            visit.item = item;
            int suggested = SuggestedPrice(item);
            if (Appraisal.IsFake(item) && visit.checkedItems.Add(uid))
            {
                float chance = type.vigilance * (0.3f + 0.5f * ask / suggested);
                if (activeEvent != null)
                    chance *= activeEvent.vigilance;
                if (rng.NextFloat() < chance)
                    return Leave("caught", SaleResult.Caught);
            }

            int limit = Mathf.RoundToInt(suggested * (1f + Mathf.Lerp(0.35f, 0.08f, type.priceKnowledge)));
            limit = Mathf.Min(limit, visit.hero.money);
            if (type.maxBuyPrice > 0)
                limit = Mathf.Min(limit, type.maxBuyPrice);

            if (ask > limit)
            {
                if (Patience.Hurt(visit, ask > limit * 1.5f ? Patience.Insult : Patience.BadOffer) || limit <= 0)
                    return Leave("leave", SaleResult.Left);

                visit.price = limit;
                Changed?.Invoke();
                return SaleResult.Countered;
            }

            visit.price = ask;
            Money += ask;
            item.ownerHistory.Add(visit.hero.name);
            Journal.Record("sell", visit, ask);
            if (Appraisal.IsGear(def))
                Departed.Add(new Expedition { hero = visit.hero, item = item });
            Visit = null;
            Stock.Remove(uid);
            return SaleResult.Sold;
        }

        SaleResult Leave(string kind, SaleResult result)
        {
            Visit.fled = true;
            Journal.Record(kind, Visit, 0);
            Changed?.Invoke();
            return result;
        }

        // Тикнути носом у підробку. Без доказів це образа.
        public OfferResult Expose()
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.exposed || visit.intent != DealIntent.Sell
                || (visit.bag.Count > 0 && !visit.bag.Contains(visit.item)))
                return OfferResult.Invalid;

            HeroTypeDef type = factory.FindHero(visit.hero.typeId);
            ItemDef def = catalog.Find(visit.item.defId);
            int step = Mathf.Min(visit.revealedFacts, Appraisal.Steps);
            if (def == null || !Appraisal.HasEvidence(visit.item, step))
            {
                if (Patience.Hurt(visit, Patience.FalseAccusation))
                {
                    Leave("leave", SaleResult.Left);
                    return OfferResult.Left;
                }

                visit.price = Mathf.RoundToInt(visit.price * 1.1f);
                visit.limit = Mathf.RoundToInt(visit.limit * 1.1f);
                Changed?.Invoke();
                return OfferResult.Countered;
            }

            if (type != null && type.plantsFakes && rng.NextFloat() < 0.5f)
            {
                Leave("flee", SaleResult.Left);
                return OfferResult.Left;
            }

            visit.exposed = true;
            Appraisal.Range(visit.item, step, out _, out int high);
            int value = Appraisal.Value(factory.PriceOf(def, visit.item.condition), def, visit.item.condition, high);
            visit.price = Mathf.Min(visit.price, value);
            visit.limit = Mathf.Max(1, Mathf.RoundToInt(visit.price * 0.8f));
            Changed?.Invoke();
            return OfferResult.Accepted;
        }

        public bool TryAccept()
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.item == null || visit.hero == null)
                return false;

            if (visit.intent == DealIntent.Sell)
            {
                if (Money < visit.price)
                    return false;

                Money -= visit.price;
                visit.item.buyPrice = visit.price;
                visit.item.studied = Mathf.Min(visit.revealedFacts, Appraisal.Steps);
                visit.item.ownerHistory.Add(visit.hero.name);
                Stock.Add(visit.item);
                Journal.Record("buy", visit, visit.price);
                Visit = null;
                Changed?.Invoke();
                return true;
            }

            if (Stock.Find(visit.item.uid) == null)
                return false;

            Money += visit.price;
            visit.item.ownerHistory.Add(visit.hero.name);
            Stock.Remove(visit.item.uid);
            Departed.Add(new Expedition { hero = visit.hero, item = visit.item });
            Journal.Record("sell", visit, visit.price);
            Visit = null;
            Changed?.Invoke();
            return true;
        }

        public void TickInspection(float deltaSeconds)
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.intent != DealIntent.Sell || deltaSeconds <= 0f)
                return;

            HeroTypeDef type = visit.hero != null ? factory.FindHero(visit.hero.typeId) : null;
            float nerve = type != null ? type.inspectionNervePerSecond : 10f;
            visit.secondRemainder += deltaSeconds;
            bool changed = false;
            while (visit.secondRemainder >= 1f)
            {
                visit.secondRemainder -= 1f;
                if (visit.revealedFacts < ItemFacts.Count)
                    visit.revealedFacts++;
                visit.nervousness = Mathf.Min(100f, visit.nervousness + nerve);
                bool outOfPatience = Patience.Hurt(visit, nerve / 100f);
                changed = true;
                if (visit.nervousness >= 100f || outOfPatience)
                {
                    visit.fled = true;
                    Journal.Record("flee", visit, 0);
                    break;
                }
            }

            if (changed)
                Changed?.Invoke();
        }

        public void AddRandomStock()
        {
            if (catalog == null || catalog.items == null || catalog.items.Length == 0)
                return;

            ItemDef def = factory.PickWeighted(catalog.items);
            if (def == null)
                return;

            Stock.Add(ItemFactory.Create(def, rng.NextInt(35, 101), 0));
        }

        void HandleStock()
        {
            Changed?.Invoke();
        }
    }
}
