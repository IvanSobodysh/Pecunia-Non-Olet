using System.Collections.Generic;

namespace Pecunia.Core
{
    // Тексти з файлів "ключ=значення". Нова мова = новий файл, без змін у коді.
    public static class Loc
    {
        static readonly Dictionary<string, string> table = new Dictionary<string, string>();

        public static void Load(string source)
        {
            table.Clear();
            foreach (string raw in (source ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                int split = line.IndexOf('=');
                if (line.Length == 0 || line[0] == '#' || split <= 0)
                    continue;

                table[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim().Replace("\\n", "\n");
            }
        }

        public static string T(string key, params object[] args)
        {
            string value = table.TryGetValue(key, out string found) ? found : key;
            return args.Length == 0 ? value : string.Format(value, args);
        }

        public static string Or(string key, string fallback)
        {
            return table.TryGetValue(key, out string found) ? found : fallback;
        }
    }
}
