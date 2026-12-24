using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public static class Appraisal
    {
        public const int Steps = 4;

        public static bool IsGear(ItemDef def)
        {
            return def != null && (def.category == ItemCategory.Weapon
                || def.category == ItemCategory.Armor || def.category == ItemCategory.Trinket);
        }

        public static int HonestPower(ItemDef def, int condition)
        {
            if (def == null || condition <= 0)
                return 0;

            return Mathf.RoundToInt(def.power * (0.3f + 0.7f * Mathf.Clamp(condition, 0, 100) / 100f));
        }

        public static bool IsFake(ItemInstance item)
        {
            return item.truePower < item.apparentPower * 0.7f;
        }

        // Вилка, яку бачить гравець: з кожним поглядом вужча, на четвертому точна.
        public static void Range(ItemInstance item, int step, out int low, out int high)
        {
            float spread = Mathf.Max(Mathf.Max(item.apparentPower - item.truePower, item.truePower - item.apparentPower),
                Mathf.Max(item.apparentPower * 0.6f, 6f));
            float width = spread * 1.3f * Mathf.Max(0, Steps - step) / Steps;
            low = Mathf.Max(0, Mathf.RoundToInt(item.truePower - width * item.appraisalBias));
            high = Mathf.RoundToInt(item.truePower + width * (1f - item.appraisalBias));
        }

        public static bool HasEvidence(ItemInstance item, int step)
        {
            if (item == null || step <= 0)
                return false;

            Range(item, step, out _, out int high);
            return high <= item.apparentPower * 0.7f;
        }

        // Скільки коштувала б річ, якби її сила справді дорівнювала power.
        public static int Value(int honestPrice, ItemDef def, int condition, int power)
        {
            float scale = (power + 5f) / (HonestPower(def, condition) + 5f);
            return Mathf.Max(1, Mathf.RoundToInt(honestPrice * scale));
        }
    }
}
