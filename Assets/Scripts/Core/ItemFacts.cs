using System.Collections.Generic;
using System.Text;
using Pecunia.Data;

namespace Pecunia.Core
{
    public static class ItemFacts
    {
        public const int Count = 7;

        public static void Write(ItemDef def, ItemInstance item, int claimedCondition, int revealed, List<string> lines)
        {
            if (lines == null || item == null || revealed <= 0)
                return;

            int shown = revealed > Count ? Count : revealed;
            for (int i = 0; i < shown; i++)
                lines.Add(Line(def, item, claimedCondition, i));
        }

        static string Line(ItemDef def, ItemInstance item, int claimedCondition, int index)
        {
            switch (index)
            {
                case 1:
                    return "категорія: " + CategoryName(def != null ? def.category : ItemCategory.Junk);
                case 2:
                    return "рідкість: " + (def != null ? RarityName(def.rarity) : "невідома");
                case 0:
                    if (claimedCondition != item.condition)
                        return "стан: " + item.condition + " (казали " + claimedCondition + ")";
                    return "стан: " + item.condition;
                case 3:
                    return "сила: " + (def != null ? def.power.ToString() : "0");
                case 4:
                    return "теги: " + Tags(def);
                case 5:
                    return string.IsNullOrEmpty(item.hiddenTrait)
                        ? "приховане: немає"
                        : "приховане: " + item.hiddenTrait;
                default:
                    if (def == null || def.effect == null)
                        return "ефект: немає";
                    return "ефект: " + def.effect.stat + " " + def.effect.magnitude;
            }
        }

        static string Tags(ItemDef def)
        {
            if (def == null || def.tags == null || def.tags.Count == 0)
                return "немає";

            var builder = new StringBuilder();
            for (int i = 0; i < def.tags.Count; i++)
            {
                if (i > 0)
                    builder.Append(", ");
                builder.Append(def.tags[i]);
            }

            return builder.ToString();
        }

        static string RarityName(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.White: return "біла";
                case ItemRarity.Green: return "зелена";
                case ItemRarity.Blue: return "синя";
                case ItemRarity.Purple: return "фіолетова";
                case ItemRarity.Gold: return "золота";
                case ItemRarity.Orange: return "помаранчева";
                default: return rarity.ToString();
            }
        }

        static string CategoryName(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Weapon: return "зброя";
                case ItemCategory.Armor: return "обладунок";
                case ItemCategory.Trinket: return "дрібничка";
                case ItemCategory.Material: return "матеріал";
                case ItemCategory.Consumable: return "витратне";
                case ItemCategory.Junk: return "мотлох";
                default: return category.ToString();
            }
        }
    }
}
