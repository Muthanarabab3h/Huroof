# Notes

## The gap (checked on Unity 6000.3.1f1, com.unity.ugui 2.0.0)

- `TMP_Text.textPreprocessor` and `ITextPreprocessor.PreprocessText(string)` exist. TMP calls the preprocessor each time it parses `.text`.
- The built-in right-to-left support, Advanced Text Generator, is documented for UI Toolkit: USS `-unity-text-generator`, `VisualElement.languageDirection` and the UI Toolkit project settings. TMP has only `isRightToLeftText`, which reverses the layout direction without shaping or bidi.
  Source: https://docs.unity3d.com/6/Documentation/Manual/UIE-advanced-text-generator.html

## maxVisibleCharacters

Text: `مرحبا بالعالم 10:30`, already shaped, in three TextMeshProUGUI objects without Huroof.

| Setup | Full text | Partly revealed with maxVisibleCharacters |
|---|---|---|
| Pre-reversed string | Correct | 8 visible: only `لم 10:30`, the end of the sentence. Wrong end first. |
| `isRightToLeftText`, logical string | Arabic correct, time shown as `03:01` | 17 visible: Arabic appears in the right order, the time appears as `01:` |
| Raw string | Letters separate and left to right | Not tested |

So the reversed string reveals from the wrong end. `isRightToLeftText` reveals Arabic in the right order but breaks numbers and Latin words; reversing those first fixes the look and then reveals them from their last character.

## How Huroof works

1. The preprocessor shapes the letters, mirrors brackets and converts digits. It keeps logical order, so TMP wraps lines correctly, and records a bidi level and the typed index of every character.
2. In `OnPreRenderText` each line is reordered by moving its glyph quads. Alignment, wrapping and tags are already resolved at that point.
3. TMP character order is therefore reading order. The typewriter walks it and sets vertex alpha.

The shaping table comes from the Unicode Character Database (Arabic Presentation Forms-A and B).

## Measured

In Play Mode, 200 typewriter updates with all effects on and 100 cached preprocessor calls recorded 0 `GC.Alloc` samples on the main thread. Event listeners you add are not included.
