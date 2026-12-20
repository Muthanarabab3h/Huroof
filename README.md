# Huroof

Arabic for any existing TextMeshPro text in Unity, plus a typewriter that reveals Arabic in reading order.

[![Demo scene: a 3D Arabic sign, a wrapped paragraph and a dialogue box with a mixed Arabic and English line](docs/demo.png)](docs/typewriter.mp4)

Videos: [typewriter](docs/typewriter.mp4) · [mixed text and digits](docs/mixed-text.mp4) · [3D world-space sign](docs/world-space.mp4)

## Why

- Unity's own right-to-left support (Advanced Text Generator) is for UI Toolkit. TextMeshPro does not get it.
- Most fixes replace your text component or reverse the string. Huroof does neither: you add one component beside the `TMP_Text` you already have, and `.text` stays exactly what you typed. Localization, dialogue systems and scripts keep working.
- Because the string is never reversed, the typewriter can reveal it the way people read it.

## What it does

- Joined letters, the four lam-alef forms, tashkeel, tatweel, and the letters پ چ گ ژ ک ی.
- Mixed lines: Latin words and numbers such as `2.5`, `10:30`, `50%` and `1/2` stay whole, and brackets face the right way.
- Long paragraphs wrap from the top line down, and every paragraph has its own direction.
- Rich text tags keep working around the same letters.
- Western or Arabic-Indic digits, or as typed.
- TextMeshProUGUI and TextMeshPro (3D).

## Install

In Unity, open **Window > Package Manager**, choose **+ > Install package from git URL** and paste:

```
https://github.com/Muthanarabab3h/Huroof.git?path=/Packages/com.muthanarebabah.huroof
```

Requires Unity 6. Built and tested with Unity 6000.3.1f1.

## Quick start

1. Give your TextMeshPro text a font asset made from an Arabic font. The **Demo** sample includes Noto Naskh Arabic.
2. Select your text objects, or a whole canvas, and choose **Tools > Huroof > Add Arabic Text To Selection**.
3. Type Arabic as usual. If squares appear, press **Check Font** on the Arabic Text component.

The sample needs **Window > TextMeshPro > Import TMP Essential Resources**.

## Typewriter

Add **Arabic Typewriter** to the same object.

```csharp
using MuthanaRebabah.Huroof;

typewriter.charactersPerSecond = 20f;
typewriter.effects = RevealEffects.FadeIn | RevealEffects.Rise;
typewriter.OnCharacter.AddListener((letter, index) => voice.Play());
typewriter.OnFinished.AddListener(ShowNextButton);
typewriter.Play("مرحباً بك في Unity 6!");
```

| Member | Use |
|---|---|
| `Play(string)`, `Play()` | Reveal a new text, or the current one again |
| `Skip()` | Show everything now |
| `IsPlaying` | True while letters are still appearing |
| `charactersPerSecond` | Speed |
| `punctuationPause`, `lineEndPause` | Extra seconds after `، . ؟ ! :` and after a typed line break |
| `effects`, `effectDuration`, `effectStrength` | `FadeIn`, `Rise`, `Wave`, `Shake`, alone or combined |
| `OnCharacter(char, int)` | The letter and its index in the typed text; not raised for spaces and tashkeel |
| `OnWord(int)`, `OnFinished` | Start of each word, end of the text |

The reveal allocates no memory per frame.

## Limits

- Input fields are not supported.
- Bidi is a simplified version of the Unicode algorithm, without explicit direction controls.
- Underline, strikethrough and highlight are drawn by TextMeshPro before the line is reordered, so they can sit under the wrong letters.
- The font needs Arabic presentation forms. Noto Naskh Arabic has them; some newer fonts do not.
- Letter spacing, and justified text with Wrap Mix above 0, open gaps between joined letters.
- `SetText` with number arguments or a char array skips TextMeshPro's preprocessor. Use `.text` or `SetText(string)`.

## License

[MIT](LICENSE). Made by Muthana Rebabah.

The demo font, Noto Naskh Arabic, is copyright The Noto Project Authors and licensed under the [SIL Open Font License 1.1](Packages/com.muthanarebabah.huroof/Samples~/Demo/Fonts/OFL.txt).
