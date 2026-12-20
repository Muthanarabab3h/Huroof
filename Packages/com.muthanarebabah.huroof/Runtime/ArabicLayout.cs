using System.Collections.Generic;
using System.Text;

namespace MuthanaRebabah.Huroof
{
    public enum DigitStyle
    {
        AsTyped,
        Western,
        ArabicIndic
    }

    /// <summary>
    /// Turns the typed text into what TextMeshPro receives: shaped, still in logical order,
    /// with a bidi level and a source index for every character. No UnityEngine dependency.
    /// </summary>
    internal sealed class ArabicLayout
    {
        static readonly HashSet<string> Tags = new HashSet<string>
        {
            "a", "align", "allcaps", "alpha", "b", "br", "color", "cr", "cspace", "duospace", "font", "font-weight",
            "gradient", "i", "indent", "line-height", "line-indent", "link", "lowercase", "margin", "margin-left",
            "margin-right", "mark", "material", "mspace", "nbsp", "nobr", "noparse", "page", "pos", "rotate", "s",
            "scale", "shy", "size", "smallcaps", "space", "sprite", "strikethrough", "style", "sub", "sup", "u",
            "uppercase", "voffset", "width", "zwj", "zwsp"
        };

        public string Output { get; private set; }
        public bool HasRtl { get; private set; }

        readonly StringBuilder builder = new StringBuilder();
        readonly List<int> source = new List<int>();
        readonly List<byte> ligatureMarks = new List<byte>();
        readonly List<int> paragraph = new List<int>();
        byte[] levels = System.Array.Empty<byte>();
        bool[] rtl = System.Array.Empty<bool>();
        bool[] skip = System.Array.Empty<bool>();

        public int SourceIndex(int output) => output >= 0 && output < source.Count ? source[output] : -1;
        public byte LigaturePart(int output) => output >= 0 && output < ligatureMarks.Count ? ligatureMarks[output] : (byte)0;

        public byte Level(int output)
        {
            int i = SourceIndex(output);
            return i < 0 ? (byte)0 : levels[i];
        }

        public bool IsRtlParagraph(int output)
        {
            int i = SourceIndex(output);
            return i >= 0 && rtl[i];
        }

        public string Process(string text, DigitStyle digits = DigitStyle.AsTyped, bool richText = true, bool escapes = true)
        {
            source.Clear();
            ligatureMarks.Clear();
            HasRtl = false;
            if (string.IsNullOrEmpty(text)) return Output = text;

            if (levels.Length < text.Length)
            {
                levels = new byte[text.Length * 2];
                rtl = new bool[text.Length * 2];
                skip = new bool[text.Length * 2];
            }
            System.Array.Clear(levels, 0, text.Length);
            System.Array.Clear(rtl, 0, text.Length);
            System.Array.Clear(skip, 0, text.Length);

            ResolveParagraphs(text, richText, escapes);
            if (!HasRtl && digits == DigitStyle.AsTyped)
            {
                for (int i = 0; i < text.Length; i++) { source.Add(i); ligatureMarks.Add(0); }
                return Output = text;
            }

            builder.Clear();
            ArabicShaper.Shape(text, skip, builder, source, ligatureMarks);
            for (int i = 0; i < builder.Length; i++)
            {
                int s = source[i];
                if (skip[s]) continue;
                if ((levels[s] & 1) == 1) builder[i] = Bidi.Mirror(builder[i]);
                if (Bidi.IsDigit(builder[i]) && !FollowsLatin(text, s)) builder[i] = Convert(builder[i], digits);
            }
            return Output = builder.ToString();
        }

        void ResolveParagraphs(string text, bool richText, bool escapes)
        {
            bool noparse = false;
            int start = 0;
            paragraph.Clear();

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int length = 1;
                bool newline = c == '\n' || c == '\v' || c == '\u2028' || c == '\u2029';

                if (richText && c == '<' && TryReadTag(text, i, out int end, out string name))
                {
                    bool closesNoparse = name == "noparse" && text[i + 1] == '/';
                    if (!noparse || closesNoparse)
                    {
                        length = end - i + 1;
                        newline = name == "br";
                        if (name == "noparse") noparse = !closesNoparse;
                        if (name == "sprite" || name == "space" || name == "nbsp") paragraph.Add(i); // neutral object
                        for (int k = i; k <= end; k++) skip[k] = true;
                    }
                }
                else if (escapes && c == '\\' && i + 1 < text.Length && "nrtv".IndexOf(text[i + 1]) >= 0)
                {
                    length = 2;
                    newline = text[i + 1] == 'n' || text[i + 1] == 'v';
                    skip[i] = skip[i + 1] = true;
                    paragraph.Add(i);
                }
                else if (!ArabicShaper.IsMark(c) && c != '\u200C' && c != '\u200D')
                {
                    paragraph.Add(i);
                }

                i += length - 1;
                if (!newline && i < text.Length - 1) continue;

                bool isRtl = Bidi.IsRtlParagraph(text, paragraph);
                foreach (int k in paragraph) HasRtl |= Bidi.IsStrongRtl(text[k]);
                Bidi.Resolve(text, paragraph, isRtl, levels);
                FillSkipped(start, i, isRtl);
                paragraph.Clear();
                start = i + 1;
            }
        }

        // Marks, tags and joiners follow the character before them.
        void FillSkipped(int start, int end, bool isRtl)
        {
            byte level = (byte)(isRtl ? 1 : 0);
            int next = 0;
            for (int i = start; i <= end; i++)
            {
                rtl[i] = isRtl;
                if (next < paragraph.Count && paragraph[next] == i) { level = levels[i]; next++; }
                else levels[i] = level;
            }
        }

        static bool TryReadTag(string text, int start, out int end, out string name)
        {
            name = null;
            end = -1;
            int limit = System.Math.Min(text.Length, start + 128);
            for (int i = start + 1; i < limit; i++)
            {
                if (text[i] == '<') return false;
                if (text[i] == '>') { end = i; break; }
            }
            if (end < 0) return false;

            int from = text[start + 1] == '/' ? start + 2 : start + 1;
            if (text[from] == '#') { name = "color"; return true; }
            int to = from;
            while (to < end && (char.IsLetter(text[to]) || text[to] == '-')) to++;
            name = text.Substring(from, to - from).ToLowerInvariant();
            return Tags.Contains(name);
        }

        // "Unity 6" keeps its digit in every style.
        bool FollowsLatin(string text, int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (skip[i] || !char.IsLetter(text[i])) { if (text[i] == '\n') return false; continue; }
                return !Bidi.IsStrongRtl(text[i]);
            }
            return false;
        }

        static char Convert(char digit, DigitStyle style)
        {
            if (style == DigitStyle.AsTyped) return digit;
            int value = digit >= '\u06F0' ? digit - '\u06F0' : digit >= '\u0660' ? digit - '\u0660' : digit - '0';
            return (char)((style == DigitStyle.Western ? '0' : '\u0660') + value);
        }

        /// <summary>The whole text on one line in left to right glyph order, without tags. Used by the inspector and tests.</summary>
        public string ToVisual()
        {
            if (string.IsNullOrEmpty(Output)) return Output;
            builder.Clear();
            int lineStart = 0;
            while (lineStart < Output.Length)
            {
                int end = Output.IndexOf('\n', lineStart);
                if (end < 0) end = Output.Length;
                var clusters = new List<string>();
                var clusterLevels = new List<byte>();
                for (int i = lineStart; i < end; i++)
                {
                    if (skip[source[i]]) continue;
                    if (clusters.Count > 0 && ArabicShaper.IsMark(Output[i])) clusters[clusters.Count - 1] += Output[i];
                    else { clusters.Add(Output[i].ToString()); clusterLevels.Add(Level(i)); }
                }
                var order = new int[clusters.Count];
                Bidi.Reorder(clusterLevels.ToArray(), order, order.Length);
                foreach (int k in order) builder.Append(clusters[k]);
                if (end < Output.Length) builder.Append('\n');
                lineStart = end + 1;
            }
            return builder.ToString();
        }
    }
}
