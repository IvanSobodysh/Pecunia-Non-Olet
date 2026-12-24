using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Core
{
    public static class ItemFactory
    {
        public static ItemInstance Create(ItemDef def, int condition, int buyPrice)
        {
            int power = Appraisal.HonestPower(def, condition);
            return new ItemInstance
            {
                uid = System.Guid.NewGuid().ToString("N"),
                defId = def != null ? def.id : string.Empty,
                condition = Mathf.Clamp(condition, 0, 100),
                upgrades = new System.Collections.Generic.List<string>(),
                hiddenTrait = def != null ? def.latentTrait : string.Empty,
                ownerHistory = new System.Collections.Generic.List<string>(),
                buyPrice = Mathf.Max(0, buyPrice),
                truePower = power,
                apparentPower = power
            };
        }
    }
}
