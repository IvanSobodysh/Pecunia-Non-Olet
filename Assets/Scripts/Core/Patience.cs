using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    // Одна шкала терпіння: спливає з часом і зменшується шматками.
    public static class Patience
    {
        // Частки повної шкали. Налаштовуються в Inspector на Counter.
        public static float BadOffer = 0.34f;
        public static float Insult = 0.67f;
        public static float FalseAccusation = 0.5f;
        public static float NoStock = 0.25f;

        // Повертає true, якщо терпець урвався.
        public static bool Hurt(CustomerVisit visit, float share)
        {
            visit.patience -= visit.patienceMax * share;
            return visit.patience <= 0.001f;
        }
    }

    public sealed partial class Counter
    {
        public void TickPatience(float seconds)
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.served || seconds <= 0f)
                return;

            visit.patience -= seconds;
            if (visit.patience > 0f)
                return;

            visit.fled = true;
            Trust(visit.hero, Reputation.Waited);
            Changed?.Invoke();
        }

        // «Немає такого товару». true: клієнт лишився і чекає далі.
        public bool SayNoStock()
        {
            CustomerVisit visit = Visit;
            if (visit == null || visit.fled || visit.served || visit.intent != DealIntent.Request)
                return false;

            bool gone = Patience.Hurt(visit, Patience.NoStock) || visit.asked;
            visit.asked = true;
            HeroTypeDef type = visit.hero != null ? factory.FindHero(visit.hero.typeId) : null;
            if (!gone && type != null)
                gone = rng.NextFloat() >= type.secondWishChance || !factory.NewWish(visit, type, Stock);

            visit.counterTotal = 0;
            visit.fled = gone;
            Trust(visit.hero, Reputation.NoStock);
            Changed?.Invoke();
            return !gone;
        }
    }
}
