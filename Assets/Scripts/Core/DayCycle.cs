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
        public List<ChatEvent> Outcomes { get; } = new List<ChatEvent>();
        public bool CanCallCustomer => !IsEvening && (Served < CustomersPerDay || returning.Count > 0);

        // IsEvening означає «крамницю зачинено», а це час доби поточного клієнта.
        public DayPhase Phase
        {
            get
            {
                int index = Mathf.Max(0, Served - 1) * 3 / CustomersPerDay;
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
                news.Add("Ніхто з твоїм товаром сьогодні в похід не пішов.");

            if (counter.Pay(Rent))
                news.Add("Оренду сплачено: " + Rent);
            else
            {
                GameOver = true;
                news.Add("На оренду бракує грошей. Крамницю забрали за борги.");
            }

            counter.Present(null);
        }

        public void StartNextDay()
        {
            if (!IsEvening || GameOver)
                return;

            Day++;
            Served = 0;
            heroesBack = false;
            news.Clear();
            Outcomes.Clear();
            IsEvening = false;
            counter.Journal.Day = Day;
            CallCustomer();
        }

        void BringHeroesBack()
        {
            heroesBack = true;
            foreach (Expedition trip in counter.Departed)
            {
                Resolve(trip);
                if (trip.hero.alive)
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
            HeroTypeDef type = heroes != null ? heroes.Find(trip.hero.typeId) : null;
            ItemDef def = items != null ? items.Find(trip.item.defId) : null;
            string item = !string.IsNullOrEmpty(trip.item.fancyName) ? "«" + trip.item.fancyName + "»"
                : def != null ? "«" + def.displayName + "»" : "твоя покупка";
            bool survived = rng.NextFloat() < SurvivalChance(type, trip.item.truePower);
            bool junk = trip.item.condition < 40 || Appraisal.IsFake(trip.item);

            trip.hero.alive = survived;
            if (!survived && type != null)
                Threat = Mathf.Min(100, Threat + type.deathThreat);

            string text;
            if (survived)
                text = junk
                    ? " дивом повернувся, хоча " + item + " розвалилося на пів дорозі."
                    : " повернувся живим. У сумці було " + item + ".";
            else
                text = junk
                    ? " загинув. Кажуть, першим тріснуло " + item + "."
                    : " загинув у поході. Навіть " + item + " не допомогло.";

            news.Add(trip.hero.name + text);
            Outcomes.Add(new ChatEvent
            {
                kind = !survived ? (junk ? "junk" : "died") : (junk ? "survived" : "win"),
                hero = trip.hero.name,
                item = item.Trim('«', '»')
            });
        }
    }
}
