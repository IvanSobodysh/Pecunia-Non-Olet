using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public enum DayPhase
    {
        Morning = 0,
        Day = 1,
        Evening = 2
    }

    public sealed class DayCycle
    {
        readonly Queue<Expedition> returning = new Queue<Expedition>();
        bool heroesBack;
        readonly Counter counter;
        readonly HeroCatalog heroes;
        readonly ItemCatalog items;
        readonly SeededRng rng;
        readonly List<string> news = new List<string>();

        public int CustomersPerDay { get; }
        public int Rent { get; }
        public int Day { get; private set; } = 1;
        public int Served { get; private set; }
        public int Threat { get; private set; }
        public bool IsEvening { get; private set; }
        public bool GameOver { get; private set; }
        public IReadOnlyList<string> News => news;
        public IReadOnlyList<EventDef> Events { get; set; }
        public EventDef Current => counter.ActiveEvent;
        public EventDef Upcoming { get; private set; }
        int eventDaysLeft;

        int morningRating = 50;
        public int CustomersToday => Mathf.Max(1, Mathf.RoundToInt(CustomersPerDay
            * (Current != null ? Current.customers : 1f) * Reputation.TrafficFactor(morningRating)));

        // Подію обирають напередодні, щоб таверна могла натякнути.
        void PlanEvent()
        {
            Upcoming = null;
            if (eventDaysLeft <= 1 && Events != null && Events.Count > 0 && rng.NextFloat() < 0.6f)
                Upcoming = Events[rng.NextIndex(Events.Count)];
        }

        void AdvanceEvent()
        {
            if (eventDaysLeft > 0)
                eventDaysLeft--;
            if (eventDaysLeft == 0)
                counter.ActiveEvent = null;
            if (Upcoming == null)
                return;

            counter.ActiveEvent = Upcoming;
            eventDaysLeft = Mathf.Max(1, Upcoming.duration);
            Threat = Mathf.Min(100, Threat + Upcoming.threat);
            Upcoming = null;
        }
        public List<ChatEvent> Outcomes { get; } = new List<ChatEvent>();
        public bool CanCallCustomer => !IsEvening && (Served < CustomersToday || returning.Count > 0);

        // IsEvening означає «крамницю зачинено», а це час доби поточного клієнта.
        public DayPhase Phase
        {
            get
            {
                int index = Mathf.Max(0, Served - 1) * 3 / CustomersToday;
                return index <= 0 ? DayPhase.Morning : index == 1 ? DayPhase.Day : DayPhase.Evening;
            }
        }

        public DayCycle(Counter counter, HeroCatalog heroes, ItemCatalog items, SeededRng rng, int customersPerDay, int rent)
        {
            this.counter = counter;
            this.heroes = heroes;
            this.items = items;
            this.rng = rng;
            CustomersPerDay = Mathf.Max(1, customersPerDay);
            Rent = Mathf.Max(0, rent);
            counter.Journal.Day = Day;
        }

        public void CallCustomer()
        {
            if (!CanCallCustomer)
                return;

            Served++;
            DayPhase phase = Phase;
            if (phase == DayPhase.Evening && !heroesBack)
                BringHeroesBack();

            if (phase == DayPhase.Evening && returning.Count > 0)
                counter.Welcome(returning.Dequeue());
            else
                counter.NextCustomer(phase == DayPhase.Morning ? 0.85f : phase == DayPhase.Day ? 0.65f : 0.2f);
        }

        public void EndDay()
        {
            if (IsEvening)
                return;

            IsEvening = true;
            returning.Clear();
            foreach (Expedition trip in counter.Departed)
                Resolve(trip);
            counter.Departed.Clear();

            if (news.Count == 0)
                news.Add(Loc.T("news.none"));

            if (counter.Pay(Rent))
                news.Add(Loc.T("news.rent", Rent));
            else
            {
                GameOver = true;
                news.Add(Loc.T("news.broke"));
            }

            PlanEvent();
            counter.Present(null);
        }

        public void StartNextDay()
        {
            if (!IsEvening || GameOver)
                return;

            Day++;
            Served = 0;
            morningRating = counter.Rating;
            heroesBack = false;
            news.Clear();
            Outcomes.Clear();
            AdvanceEvent();
            IsEvening = false;
            counter.Journal.Day = Day;
            CallCustomer();
        }

        bool IsReturning(HeroInstance hero)
        {
            foreach (Expedition other in returning)
            {
                if (other.hero == hero)
                    return true;
            }

            return false;
        }

        void BringHeroesBack()
        {
            heroesBack = true;
            foreach (Expedition trip in counter.Departed)
            {
                Resolve(trip);
                if (trip.hero.alive && !IsReturning(trip.hero))
                    returning.Enqueue(trip);
            }

            counter.Departed.Clear();
        }

        public float SurvivalChance(HeroTypeDef type, int itemPower)
        {
            float power = type != null ? type.basePower : 10f;
            power += itemPower;

            float difficulty = 10f + (Day - 1) + Threat / 4f;
            return Mathf.Clamp(power / (power + difficulty), 0.05f, 0.95f);
        }

        void Resolve(Expedition trip)
        {
            // Той самий герой міг купити двічі; загиблий удруге в похід не йде.
            if (!trip.hero.alive)
                return;

            HeroTypeDef type = heroes != null ? heroes.Find(trip.hero.typeId) : null;
            ItemDef def = items != null ? items.Find(trip.item.defId) : null;
            string item = def != null ? Loc.Or("item." + def.id, def.displayName) : Loc.T("something");
            bool survived = rng.NextFloat() < SurvivalChance(type, trip.power > 0 ? trip.power : Appraisal.Power(def, trip.item.condition, trip.item.plus));
            bool junk = trip.item.condition < 40 || Appraisal.IsFake(trip.item);

            trip.hero.alive = survived;
            if (!survived && type != null)
                Threat = Mathf.Min(100, Threat + type.deathThreat);

            string kind = !survived ? (junk ? "junk" : "died") : (junk ? "survived" : "win");
            news.Add(Loc.T("news." + kind, trip.hero.name, item));
            if (survived && Appraisal.IsFake(trip.item))
            {
                // Намальована заточка розкривається в бою.
                counter.Trust(trip.hero, Reputation.Cheated);
                news.Add(Loc.T("news.cheated", trip.hero.name));
            }
            Outcomes.Add(new ChatEvent
            {
                kind = kind,
                hero = trip.hero.name,
                item = item
            });
        }
    }
}
