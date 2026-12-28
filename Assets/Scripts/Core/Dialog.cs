using System.Collections.Generic;

namespace Pecunia.Core
{
    // Репліки з текстового файлу; не повторюються, доки не скінчаться.
    public sealed class Dialog
    {
        readonly Dictionary<string, List<string>> sections;
        readonly HashSet<string> used = new HashSet<string>();
        readonly SeededRng rng;

        public Dialog(string source, SeededRng rng)
        {
            sections = TavernChat.Parse(source);
            this.rng = rng;
        }

        public string Line(string key, string heroType, IReadOnlyDictionary<string, string> values)
        {
            var pool = new List<string>();
            if (sections.TryGetValue(key, out List<string> common))
                pool.AddRange(common);
            if (sections.TryGetValue(key + "@" + heroType, out List<string> own))
                pool.AddRange(own);
            if (pool.Count == 0)
                return string.Empty;

            List<string> fresh = pool.FindAll(line => !used.Contains(line));
            if (fresh.Count == 0)
            {
                foreach (string line in pool)
                    used.Remove(line);
                fresh = pool;
            }

            string picked = fresh[rng.NextIndex(fresh.Count)];
            used.Add(picked);
            foreach (KeyValuePair<string, string> pair in values)
                picked = picked.Replace("{" + pair.Key + "}", pair.Value);
            return picked;
        }
    }
}
