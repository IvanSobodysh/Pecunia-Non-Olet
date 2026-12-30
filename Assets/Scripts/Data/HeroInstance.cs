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
        public bool alive = true;
        public int look;
        public int trust = 50;
        public bool jerk;
        public bool marked;
        public Discipline discipline = Discipline.Warrior;
        public int title;
    }
}
