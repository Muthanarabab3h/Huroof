using NUnit.Framework;

namespace MuthanaRebabah.Huroof.Editor.Tests
{
    public class ShaperTests
    {
        [Test]
        public void LettersTakeContextualForms()
        {
            // beh initial, yeh medial, teh final
            Assert.AreEqual("\uFE91\uFEF4\uFE96", ArabicShaper.Shape("بيت"));
        }

        [Test]
        public void RightJoiningLettersBreakTheWord()
        {
            // dal isolated, alef isolated, reh isolated
            Assert.AreEqual("\uFEA9\uFE8D\uFEAD", ArabicShaper.Shape("دار"));
        }

        [TestCase("لا", "\uFEFB")]
        [TestCase("لأ", "\uFEF7")]
        [TestCase("لإ", "\uFEF9")]
        [TestCase("لآ", "\uFEF5")]
        [TestCase("بلا", "\uFE91\uFEFC")]
        public void LamAlefBecomesOneGlyph(string text, string expected) =>
            Assert.AreEqual(expected, ArabicShaper.Shape(text));

        [Test]
        public void TashkeelDoesNotBreakJoins()
        {
            Assert.AreEqual("\uFE91\u064E\uFEF4\u0652\uFE96\u064C", ArabicShaper.Shape("بَيْتٌ"));
            Assert.AreEqual("\uFEFB\u064E", ArabicShaper.Shape("لَا"));
        }

        [TestCase("\u0635\u064E\u0651")]
        [TestCase("\u0635\u0651\u064E")]
        public void ShaddaComesBeforeItsVowel(string text) =>
            Assert.AreEqual("\uFEB9\u0651\u064E", ArabicShaper.Shape(text));

        [Test]
        public void PersianLettersJoin()
        {
            Assert.AreEqual("\uFB58\uFB7D\uFB93", ArabicShaper.Shape("پچگ"));
            Assert.AreEqual("\uFB8A\uFB90\uFBFD", ArabicShaper.Shape("ژکی"));
        }

        [Test]
        public void TatweelAndJoinersAreRespected()
        {
            Assert.AreEqual("\uFE91\u0640\uFE90", ArabicShaper.Shape("بـب"));
            Assert.AreEqual("\uFE8F\uFE8F", ArabicShaper.Shape("ب\u200Cب"));
            Assert.AreEqual("\uFE91", ArabicShaper.Shape("ب\u200D"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Hello, world 2.5")]
        public void OtherTextIsUnchanged(string text) => Assert.AreEqual(text, ArabicShaper.Shape(text));
    }
}
