using System;

namespace Pecunia.Data
{
    [Serializable]
    public sealed class HeroInstance
    {
        public string uid;
        public string typeId;
        public string name;
        public int money;
        public int trust;
        public bool alive = true;
        public int look;
    }
}
