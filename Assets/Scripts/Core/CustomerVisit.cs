using Pecunia.Data;

namespace Pecunia.Core
{
    public enum DealIntent
    {
        Sell = 0,
        Buy = 1,
        Request = 2
    }

    public enum OfferResult
    {
        Invalid = 0,
        Accepted = 1,
        Countered = 2,
        Left = 3,
        NotEnoughMoney = 4
    }

    public enum SaleResult
    {
        Invalid = 0,
        Sold = 1,
        Countered = 2,
        Left = 3,
        Caught = 4,
        NotSuitable = 5
    }

    public sealed class CustomerVisit
    {
        public ItemCategory wantCategory;
        public ItemRarity wantRarity;
        public bool exposed;
        public bool served;
        public float patience = 30f;
        public float patienceMax = 30f;
        public bool asked;
        public int budget;
        public int levelMin;
        public int levelMax = 10;
        public string wantDefId;
        public int wantCount = 1;
        public System.Collections.Generic.List<ItemInstance> shelf = new System.Collections.Generic.List<ItemInstance>();
        public int counterTotal;
        public System.Collections.Generic.List<ItemInstance> bag = new System.Collections.Generic.List<ItemInstance>();
        public string greeting;
        public System.Collections.Generic.HashSet<string> checkedItems = new System.Collections.Generic.HashSet<string>();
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
    }
}
