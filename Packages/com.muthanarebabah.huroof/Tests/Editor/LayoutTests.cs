using System.Text.RegularExpressions;
using NUnit.Framework;

namespace MuthanaRebabah.Huroof.Editor.Tests
{
    public class LayoutTests
    {
        static string Visual(string text, DigitStyle digits = DigitStyle.AsTyped)
        {
            var layout = new ArabicLayout();
            layout.Process(text, digits);
            return layout.ToVisual();
        }

        [Test]
        public void ArabicRunsRightToLeft() => Assert.AreEqual("\uFE96\uFEF4\uFE91", Visual("بيت"));

        [TestCase("2.5")]
        [TestCase("10:30")]
        [TestCase("50%")]
        [TestCase("1/2")]
        [TestCase("1,000")]
        [TestCase("10-20")]
        [TestCase("-5")]
        [TestCase("Unity 6")]
        [TestCase("Unity (6)")]
        [TestCase("New York")]
        public void LeftToRightRunsStayWhole(string run)
        {
            StringAssert.Contains(run, Visual("في " + run + " يوم"));
            StringAssert.StartsWith(run, Visual("يوم " + run));
        }

        [TestCase("(", ")")]
        [TestCase("[", "]")]
        [TestCase("{", "}")]
        [TestCase("«", "»")]
        public void BracketsMirror(string open, string close)
        {
            Assert.AreEqual(open + "\uFE96\uFEF4\uFE91" + close, Visual(open + "بيت" + close));
            StringAssert.StartsWith("(ok) ", Visual("بيت (ok)"));
        }

        [Test]
        public void EndPunctuationTakesParagraphDirection()
        {
            Assert.AreEqual("؟\uFE96\uFEF4\uFE91", Visual("بيت؟"));
            Assert.AreEqual(".Unity \uFE96\uFEF4\uFE91", Visual("بيت Unity."));
            Assert.AreEqual("Go \uFE96\uFEF4\uFE91.", Visual("Go بيت."));
        }

        [Test]
        public void EveryParagraphHasItsOwnDirection()
        {
            Assert.AreEqual("!\uFE96\uFEF4\uFE91\nHello!", Visual("بيت!\nHello!"));
        }

        [Test]
        public void TagsStayWholeAndAroundTheSameLetters()
        {
            var layout = new ArabicLayout();
            string output = layout.Process("<b>بيت</b> <color=#FF0000>ا<i>ب</i></color> <sprite=1>");
            Assert.AreEqual("<b>\uFE91\uFEF4\uFE96</b> <color=#FF0000>\uFE8D<i>\uFE8F</i></color> <sprite=1>", output);
            Assert.AreEqual(Regex.Matches(output, "<[a-z]").Count - 1, Regex.Matches(output, "</").Count);
        }

        [Test]
        public void TagInsideAWordDoesNotBreakJoins()
        {
            var layout = new ArabicLayout();
            Assert.AreEqual("\uFE91<color=red>\uFEF4</color>\uFE96", layout.Process("ب<color=red>ي</color>ت"));
        }

        [Test]
        public void DigitStyles()
        {
            StringAssert.Contains("٥٠%", Visual("خصم 50%", DigitStyle.ArabicIndic));
            StringAssert.Contains("Unity 6", Visual("مع Unity 6", DigitStyle.ArabicIndic));
            StringAssert.Contains("50", Visual("خصم ٥٠", DigitStyle.Western));
            StringAssert.Contains("٥٠", Visual("خصم ٥٠"));
            var layout = new ArabicLayout();
            Assert.AreEqual("<size=20>\uFE8F ٧</size>", layout.Process("<size=20>ب 7</size>", DigitStyle.ArabicIndic));
        }

        [Test]
        public void SourceIndexPointsToTypedText()
        {
            const string text = "<b>لا</b> ب";
            var layout = new ArabicLayout();
            string output = layout.Process(text);
            for (int i = 0; i < output.Length; i++)
                if (output[i] == '\uFE8F') Assert.AreEqual('ب', text[layout.SourceIndex(i)]);
            Assert.AreEqual('ل', text[layout.SourceIndex(output.IndexOf('\uFEFB'))]);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Hello <b>world</b> (2.5), a < b")]
        public void TextWithoutArabicIsUnchanged(string text) =>
            Assert.AreSame(text, new ArabicLayout().Process(text));
    }
}
