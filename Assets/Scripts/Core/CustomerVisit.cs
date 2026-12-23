using Pecunia.Data;

namespace Pecunia.Core
{
    public enum DealIntent
    {
        Sell = 0,
        Buy = 1
    }

    public enum OfferResult
    {
        Invalid = 0,
        Accepted = 1,
        Countered = 2,
        Left = 3,
        NotEnoughMoney = 4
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
        public int limit;
        public int patienceLeft;
    }
}
