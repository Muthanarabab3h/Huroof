using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MuthanaRebabah.Huroof.Demo
{
    /// <summary>Plays the dialogue lines with the typewriter and switches the digit style.</summary>
    public class HuroofDemo : MonoBehaviour
    {
        [TextArea] public string[] lines;
        public ArabicTypewriter typewriter;
        public ArabicText nextLabel;
        public Button nextButton;
        public Toggle digitsToggle;
        public ArabicText[] digitTexts;

        int line = -1;

        void Awake()
        {
            if (EventSystem.current == null)
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            }
            nextButton.onClick.AddListener(Next);
            digitsToggle.onValueChanged.AddListener(SetArabicIndicDigits);
            typewriter.OnFinished.AddListener(() => nextLabel.Text.text = "التالي");
        }

        void Start() => Next();

        public void Next()
        {
            if (typewriter.IsPlaying)
            {
                typewriter.Skip();
                return;
            }
            line = (line + 1) % lines.Length;
            nextLabel.Text.text = "تخطٍّ";
            typewriter.Play(lines[line]);
        }

        public void SetArabicIndicDigits(bool on)
        {
            foreach (ArabicText text in digitTexts) text.Digits = on ? DigitStyle.ArabicIndic : DigitStyle.AsTyped;
        }
    }
}
