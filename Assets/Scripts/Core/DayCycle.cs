using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public sealed class DayCycle
    {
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
        public bool CanCallCustomer => !IsEvening && Served < CustomersPerDay;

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
            counter.NextCustomer();
        }

        public void EndDay()
        {
            if (IsEvening)
                return;

            IsEvening = true;
            news.Clear();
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
            IsEvening = false;
            counter.Journal.Day = Day;
            CallCustomer();
        }

        public float SurvivalChance(HeroTypeDef type, ItemDef def, int condition)
        {
            float power = type != null ? type.basePower : 10f;
            if (def != null && condition > 0)
                power += def.power * (0.3f + 0.7f * condition / 100f);

            float difficulty = 10f + (Day - 1) + Threat / 4f;
            return Mathf.Clamp(power / (power + difficulty), 0.05f, 0.95f);
        }

        void Resolve(Expedition trip)
        {
            HeroTypeDef type = heroes != null ? heroes.Find(trip.hero.typeId) : null;
            ItemDef def = items != null ? items.Find(trip.item.defId) : null;
            string item = def != null ? "«" + def.displayName + "»" : "твоя покупка";
            bool survived = rng.NextFloat() < SurvivalChance(type, def, trip.item.condition);
            bool junk = trip.item.condition < 40;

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
        }
    }
}
