using System.Collections.Generic;

namespace Pecunia.Core
{
    public struct ChatEvent
    {
        public string kind;
        public string hero;
        public string item;
    }

    public struct ChatLine
    {
        public string nick;
        public string text;
    }

    public static class TavernChat
    {
        public static Dictionary<string, List<string>> Parse(string source)
        {
            var sections = new Dictionary<string, List<string>>();
            List<string> current = null;
            foreach (string raw in (source ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;

                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    current = new List<string>();
                    sections[line.Substring(1, line.Length - 2)] = current;
                }
                else if (current != null)
                    current.Add(line);
            }

            return sections;
        }

        // Фонова балаканина, між якою трапляються реакції на події дня.
        public static List<ChatLine> Build(Dictionary<string, List<string>> phrases, IReadOnlyList<ChatEvent> events,
            IReadOnlyList<string> nicks, SeededRng rng, int noiseCount, HashSet<string> used = null)
        {
            var blocks = new List<List<ChatLine>>();
            // Фоном служать усі розділи, крім реакцій на угоди.
            var all = new List<string>();
            foreach (KeyValuePair<string, List<string>> section in phrases)
            {
                if (!IsReaction(section.Key))
                    all.AddRange(section.Value);
            }

            var pool = used == null ? new List<string>(all) : all.FindAll(line => !used.Contains(line));
            if (used != null && pool.Count < noiseCount)
            {
                used.Clear();
                pool = new List<string>(all);
            }

            for (int i = 0; i < noiseCount && pool.Count > 0; i++)
            {
                int index = rng.NextIndex(pool.Count);
                used?.Add(pool[index]);
                blocks.Add(Talk(pool[index], default(ChatEvent), nicks, rng));
                pool.RemoveAt(index);
            }

            int first = events.Count > 8 ? events.Count - 8 : 0;
            for (int i = first; i < events.Count; i++)
            {
                if (phrases.TryGetValue(events[i].kind, out List<string> options) && options.Count > 0)
                    blocks.Insert(rng.NextInt(0, blocks.Count + 1),
                        Talk(options[rng.NextIndex(options.Count)], events[i], nicks, rng));
            }

            var lines = new List<ChatLine>();
            foreach (List<ChatLine> block in blocks)
                lines.AddRange(block);
            return lines;
        }

        static bool IsReaction(string key)
        {
            return key == "sold" || key == "bought" || key == "died" || key == "junk" || key == "survived"
                || key == "win" || key == "caught" || key == "flee";
        }

        static List<ChatLine> Talk(string phrase, ChatEvent about, IReadOnlyList<string> nicks, SeededRng rng)
        {
            var talk = new List<ChatLine>();
            // Про себе герой пише сам, про загиблих пишуть інші.
            bool own = about.kind == "sold" || about.kind == "bought" || about.kind == "win"
                || about.kind == "caught" || about.kind == "flee";
            // У фонових фразах {hero} означає випадкового гравця.
            if (string.IsNullOrEmpty(about.hero) && phrase.StartsWith("{hero}"))
            {
                // Системне повідомлення (досягнення) пишеться без автора.
                string someone = nicks.Count > 0 ? nicks[rng.NextIndex(nicks.Count)] : Loc.T("chat.anon");
                talk.Add(new ChatLine { nick = "", text = phrase.Replace("{hero}", someone) });
                return talk;
            }

            foreach (string part in phrase.Split(new[] { " / " }, System.StringSplitOptions.None))
            {
                string nick = talk.Count == 0 && own ? about.hero
                    : nicks.Count > 0 ? nicks[rng.NextIndex(nicks.Count)] : Loc.T("chat.anon");
                string hero = about.hero ?? (nicks.Count > 0 ? nicks[rng.NextIndex(nicks.Count)] : "");
                talk.Add(new ChatLine
                {
                    nick = nick,
                    text = part.Replace("{hero}", hero).Replace("{item}", about.item ?? "")
                });
            }

            return talk;
        }
    }
}
