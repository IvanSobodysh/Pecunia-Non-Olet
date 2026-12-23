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
        public List<string> tags = new List<string>();
        public Sprite sprite;
        public EffectDef effect;
        [Tooltip("Копіюється в екземпляр як прихована властивість. Порожнє, якщо її немає.")]
        public string latentTrait;
    }
}
