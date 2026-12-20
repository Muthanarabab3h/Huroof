using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MuthanaRebabah.Huroof
{
    [Flags]
    public enum RevealEffects
    {
        None = 0,
        FadeIn = 1,
        Rise = 2,
        Wave = 4,
        Shake = 8
    }

    /// <summary>
    /// Reveals the text in reading order: top line first, Arabic from the right, Latin words and numbers from the left.
    /// Letters appear already joined and tashkeel appears with its letter.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(ArabicText))]
    [AddComponentMenu("UI/Huroof/Arabic Typewriter")]
    public sealed class ArabicTypewriter : MonoBehaviour
    {
        const string PauseMarks = "\u060C.\u061F!:?";

        [Min(0.1f)] public float charactersPerSecond = 25f;

        [Min(0f), Tooltip("Extra seconds after \u060C . \u061F ! : when a space or the end of the text follows.")]
        public float punctuationPause = 0.25f;

        [Min(0f), Tooltip("Extra seconds after a typed line break.")]
        public float lineEndPause = 0.35f;

        public RevealEffects effects = RevealEffects.FadeIn;

        [Min(0.01f), Tooltip("Seconds each letter takes to settle.")]
        public float effectDuration = 0.25f;

        [Min(0f), Tooltip("Movement of rise, wave and shake, relative to the letter size.")]
        public float effectStrength = 0.35f;

        [Tooltip("The revealed letter and its index in the typed text. Not raised for spaces and tashkeel.")]
        public UnityEvent<char, int> OnCharacter = new UnityEvent<char, int>();

        [Tooltip("Index of the word that starts to appear.")]
        public UnityEvent<int> OnWord = new UnityEvent<int>();

        public UnityEvent OnFinished = new UnityEvent();

        ArabicText arabic;
        float[] revealedAt = new float[128]; // clock time per TMP character
        int next;                            // first TMP character that is still hidden
        int word;
        bool insideWord;
        float clock;
        float nextAt;
        bool animating;

        /// <summary>True while letters are still being revealed.</summary>
        public bool IsPlaying { get; private set; }

        TMP_Text Text => arabic.Text;

        void Awake() => arabic = GetComponent<ArabicText>();

        void OnEnable() => arabic.LaidOut += Draw;

        void OnDisable()
        {
            arabic.LaidOut -= Draw;
            if (!animating) return;
            IsPlaying = animating = false;
            Text.havePropertiesChanged = true;
            Text.SetAllDirty();
        }

        public void Play(string text)
        {
            if (arabic == null) arabic = GetComponent<ArabicText>();
            Text.text = text;
            Play();
        }

        public void Play()
        {
            if (!isActiveAndEnabled) return;
            next = word = 0;
            clock = nextAt = 0;
            insideWord = false;
            IsPlaying = animating = true; // set first, so the rebuilt mesh is hidden from its first frame
            Text.ForceMeshUpdate();
        }

        /// <summary>Shows the whole text now.</summary>
        public void Skip()
        {
            if (!IsPlaying) return;
            next = Text.textInfo.characterCount;
            IsPlaying = false;
            Settle();
            OnFinished.Invoke();
        }

        void Update()
        {
            if (!animating) return;
            clock += Time.deltaTime;
            if (IsPlaying) Advance();
            if (!animating) return; // a listener may have skipped or restarted

            TMP_TextInfo info = Text.textInfo;
            if (!IsPlaying && (next == 0 || clock - revealedAt[Mathf.Min(next, revealedAt.Length) - 1] >= effectDuration))
            {
                Settle();
                return;
            }
            Draw(info);
            Text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        void Advance()
        {
            TMP_TextInfo info = Text.textInfo;
            if (revealedAt.Length < info.characterCount) Array.Resize(ref revealedAt, info.characterCount * 2);

            while (IsPlaying && next < info.characterCount && clock >= nextAt)
            {
                // Letters arrive in logical order, so the next TMP character is always the next one to read.
                int index = next++;
                revealedAt[index] = nextAt;
                while (next < info.characterCount && ArabicShaper.IsMark(info.characterInfo[next].character))
                    revealedAt[next++] = nextAt;

                char c = info.characterInfo[index].character;
                nextAt += 1f / Mathf.Max(0.1f, charactersPerSecond);
                if (c == '\n') nextAt += lineEndPause;
                else if (PauseMarks.IndexOf(c) >= 0 &&
                         (next >= info.characterCount || char.IsWhiteSpace(info.characterInfo[next].character)))
                    nextAt += punctuationPause;

                Notify(c, info.characterInfo[index].index);
            }

            if (!IsPlaying || next < Text.textInfo.characterCount) return;
            IsPlaying = false;
            OnFinished.Invoke();
        }

        void Notify(char c, int outputIndex)
        {
            if (char.IsWhiteSpace(c) || c == '\u200B')
            {
                insideWord = false;
                return;
            }
            if (!insideWord)
            {
                insideWord = true;
                OnWord.Invoke(word++);
            }
            int source = arabic.Layout.SourceIndex(outputIndex);
            string typed = Text.text;
            OnCharacter.Invoke(source >= 0 && source < typed.Length ? typed[source] : c, source);
        }

        void Settle()
        {
            animating = false;
            Text.ForceMeshUpdate(); // restores underlines and the untouched vertices
        }

        void Draw(TMP_TextInfo info)
        {
            if (!animating) return;

            // Everything starts hidden, including underline and strikethrough geometry.
            for (int m = 0; m < info.materialCount; m++)
            {
                Color32[] colors = info.meshInfo[m].colors32;
                if (colors == null) continue;
                for (int i = 0; i < colors.Length; i++) colors[i].a = 0;
            }

            int count = Mathf.Min(next, Mathf.Min(info.characterCount, revealedAt.Length));
            for (int i = 0; i < count; i++)
            {
                ref TMP_CharacterInfo c = ref info.characterInfo[i];
                if (!c.isVisible) continue;

                float t = Mathf.Clamp01((clock - revealedAt[i]) / effectDuration);
                Vector3 offset = Offset(t, revealedAt[i], c.ascender - c.descender);
                float alpha = (effects & RevealEffects.FadeIn) != 0 ? t : 1f;

                int v = c.vertexIndex;
                Vector3[] vertices = info.meshInfo[c.materialReferenceIndex].vertices;
                Color32[] colors = info.meshInfo[c.materialReferenceIndex].colors32;
                vertices[v] = c.vertex_BL.position + offset;
                vertices[v + 1] = c.vertex_TL.position + offset;
                vertices[v + 2] = c.vertex_TR.position + offset;
                vertices[v + 3] = c.vertex_BR.position + offset;
                colors[v] = Fade(c.vertex_BL.color, alpha);
                colors[v + 1] = Fade(c.vertex_TL.color, alpha);
                colors[v + 2] = Fade(c.vertex_TR.color, alpha);
                colors[v + 3] = Fade(c.vertex_BR.color, alpha);
            }
        }

        // The reveal time is the seed, so a letter and its tashkeel always move together.
        Vector3 Offset(float t, float seed, float size)
        {
            float rest = 1f - t;
            if (rest <= 0f || effects <= RevealEffects.FadeIn) return Vector3.zero;
            float amount = size * effectStrength * rest;
            var offset = Vector3.zero;
            if ((effects & RevealEffects.Rise) != 0) offset.y -= amount * rest;
            if ((effects & RevealEffects.Wave) != 0) offset.y += Mathf.Sin(t * Mathf.PI * 3f) * amount;
            if ((effects & RevealEffects.Shake) != 0)
            {
                offset.x += (Mathf.PerlinNoise(clock * 30f, seed * 10f) - 0.5f) * amount;
                offset.y += (Mathf.PerlinNoise(seed * 10f, clock * 30f) - 0.5f) * amount;
            }
            return offset;
        }

        static Color32 Fade(Color32 color, float alpha)
        {
            color.a = (byte)(color.a * alpha);
            return color;
        }
    }
}
