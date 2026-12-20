using System.Collections.Generic;

namespace MuthanaRebabah.Huroof
{
    /// <summary>
    /// Simplified Unicode bidirectional algorithm (UAX #9) for one paragraph.
    /// Levels: even = left to right, odd = right to left. No UnityEngine dependency.
    ///
    /// 1. The first strong character sets the paragraph direction.
    /// 2. Numbers keep . , : / - between digits and an attached sign, % or currency symbol.
    /// 3. A number after a Latin word belongs to that word ("Unity 6"), otherwise it is its own run.
    /// 4. Brackets take the direction of their content and context, so a pair never splits.
    /// 5. Other neutrals take the direction shared by both sides, otherwise the paragraph direction.
    /// Explicit embedding and isolate controls are not supported.
    /// </summary>
    public static class Bidi
    {
        enum Type : byte { Neutral, Left, Right, Number }

        const string Opening = "([{\u00AB";
        const string Closing = ")]}\u00BB";

        public static bool IsStrongRtl(char c) => TypeOf(c) == Type.Right;

        public static char Mirror(char c)
        {
            int i = Opening.IndexOf(c);
            if (i >= 0) return Closing[i];
            i = Closing.IndexOf(c);
            return i >= 0 ? Opening[i] : c;
        }

        static Type TypeOf(char c)
        {
            if (IsDigit(c)) return Type.Number;
            if (c == '\u200F' || c == '\u061B' || c == '\u061F' ||
                (c >= '\u0590' && c <= '\u08FF' && char.IsLetter(c)) ||
                (c >= '\uFB1D' && c <= '\uFDFF' && char.IsLetter(c)) ||
                (c >= '\uFE70' && c <= '\uFEFC')) return Type.Right;
            return c == '\u200E' || char.IsLetter(c) ? Type.Left : Type.Neutral;
        }

        internal static bool IsDigit(char c) =>
            (c >= '0' && c <= '9') || (c >= '\u0660' && c <= '\u0669') || (c >= '\u06F0' && c <= '\u06F9');

        /// <summary>Direction of the first strong character; left to right when there is none.</summary>
        internal static bool IsRtlParagraph(string text, List<int> indices)
        {
            foreach (int i in indices)
            {
                Type t = TypeOf(text[i]);
                if (t == Type.Right) return true;
                if (t == Type.Left) return false;
            }
            return false;
        }

        /// <summary>Writes the level of every listed character. <paramref name="indices"/> excludes marks and tags.</summary>
        internal static void Resolve(string text, List<int> indices, bool rtl, byte[] levels)
        {
            int n = indices.Count;
            var types = new Type[n];
            for (int i = 0; i < n; i++) types[i] = TypeOf(text[indices[i]]);

            char At(int i) => text[indices[i]];
            Type paragraph = rtl ? Type.Right : Type.Left;

            // Rule 2: separators and attached symbols become part of the number.
            for (int i = 0; i < n; i++)
            {
                if (types[i] != Type.Neutral) continue;
                char c = At(i);
                bool before = i > 0 && types[i - 1] == Type.Number;
                bool after = i + 1 < n && IsDigit(At(i + 1));
                if (before && after && ".,:/-\u066B\u066C".IndexOf(c) >= 0 && IsDigit(At(i - 1))) types[i] = Type.Number;
                else if (before && "%\u066A\u2030+$\u20AC\u00A3\u00B0".IndexOf(c) >= 0) types[i] = Type.Number;
                else if (after && !before && "-+$\u20AC\u00A3#".IndexOf(c) >= 0 &&
                         (i == 0 || types[i - 1] == Type.Neutral)) types[i] = Type.Number;
            }

            // Rule 3.
            Type strong = paragraph;
            for (int i = 0; i < n; i++)
            {
                if (types[i] == Type.Left || types[i] == Type.Right) strong = types[i];
                else if (types[i] == Type.Number && strong == Type.Left) types[i] = Type.Left;
            }

            ResolveBrackets(text, indices, types, paragraph);

            // Rule 5. A number counts as right to left here, as in UAX #9.
            for (int i = 0; i < n; i++)
            {
                if (types[i] != Type.Neutral) continue;
                int end = i;
                while (end < n && types[end] == Type.Neutral) end++;
                Type left = i == 0 ? paragraph : Direction(types[i - 1]);
                Type right = end == n ? paragraph : Direction(types[end]);
                for (int k = i; k < end; k++) types[k] = left == right ? left : paragraph;
                i = end - 1;
            }

            for (int i = 0; i < n; i++)
                levels[indices[i]] = (byte)(types[i] == Type.Right ? 1 : types[i] == Type.Number || rtl ? 2 : 0);
        }

        static Type Direction(Type t) => t == Type.Number ? Type.Right : t;

        static void ResolveBrackets(string text, List<int> indices, Type[] types, Type paragraph)
        {
            for (int open = 0; open < types.Length; open++)
            {
                int kind = Opening.IndexOf(text[indices[open]]);
                if (kind < 0) continue;

                int close = -1, depth = 0;
                bool same = false, opposite = false;
                for (int i = open + 1; i < types.Length; i++)
                {
                    char c = text[indices[i]];
                    if (c == Opening[kind]) depth++;
                    else if (c == Closing[kind] && depth-- == 0) { close = i; break; }
                    if (types[i] == Type.Neutral) continue;
                    if (Direction(types[i]) == paragraph) same = true; else opposite = true;
                }
                if (close < 0 || (!same && !opposite)) continue;

                Type result = paragraph;
                if (!same)
                {
                    Type context = paragraph;
                    for (int i = open - 1; i >= 0; i--)
                        if (types[i] != Type.Neutral) { context = Direction(types[i]); break; }
                    result = context;
                }
                types[open] = types[close] = result;
            }
        }

        /// <summary>Fills <paramref name="order"/> with the visual (left to right) order of <paramref name="count"/> levels.</summary>
        internal static void Reorder(byte[] levels, int[] order, int count)
        {
            int highest = 0;
            for (int i = 0; i < count; i++)
            {
                order[i] = i;
                if (levels[i] > highest) highest = levels[i];
            }
            for (int level = highest; level > 0; level--)
                for (int i = 0; i < count; i++)
                {
                    if (levels[order[i]] < level) continue;
                    int end = i;
                    while (end < count && levels[order[end]] >= level) end++;
                    System.Array.Reverse(order, i, end - i);
                    i = end;
                }
        }
    }
}
