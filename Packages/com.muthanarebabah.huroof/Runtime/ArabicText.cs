using System;
using TMPro;
using UnityEngine;

namespace MuthanaRebabah.Huroof
{
    /// <summary>
    /// Displays Arabic correctly on the TextMeshPro component beside it.
    /// The text property keeps exactly what was typed; only the rendered glyphs change.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("UI/Huroof/Arabic Text")]
    public sealed class ArabicText : MonoBehaviour, ITextPreprocessor
    {
        [SerializeField, Tooltip("Digits after a Latin word, such as \"Unity 6\", stay as typed.")]
        DigitStyle digits = DigitStyle.AsTyped;

        [SerializeField, Tooltip("Right to left paragraphs start at the right edge when the text is left aligned or justified.")]
        bool alignRtlParagraphs = true;

        readonly ArabicLayout layout = new ArabicLayout();
        TMP_Text text;
        string cachedInput;
        DigitStyle cachedDigits;
        bool cachedRichText, cachedEscapes;

        // Scratch buffers for one line, grown when needed.
        int[] clusterStart = new int[64];
        int[] order = new int[64];
        float[] advance = new float[64];
        byte[] levels = new byte[64];

        /// <summary>Raised after the glyphs are in their final place, before the mesh is uploaded.</summary>
        internal event Action<TMP_TextInfo> LaidOut;

        internal ArabicLayout Layout => layout;

        public TMP_Text Text => text != null ? text : text = GetComponent<TMP_Text>();

        public DigitStyle Digits
        {
            get => digits;
            set { if (digits != value) { digits = value; Refresh(); } }
        }

        public bool AlignRtlParagraphs
        {
            get => alignRtlParagraphs;
            set { if (alignRtlParagraphs != value) { alignRtlParagraphs = value; Refresh(); } }
        }

        void OnEnable()
        {
            // The lines are reordered here, so the TMP reversal has to stay off.
            if (Text.isRightToLeftText) Text.isRightToLeftText = false;
            Text.textPreprocessor = this;
            Text.OnPreRenderText += Arrange;
            Refresh();
        }

        void OnDisable()
        {
            if (text == null) return;
            text.OnPreRenderText -= Arrange;
            if (ReferenceEquals(text.textPreprocessor, this)) text.textPreprocessor = null;
            Refresh();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (isActiveAndEnabled) Refresh();
        }
#endif

        void Refresh()
        {
            Text.havePropertiesChanged = true;
            Text.SetAllDirty();
        }

        string ITextPreprocessor.PreprocessText(string input)
        {
            if (cachedInput == null || input != cachedInput || digits != cachedDigits ||
                Text.richText != cachedRichText || Text.parseCtrlCharacters != cachedEscapes)
            {
                cachedInput = input;
                cachedDigits = digits;
                cachedRichText = Text.richText;
                cachedEscapes = Text.parseCtrlCharacters;
                layout.Process(input, digits, cachedRichText, cachedEscapes);
            }
            return layout.Output;
        }

        /// <summary>Index in the typed text of a rendered TMP character, or -1.</summary>
        public int SourceIndex(int tmpCharacter) =>
            layout.SourceIndex(Text.textInfo.characterInfo[tmpCharacter].index);

        void Arrange(TMP_TextInfo info)
        {
            if (layout.HasRtl)
                for (int line = 0; line < info.lineCount; line++) ArrangeLine(info, ref info.lineInfo[line]);
            LaidOut?.Invoke(info);
        }

        void ArrangeLine(TMP_TextInfo info, ref TMP_LineInfo line)
        {
            TMP_CharacterInfo[] chars = info.characterInfo;
            int first = line.firstCharacterIndex;
            int last = line.lastVisibleCharacterIndex; // trailing spaces stay out of the way
            if (line.visibleCharacterCount == 0 || last < first) return;

            int capacity = last - first + 2;
            if (clusterStart.Length < capacity)
            {
                clusterStart = new int[capacity * 2];
                order = new int[capacity * 2];
                advance = new float[capacity * 2];
                levels = new byte[capacity * 2];
            }

            // A cluster is a letter with its tashkeel.
            int count = 0;
            for (int i = first; i <= last; i++)
            {
                if (i > first && ArabicShaper.IsMark(chars[i].character)) continue;
                clusterStart[count] = i;
                levels[count++] = layout.Level(chars[i].index);
            }
            clusterStart[count] = last + 1;

            float left = chars[first].origin;
            for (int k = 0; k < count - 1; k++)
                advance[k] = chars[clusterStart[k + 1]].origin - chars[clusterStart[k]].origin;
            float right = chars[clusterStart[count - 1]].xAdvance;
            for (int i = clusterStart[count - 1]; i <= last; i++) right = Mathf.Max(right, chars[i].xAdvance);
            advance[count - 1] = right - chars[clusterStart[count - 1]].origin;

            float pen = left + StartShift(ref line, layout.IsRtlParagraph(chars[first].index), left, right);
            Bidi.Reorder(levels, order, count);

            float min = float.MaxValue, max = float.MinValue;
            for (int v = 0; v < count; v++)
            {
                int k = order[v];
                MoveCluster(info, clusterStart[k], clusterStart[k + 1], pen);
                pen += advance[k];
                min = Mathf.Min(min, chars[clusterStart[k]].bottomLeft.x);
                max = Mathf.Max(max, chars[clusterStart[k]].topRight.x);
            }
            line.lineExtents.min.x = min;
            line.lineExtents.max.x = max;
        }

        // Left and justified mean "start of the line", which is the right edge for an RTL paragraph.
        float StartShift(ref TMP_LineInfo line, bool rtl, float left, float right)
        {
            if (!rtl || !alignRtlParagraphs) return 0;
            if (line.alignment != HorizontalAlignmentOptions.Left &&
                line.alignment != HorizontalAlignmentOptions.Justified) return 0;
            float boxLeft = Text.rectTransform.rect.xMin + Text.margin.x + line.marginLeft;
            float indent = left - boxLeft;
            return boxLeft + line.width - indent - right;
        }

        void MoveCluster(TMP_TextInfo info, int start, int end, float x)
        {
            TMP_CharacterInfo[] chars = info.characterInfo;
            float oldOrigin = chars[start].origin;
            float oldAdvance = chars[start].xAdvance;
            float delta = x - oldOrigin;
            Move(info, start, delta, 0);

            float top = chars[start].topLeft.y, bottom = chars[start].bottomLeft.y;
            float gap = (chars[start].ascender - chars[start].descender) * 0.02f;
            float stacked = float.NegativeInfinity; // middle of the previous mark above the letter
            for (int i = start + 1; i < end; i++)
            {
                bool below = IsBelow(chars[i].character);
                float dx = delta, dy = 0;

                // Marks without an anchor in the font (always the case on lam-alef) stay at the pen position:
                // center them on their part of the letter. Anchored marks only follow the letter.
                if (Mathf.Abs(chars[i].origin - oldAdvance) <= 0.001f)
                {
                    byte part = layout.LigaturePart(chars[i].index);
                    float anchor = part == 1 ? 0.75f : part == 2 ? 0.25f : 0.5f;
                    float target = Mathf.Lerp(chars[start].bottomLeft.x, chars[start].topRight.x, anchor);
                    dx = target - (chars[i].bottomLeft.x + chars[i].topRight.x) * 0.5f;
                    dy = below
                        ? Mathf.Min(0, bottom - gap - chars[i].topLeft.y)
                        : Mathf.Max(0, top + gap - chars[i].bottomLeft.y);
                }
                else if (!below && chars[i].bottomLeft.y < stacked)
                {
                    dy = top + gap - chars[i].bottomLeft.y;
                }

                Move(info, i, dx, dy);
                if (below)
                {
                    bottom = chars[i].bottomLeft.y;
                }
                else
                {
                    top = chars[i].topLeft.y;
                    stacked = (top + chars[i].bottomLeft.y) * 0.5f;
                }
            }
        }

        static bool IsBelow(char mark) =>
            mark == '\u064D' || mark == '\u0650' || mark == '\u0655' || mark == '\u0656' || mark == '\u065F';

        static void Move(TMP_TextInfo info, int index, float dx, float dy)
        {
            ref TMP_CharacterInfo c = ref info.characterInfo[index];
            var offset = new Vector3(dx, dy);
            c.origin += dx;
            c.xAdvance += dx;
            c.bottomLeft += offset;
            c.topLeft += offset;
            c.topRight += offset;
            c.bottomRight += offset;
            if (!c.isVisible) return;

            c.vertex_BL.position += offset;
            c.vertex_TL.position += offset;
            c.vertex_TR.position += offset;
            c.vertex_BR.position += offset;
            Vector3[] vertices = info.meshInfo[c.materialReferenceIndex].vertices;
            vertices[c.vertexIndex] = c.vertex_BL.position;
            vertices[c.vertexIndex + 1] = c.vertex_TL.position;
            vertices[c.vertexIndex + 2] = c.vertex_TR.position;
            vertices[c.vertexIndex + 3] = c.vertex_BR.position;
        }
    }
}
