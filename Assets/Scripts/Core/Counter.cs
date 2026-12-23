using System;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public sealed class Counter
    {
        readonly CustomerFactory factory;
        readonly SeededRng rng;
        readonly ItemCatalog catalog;

        public Inventory Stock { get; }
        public Journal Journal { get; }
        public int Money { get; private set; }
        public CustomerVisit Visit { get; private set; }
        public event Action Changed;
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

        public void NextCustomer()
        {
            HeroTypeDef type = factory.RollHero();
            if (type == null)
            {
                Visit = null;
                Changed?.Invoke();
                return;
            }

            CustomerVisit visit = null;
            bool wantsToBuy = Stock.Items.Count > 0 && rng.NextInt(0, 2) == 0;
            if (wantsToBuy)
                visit = factory.CreatePurchase(type, Stock);
            if (visit == null)
                visit = factory.CreateSaleFromCatalog(type);

            Visit = visit;
            Changed?.Invoke();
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
            visit.patienceLeft -= insult ? 2 : 1;
            if (visit.patienceLeft <= 0)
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
                changed = true;
                if (visit.nervousness >= 100f)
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

            ItemDef def = catalog.items[rng.NextIndex(catalog.items.Length)];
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
