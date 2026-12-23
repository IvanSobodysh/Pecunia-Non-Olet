using System;
using System.Collections.Generic;

namespace Pecunia.Core
{
    public sealed class JournalEntry
    {
        public string kind;
        public string heroTypeId;
        public string heroName;
        public string itemUid;
        public string itemDefId;
        public int price;
        public int day;
    }

    public sealed class Journal
    {
        readonly List<JournalEntry> entries = new List<JournalEntry>();

        public event Action Changed;

        public int Day { get; set; } = 1;

        public IReadOnlyList<JournalEntry> Entries => entries;

        public void Record(string kind, CustomerVisit visit, int price)
        {
            var entry = new JournalEntry
            {
                kind = kind,
                heroTypeId = visit != null && visit.hero != null ? visit.hero.typeId : string.Empty,
                heroName = visit != null && visit.hero != null ? visit.hero.name : string.Empty,
                itemUid = visit != null && visit.item != null ? visit.item.uid : string.Empty,
                itemDefId = visit != null && visit.item != null ? visit.item.defId : string.Empty,
                price = price,
                day = Day
            };
            entries.Add(entry);
            Changed?.Invoke();
        }
    }
}
