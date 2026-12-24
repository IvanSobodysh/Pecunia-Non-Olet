using NUnit.Framework;
using Pecunia.Core;

namespace Pecunia.Tests
{
    public sealed class TavernChatTests
    {
        [Test]
        public void ChatMentionsTheDeadHeroAndItem()
        {
            var phrases = TavernChat.Parse("# c\n[noise]\nпривіт\n[died]\nF за {hero}, {item} / F");
            var events = new[] { new ChatEvent { kind = "died", hero = "Bob", item = "Кочерга" } };

            var lines = TavernChat.Build(phrases, events, new[] { "Nick" }, new SeededRng(1), 1);

            Assert.AreEqual(3, lines.Count);
            Assert.IsTrue(lines.Exists(l => l.text == "F за Bob, Кочерга"));
        }
    }
}
