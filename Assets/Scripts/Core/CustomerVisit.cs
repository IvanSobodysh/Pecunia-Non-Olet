using Pecunia.Data;

namespace Pecunia.Core
{
    public enum DealIntent
    {
        Sell = 0,
        Buy = 1
    }

    public sealed class CustomerVisit
    {
        public HeroInstance hero;
        public DealIntent intent;
        public ItemInstance item;
        public int price;
        public int claimedCondition;
        public float nervousness;
        public int revealedFacts;
        public float secondRemainder;
        public bool fled;
    }
}
