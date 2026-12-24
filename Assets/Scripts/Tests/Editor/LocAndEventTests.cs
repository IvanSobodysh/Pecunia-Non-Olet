using NUnit.Framework;
using Pecunia.Core;
using Pecunia.Data;
using UnityEngine;

namespace Pecunia.Tests
{
    public sealed class LocAndEventTests
    {
        [Test]
        public void TextsAreFormattedAndFallBack()
        {
            Loc.Load("# c\nhello=Hi {0}");

            Assert.AreEqual("Hi Bob", Loc.T("hello", "Bob"));
            Assert.AreEqual("missing", Loc.T("missing"));
            Loc.Load("");
        }

        [Test]
        public void EventPriceCanBeLimitedToOneCategory()
        {
            var guide = ScriptableObject.CreateInstance<EventDef>();
            guide.onlyCategory = true;
            guide.category = ItemCategory.Weapon;

            Assert.AreEqual(2f, guide.PriceFor(2f, ItemCategory.Weapon));
            Assert.AreEqual(1f, guide.PriceFor(2f, ItemCategory.Armor));
        }
    }
}
