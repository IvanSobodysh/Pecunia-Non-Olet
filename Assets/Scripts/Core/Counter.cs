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

        // Черга на стежці: хто прийде далі, відомо заздалегідь.
        public System.Collections.Generic.List<HeroInstance> Upcoming { get; } = new System.Collections.Generic.List<HeroInstance>();

        public void FillQueue(int count)
        {
            while (Upcoming.Count < count)
            {
                HeroTypeDef type = factory.RollHero();
                if (type == null)
                    return;

                Upcoming.Add(factory.MakeHero(type));
            }
        }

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
            // Спершу обслуговуємо тих, хто вже стоїть у черзі.
            HeroInstance queued = Upcoming.Count > 0 ? Upcoming[0] : null;
            if (queued != null)
                Upcoming.RemoveAt(0);
            HeroTypeDef type = queued != null ? factory.FindHero(queued.typeId) : factory.RollHero();
            factory.Reserved = queued;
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

            factory.Reserved = null;
            factory.FillBag(visit);
            Greet(visit);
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
            Greet(visit);
            Present(visit);
        }

        // Асортимент крамниці початкового рівня: увесь сірий товар 1–3 рівнів.
        public void AddStarterStock()
        {
            foreach (ItemDef def in catalog.items)
            {
                if (def == null || def.rarity != ItemRarity.White || def.level > 3)
                    continue;

                int copies = def.category == ItemCategory.Consumable ? 3
                    : def.category == ItemCategory.Armor ? 2
                    : Appraisal.IsGear(def) ? 1 : rng.NextInt(1, 5);
                for (int i = 0; i < copies; i++)
                {
                    // Закупівельна ціна, від якої рахується прибуток.
                    int cost = Mathf.Max(1, Mathf.RoundToInt(Appraisal.Value(def, 100, 0) * 0.4f));
                    Stock.Add(ItemFactory.Create(def, 100, cost));
                }
            }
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

        // Ринкова ціна речі з урахуванням новин дня.
        public int SuggestedPrice(ItemInstance item)
        {
            ItemDef def = Def(item);
            if (def == null)
                return 1;

            float news = activeEvent != null ? activeEvent.PriceFor(activeEvent.buyerPrice, def.category) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(factory.PriceOf(def, item.condition, item.shownPlus) * news));
        }

        void Leave(string kind)
        {
            Visit.fled = true;
            Journal.Record(kind, Visit, 0);
            Changed?.Invoke();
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
                Trust(visit.hero, Reputation.FalseAccusation);
                if (Patience.Hurt(visit, Patience.FalseAccusation))
                {
                    Leave("leave");
                    return OfferResult.Left;
                }

                visit.price = Mathf.RoundToInt(visit.price * 1.1f);
                visit.limit = Mathf.RoundToInt(visit.limit * 1.1f);
                Changed?.Invoke();
                return OfferResult.Countered;
            }

            if (type != null && type.plantsFakes && rng.NextFloat() < 0.5f)
            {
                Leave("flee");
                return OfferResult.Left;
            }

            visit.exposed = true;
            Appraisal.Range(visit.item, step, out _, out int high);
            float ask = Mathf.Clamp(type != null ? type.sellPriceMultiplier : 1f, 0.6f, 1.3f);
            int value = Mathf.RoundToInt(factory.PriceOf(def, visit.item.condition, high) * ask);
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
