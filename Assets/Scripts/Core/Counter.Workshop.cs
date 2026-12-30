using System.Collections.Generic;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public enum Shop { Smith = 0, Armorer = 1, Jeweler = 2, Apothecary = 3 }

    // Майстри: чим більше купуєш, тим ширший асортимент.
    public sealed partial class Counter
    {
        public const int PotionStack = 10;

        // Найвищий доступний рівень для репутації 0%, 10% … 100% (0 = рідкість ще закрита).
        static readonly int[][] Unlocks =
        {
            new[] { 2, 4, 6, 8, 10, 10, 10, 10, 10, 10, 10 },
            new[] { 0, 0, 2, 4, 6, 8, 10, 10, 10, 10, 10 },
            new[] { 0, 0, 0, 0, 2, 4, 6, 8, 10, 10, 10 },
            new[] { 0, 0, 0, 0, 0, 0, 2, 4, 6, 8, 10 }
        };

        readonly float[] shopRating = new float[4];

        public float MasterPriceFactor { get; set; } = 0.8f;
        public float RepPerItem { get; set; } = 2f;
        public float RepPerStack { get; set; } = 3f;
        // Знижка за кожні 10% репутації. Нуль = знижок поки немає.
        public float DiscountPerTier { get; set; }

        public int ShopRating(Shop shop)
        {
            return Mathf.RoundToInt(shopRating[(int)shop]);
        }

        public static int MaxLevel(ItemRarity rarity, int rating)
        {
            int row = (int)rarity;
            return row >= 0 && row < Unlocks.Length ? Unlocks[row][Mathf.Clamp(rating / 10, 0, 10)] : 0;
        }

        public static ItemCategory Sells(Shop shop)
        {
            return shop == Shop.Smith ? ItemCategory.Weapon : shop == Shop.Armorer ? ItemCategory.Armor
                : shop == Shop.Jeweler ? ItemCategory.Trinket : ItemCategory.Consumable;
        }

        public List<ItemDef> Goods(Shop shop, Discipline filter)
        {
            var goods = new List<ItemDef>();
            foreach (ItemDef def in catalog.items)
            {
                if (def != null && def.category == Sells(shop) && def.level <= MaxLevel(def.rarity, ShopRating(shop))
                    && (filter == Discipline.Any || def.discipline == filter))
                    goods.Add(def);
            }

            goods.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.level.CompareTo(b.level));
            return goods;
        }

        public static int LotSize(ItemDef def)
        {
            return def.category == ItemCategory.Consumable ? PotionStack : 1;
        }

        // Ціна однієї штуки в майстра.
        public int UnitCost(Shop shop, ItemDef def)
        {
            float discount = Mathf.Clamp01(DiscountPerTier * (ShopRating(shop) / 10));
            return Mathf.Max(1, Mathf.RoundToInt(Appraisal.Value(def, 100, 0) * MasterPriceFactor * (1f - discount)));
        }

        public bool BuyFromMaster(Shop shop, ItemDef def)
        {
            if (def == null || def.category != Sells(shop) || def.level > MaxLevel(def.rarity, ShopRating(shop)))
                return false;

            int lot = LotSize(def);
            int unit = UnitCost(shop, def);
            if (Money < unit * lot)
                return false;

            Money -= unit * lot;
            for (int i = 0; i < lot; i++)
                Stock.Add(ItemFactory.Create(def, 100, unit));

            shopRating[(int)shop] = Mathf.Min(100f, shopRating[(int)shop] + (lot > 1 ? RepPerStack : RepPerItem));
            Changed?.Invoke();
            return true;
        }
    }
}
