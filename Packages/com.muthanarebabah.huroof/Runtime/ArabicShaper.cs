using System.Collections.Generic;
using System.Text;

namespace MuthanaRebabah.Huroof
{
    /// <summary>
    /// Replaces Arabic letters with their contextual presentation forms.
    /// The text stays in logical (typing) order. No UnityEngine dependency.
    /// </summary>
    public static class ArabicShaper
    {
        const char Tatweel = '\u0640';
        const char Zwnj = '\u200C';
        const char Zwj = '\u200D';
        const char Lam = '\u0644';
        const char Shadda = '\u0651';

        // Presentation forms per letter, in Unicode order: isolated, final, initial, medial.
        // One form: never joins. Two forms: joins the previous letter only. Four forms: joins both sides.
        static readonly Dictionary<char, string> Forms = BuildForms();

        static Dictionary<char, string> BuildForms()
        {
            var forms = new Dictionary<char, string>();

            void Range(char letter, int first, int count)
            {
                var s = new char[count];
                for (int i = 0; i < count; i++) s[i] = (char)(first + i);
                forms[letter] = new string(s);
            }

            Range('\u0621', 0xFE80, 1); // hamza
            Range('\u0622', 0xFE81, 2); // alef madda
            Range('\u0623', 0xFE83, 2); // alef hamza above
            Range('\u0624', 0xFE85, 2); // waw hamza
            Range('\u0625', 0xFE87, 2); // alef hamza below
            Range('\u0626', 0xFE89, 4); // yeh hamza
            Range('\u0627', 0xFE8D, 2); // alef
            Range('\u0628', 0xFE8F, 4); // beh
            Range('\u0629', 0xFE93, 2); // teh marbuta
            Range('\u062A', 0xFE95, 4); // teh
            Range('\u062B', 0xFE99, 4); // theh
            Range('\u062C', 0xFE9D, 4); // jeem
            Range('\u062D', 0xFEA1, 4); // hah
            Range('\u062E', 0xFEA5, 4); // khah
            Range('\u062F', 0xFEA9, 2); // dal
            Range('\u0630', 0xFEAB, 2); // thal
            Range('\u0631', 0xFEAD, 2); // reh
            Range('\u0632', 0xFEAF, 2); // zain
            Range('\u0633', 0xFEB1, 4); // seen
            Range('\u0634', 0xFEB5, 4); // sheen
            Range('\u0635', 0xFEB9, 4); // sad
            Range('\u0636', 0xFEBD, 4); // dad
            Range('\u0637', 0xFEC1, 4); // tah
            Range('\u0638', 0xFEC5, 4); // zah
            Range('\u0639', 0xFEC9, 4); // ain
            Range('\u063A', 0xFECD, 4); // ghain
            Range('\u0641', 0xFED1, 4); // feh
            Range('\u0642', 0xFED5, 4); // qaf
            Range('\u0643', 0xFED9, 4); // kaf
            Range('\u0644', 0xFEDD, 4); // lam
            Range('\u0645', 0xFEE1, 4); // meem
            Range('\u0646', 0xFEE5, 4); // noon
            Range('\u0647', 0xFEE9, 4); // heh
            Range('\u0648', 0xFEED, 2); // waw
            forms['\u0649'] = "\uFEEF\uFEF0\uFBE8\uFBE9"; // alef maksura
            Range('\u064A', 0xFEF1, 4); // yeh
            Range('\u0671', 0xFB50, 2); // alef wasla
            Range('\u067E', 0xFB56, 4); // peh
            Range('\u0686', 0xFB7A, 4); // tcheh
            Range('\u0698', 0xFB8A, 2); // jeh
            Range('\u06A9', 0xFB8E, 4); // keheh
            Range('\u06AF', 0xFB92, 4); // gaf
            Range('\u06CC', 0xFBFC, 4); // farsi yeh
            return forms;
        }

        /// <summary>Shapes plain text. The result is still in logical order.</summary>
        public static string Shape(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var output = new StringBuilder(text.Length);
            Shape(text, null, output, null, null);
            return output.ToString();
        }

        /// <param name="skip">Marks characters that belong to a rich text tag; they are copied and never break joining.</param>
        /// <param name="source">Receives the index in <paramref name="text"/> of every output character.</param>
        /// <param name="ligatureMarks">Receives 1 for a mark on the lam of a lam-alef, 2 for a mark on its alef, otherwise 0.</param>
        internal static void Shape(string text, bool[] skip, StringBuilder output, List<int> source, List<byte> ligatureMarks)
        {
            bool previousJoins = false; // the previous letter reaches towards this one
            int ligatureAlef = -1;      // index of the alef already drawn by the last lam-alef
            byte ligaturePart = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                char shaped = c;

                if (skip != null && skip[i])
                {
                    // copied as is
                }
                else if (i == ligatureAlef)
                {
                    ligaturePart = 2;
                    continue;
                }
                else if (IsMark(c))
                {
                    // Unicode stores the vowel before the shadda, but the shadda sits on the letter and the vowel on top of it.
                    if (c >= '\u064B' && c <= '\u0650' && i + 1 < text.Length && text[i + 1] == Shadda)
                        Append(output, source, ligatureMarks, Shadda, ++i, ligaturePart);
                    Append(output, source, ligatureMarks, c, i, ligaturePart);
                    continue;
                }
                else if (c == Zwj || c == Zwnj)
                {
                    previousJoins = c == Zwj;
                    continue; // only affects joining, has no glyph of its own
                }
                else
                {
                    ligaturePart = 0;
                    if (Forms.TryGetValue(c, out string forms))
                    {
                        int next = NextLetter(text, skip, i);
                        char ligature = c == Lam && next >= 0 ? LamAlef(text[next]) : '\0';
                        if (ligature != '\0')
                        {
                            shaped = (char)(ligature + (previousJoins ? 1 : 0));
                            previousJoins = false;
                            ligatureAlef = next;
                            ligaturePart = 1;
                        }
                        else
                        {
                            bool joinsPrevious = previousJoins && forms.Length >= 2;
                            bool joinsNext = forms.Length == 4 && next >= 0 && JoinsPrevious(text[next]);
                            shaped = forms[joinsNext ? (joinsPrevious ? 3 : 2) : (joinsPrevious ? 1 : 0)];
                            previousJoins = forms.Length == 4;
                        }
                    }
                    else
                    {
                        previousJoins = c == Tatweel;
                    }
                }

                Append(output, source, ligatureMarks, shaped, i, 0);
            }
        }

        static void Append(StringBuilder output, List<int> source, List<byte> ligatureMarks, char c, int index, byte part)
        {
            output.Append(c);
            source?.Add(index);
            ligatureMarks?.Add(part);
        }

        static int NextLetter(string text, bool[] skip, int index)
        {
            for (int i = index + 1; i < text.Length; i++)
                if ((skip == null || !skip[i]) && !IsMark(text[i])) return i;
            return -1;
        }

        static bool JoinsPrevious(char c) =>
            c == Tatweel || c == Zwj || (Forms.TryGetValue(c, out string forms) && forms.Length >= 2);

        static char LamAlef(char alef)
        {
            switch (alef)
            {
                case '\u0622': return '\uFEF5';
                case '\u0623': return '\uFEF7';
                case '\u0625': return '\uFEF9';
                case '\u0627': return '\uFEFB';
                default: return '\0';
            }
        }

        /// <summary>True for tashkeel and other Arabic combining marks.</summary>
        public static bool IsMark(char c) =>
            (c >= '\u064B' && c <= '\u065F') || c == '\u0670' ||
            (c >= '\u0610' && c <= '\u061A') ||
            (c >= '\u06D6' && c <= '\u06DC') || (c >= '\u06DF' && c <= '\u06E4') ||
            c == '\u06E7' || c == '\u06E8' || (c >= '\u06EA' && c <= '\u06ED');
    }
}
