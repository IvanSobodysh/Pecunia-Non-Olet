using System;
using System.Collections.Generic;
using Pecunia.Data;

namespace Pecunia.Core
{
    public sealed class Inventory
    {
        readonly List<ItemInstance> items = new List<ItemInstance>();

        public event Action Changed;

        public IReadOnlyList<ItemInstance> Items => items;

        public void Add(ItemInstance item)
        {
            if (item == null || string.IsNullOrEmpty(item.uid))
                return;

            items.Add(item);
            Changed?.Invoke();
        }

        public bool Remove(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return false;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].uid != uid)
                    continue;

                items.RemoveAt(i);
                Changed?.Invoke();
                return true;
            }

            return false;
        }

        public ItemInstance Find(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return null;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].uid == uid)
                    return items[i];
            }

            return null;
        }
    }
}
