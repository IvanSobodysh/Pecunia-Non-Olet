using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    // Усі формули цін, заточки та сили в одному місці.
    public static class Appraisal
    {
        public const int Steps = 4;
        public const int MaxPlus = 12;

        static readonly float[] PlusPrice =
            { 1f, 1.12f, 1.25f, 1.42f, 1.6f, 1.87f, 2.15f, 2.57f, 3f, 3.8f, 4.6f, 6f, 7.5f };

        public static bool IsGear(ItemDef def)
        {
            return def != null && (def.category == ItemCategory.Weapon
                || def.category == ItemCategory.Armor || def.category == ItemCategory.Trinket);
        }

        public static float ConditionPrice(int condition)
        {
            if (condition >= 100) return 1f;
            if (condition >= 76) return 0.95f;
            if (condition >= 51) return 0.85f;
            if (condition >= 26) return 0.8f;
            return 0.65f;
        }

        // Ринкова ціна: чиста ціна з картки × заточка × стан.
        public static int Value(ItemDef def, int condition, int plus)
        {
            if (def == null)
                return 0;

            float value = def.basePrice * PlusPrice[Mathf.Clamp(plus, 0, MaxPlus)] * ConditionPrice(condition);
            return Mathf.Max(1, Mathf.RoundToInt(value));
        }

        // Урон або захист для показу на картці.
        public static int Stat(int baseStat, int plus)
        {
            return Mathf.RoundToInt(baseStat * (1f + 0.08f * plus));
        }

        // Сила в поході: рівень, справжня заточка та стан.
        public static int Power(ItemDef def, int condition, int plus)
        {
            if (!IsGear(def) || condition <= 0)
                return 0;

            float power = def.level * 4f * (1f + 0.08f * plus) * (0.3f + 0.7f * Mathf.Clamp(condition, 0, 100) / 100f);
            return Mathf.RoundToInt(power);
        }

        public static bool IsFake(ItemInstance item)
        {
            return item.shownPlus > item.plus;
        }

        // Вилка заточки, яку бачить гравець; на четвертому кроці точна.
        public static void Range(ItemInstance item, int step, out int low, out int high)
        {
            float spread = Mathf.Max(Mathf.Max(item.shownPlus - item.plus, item.plus - item.shownPlus), 4);
            float width = spread * 1.3f * Mathf.Max(0, Steps - step) / Steps;
            low = Mathf.Max(0, Mathf.RoundToInt(item.plus - width * item.appraisalBias));
            high = Mathf.Min(MaxPlus, Mathf.RoundToInt(item.plus + width * (1f - item.appraisalBias)));
        }

        public static bool HasEvidence(ItemInstance item, int step)
        {
            if (item == null || step <= 0)
                return false;

            Range(item, step, out _, out int high);
            return high < item.shownPlus;
        }
    }
}
