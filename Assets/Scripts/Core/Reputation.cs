using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    // Довіра конкретного героя та рейтинг крамниці. Усі цифри тут.
    public static class Reputation
    {
        public const int FairDeal = 8;
        public const int GoodDeal = 3;
        public const int Greedy = -8;
        public const int Caught = -30;
        public const int Cheated = -25;
        public const int FalseAccusation = -15;
        public const int Cancelled = -10;
        public const int Waited = -8;
        public const int Haggled = -6;
        public const int NoStock = -4;

        public static float PatienceFactor(HeroInstance hero)
        {
            return Mathf.Lerp(0.75f, 1.25f, hero.trust / 100f) * (hero.jerk ? 0.75f : 1f);
        }

        // Скільки герой накидає, коли продає: недовірливий просить більше.
        public static float AskFactor(HeroInstance hero)
        {
            return Mathf.Lerp(1.15f, 0.9f, hero.trust / 100f) * (hero.jerk ? 1.15f : 1f);
        }

        // Скільки герой готовий платити.
        public static float PayFactor(HeroInstance hero, int rating)
        {
            return Mathf.Lerp(0.85f, 1.15f, hero.trust / 100f) * Mathf.Lerp(0.95f, 1.05f, rating / 100f)
                * (hero.jerk ? 0.9f : 1f);
        }

        public static float TrafficFactor(int rating)
        {
            return Mathf.Lerp(0.7f, 1.3f, rating / 100f);
        }
    }

    public sealed partial class Counter
    {
        float rating = 50f;
        public int Rating => Mathf.RoundToInt(rating);
        public System.Collections.Generic.IReadOnlyList<HeroInstance> Regulars => factory.Known;

        // Репутація крамниці змінюється повільніше за довіру окремого героя.
        public void Trust(HeroInstance hero, int delta)
        {
            if (hero == null)
                return;

            hero.trust = Mathf.Clamp(hero.trust + delta, 0, 100);
            rating = Mathf.Clamp(rating + delta * 0.25f, 0f, 100f);
            factory.Rating = Rating;
        }

        // Вплив стосунків на щойно прийшлого клієнта.
        void Greet(CustomerVisit visit)
        {
            if (visit == null || visit.hero == null)
                return;

            visit.patienceMax *= Reputation.PatienceFactor(visit.hero);
            visit.patience = visit.patienceMax;
            if (visit.intent != DealIntent.Sell)
                return;

            float ask = Reputation.AskFactor(visit.hero);
            visit.price = Mathf.Max(1, Mathf.RoundToInt(visit.price * ask));
            visit.limit = Mathf.Max(1, Mathf.RoundToInt(visit.limit * ask));
        }

        // Гравець сам відправив клієнта.
        public void Cancel()
        {
            if (Visit == null || Visit.fled || Visit.served)
                return;

            Trust(Visit.hero, Reputation.Cancelled);
            Visit.fled = true;
            Changed?.Invoke();
        }
    }
}
