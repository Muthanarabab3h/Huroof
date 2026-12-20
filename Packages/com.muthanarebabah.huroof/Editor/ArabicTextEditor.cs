using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MuthanaRebabah.Huroof.Editor
{
    [CustomEditor(typeof(ArabicText))]
    sealed class ArabicTextEditor : UnityEditor.Editor
    {
        string report;
        MessageType reportType;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var arabic = (ArabicText)target;
            EditorGUILayout.LabelField("Shaped", FirstLine(Shape(arabic).ToVisual()));

            if (GUILayout.Button("Check Font")) report = CheckFont(arabic, out reportType);
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, reportType);
        }

        static ArabicLayout Shape(ArabicText arabic)
        {
            var layout = new ArabicLayout();
            layout.Process(arabic.Text.text, arabic.Digits, arabic.Text.richText, arabic.Text.parseCtrlCharacters);
            return layout;
        }

        static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int end = text.IndexOf('\n');
            return end < 0 ? text : text.Substring(0, end);
        }

        /// <summary>Lists the glyphs the font asset lacks for the current text and adds them when it is dynamic.</summary>
        internal static string CheckFont(ArabicText arabic, out MessageType type)
        {
            TMP_FontAsset font = arabic.Text.font;
            type = MessageType.Warning;
            if (font == null) return "The text has no font asset.";

            var missing = new StringBuilder();
            var seen = new HashSet<char>();
            foreach (char c in Shape(arabic).ToVisual() ?? "")
                if (!char.IsWhiteSpace(c) && !char.IsSurrogate(c) && seen.Add(c) && !font.HasCharacter(c, true))
                    missing.Append(c);

            type = MessageType.Info;
            if (missing.Length == 0) return $"{font.name} has every glyph this text needs.";

            string list = Describe(missing.ToString());
            if (font.atlasPopulationMode != AtlasPopulationMode.Static)
            {
                Undo.RecordObject(font, "Add Arabic Glyphs");
                font.TryAddCharacters(missing.ToString(), out string rejected);
                EditorUtility.SetDirty(font);
                if (string.IsNullOrEmpty(rejected)) return $"Added {missing.Length} glyph(s) to {font.name}: {list}";
                list = Describe(rejected);
            }
            type = MessageType.Warning;
            return $"{font.name} is missing: {list}\nUse a font with Arabic presentation forms, such as Noto Naskh Arabic.";
        }

        static string Describe(string characters)
        {
            var result = new StringBuilder();
            foreach (char c in characters)
            {
                if (result.Length > 0) result.Append(", ");
                result.Append($"U+{(int)c:X4}");
                if (c >= '\uFEF5' && c <= '\uFEFC') result.Append(" (lam-alef)");
                else if (ArabicShaper.IsMark(c)) result.Append(" (tashkeel)");
            }
            return result.ToString();
        }
    }
}
