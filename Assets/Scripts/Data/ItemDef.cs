using System.Collections.Generic;
using UnityEngine;

namespace Pecunia.Data
{
    public enum Discipline { Any = 0, Warrior = 1, Mage = 2, Archer = 3 }

    [CreateAssetMenu(fileName = "Item", menuName = "Pecunia/Item")]
    public sealed class ItemDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public ItemCategory category;
        public ItemRarity rarity;
        public int basePrice;
        public int power;
        [Tooltip("Хто може носити. Any = будь-хто.")]
        public Discipline discipline;
        [Range(1, 10)] public int level = 1;
        [Tooltip("Базовий урон зброї, захист броні або бонус амулета.")]
        public int baseStat;
        [TextArea] public string description;
        public List<string> tags = new List<string>();
        public Sprite sprite;
        public EffectDef effect;
        [Tooltip("Копіюється в екземпляр як прихована властивість. Порожнє, якщо її немає.")]
        public string latentTrait;
    }
}
