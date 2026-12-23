using System;
using UnityEngine;

namespace Pecunia.Data
{
    [Serializable]
    public struct RarityRule
    {
        public ItemRarity rarity;
        public float priceMultiplier;
    }

    [CreateAssetMenu(fileName = "RarityTable", menuName = "Pecunia/Rarity Table")]
    public sealed class RarityTable : ScriptableObject
    {
        public RarityRule[] rules = Array.Empty<RarityRule>();

        public float Multiplier(ItemRarity rarity)
        {
            if (rules == null)
                return 1f;

            for (int i = 0; i < rules.Length; i++)
            {
                if (rules[i].rarity == rarity)
                    return rules[i].priceMultiplier;
            }

            return 1f;
        }
    }
}
