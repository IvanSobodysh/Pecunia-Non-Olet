using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public static class PriceCalculator
    {
        public static int Calculate(
            ItemDef def,
            int condition,
            float rarityMultiplier,
            IReadOnlyList<PriceModifier> modifiers)
        {
            if (def == null)
                return 0;

            float clamped = Mathf.Clamp(condition, 0, 100);
            float price = def.basePrice * rarityMultiplier * (0.3f + 0.7f * clamped / 100f);
            float add = 0f;
            float mul = 1f;

            if (modifiers != null)
            {
                for (int i = 0; i < modifiers.Count; i++)
                {
                    PriceModifier modifier = modifiers[i];
                    if (modifier.Op == ModifierOp.Add)
                        add += modifier.Value;
                    else
                        mul *= modifier.Value;
                }
            }

            price = (price + add) * mul;
            return Mathf.Max(0, Mathf.RoundToInt(price));
        }
    }
}
