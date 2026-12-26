using System.Collections.Generic;
using UnityEngine;

namespace Pecunia.Data
{
    [CreateAssetMenu(fileName = "Item", menuName = "Pecunia/Item")]
    public sealed class ItemDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public ItemCategory category;
        public ItemRarity rarity;
        public int basePrice;
        public int power;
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
