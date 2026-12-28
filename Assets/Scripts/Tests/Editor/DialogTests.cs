using System.Collections.Generic;
using NUnit.Framework;
using Pecunia.Core;

namespace Pecunia.Tests
{
    public sealed class DialogTests
    {
        [Test]
        public void LinesAreFilledAndDoNotRepeatUntilExhausted()
        {
            var dialog = new Dialog("[hi]\nа {hero}\n[hi@mage]\nб {hero}", new SeededRng(1));
            var words = new Dictionary<string, string> { { "hero", "Боб" } };

            string first = dialog.Line("hi", "mage", words);
            string second = dialog.Line("hi", "mage", words);

            Assert.IsFalse(first == second);
            Assert.IsTrue(first.Contains("Боб"));
        }
    }
}
