using System;
using System.Collections.Generic;

namespace Pecunia.Data
{
    [Serializable]
    public sealed class ItemInstance
    {
        public string uid;
        public string defId;
        public int condition;
        public List<string> upgrades = new List<string>();
        public string hiddenTrait;
        public List<string> ownerHistory = new List<string>();
        public int buyPrice;
        public int plus;
        public int shownPlus;
        public float appraisalBias = 0.5f;
        public int studied;

        public bool IsBroken => condition <= 0;
    }
}
