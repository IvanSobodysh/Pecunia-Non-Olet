using UnityEngine;

namespace Pecunia.Data
{
    [CreateAssetMenu(fileName = "ItemCatalog", menuName = "Pecunia/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        public ItemDef[] items = System.Array.Empty<ItemDef>();

        public ItemDef Find(string id)
        {
            if (items == null || string.IsNullOrEmpty(id))
                return null;

            for (int i = 0; i < items.Length; i++)
            {
                ItemDef item = items[i];
                if (item != null && item.id == id)
                    return item;
            }

            return null;
        }
    }
}
