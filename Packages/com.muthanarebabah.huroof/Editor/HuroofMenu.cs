using TMPro;
using UnityEditor;
using UnityEngine;

namespace MuthanaRebabah.Huroof.Editor
{
    static class HuroofMenu
    {
        const string AddPath = "Tools/Huroof/Add Arabic Text To Selection";

        [MenuItem(AddPath)]
        static void Add()
        {
            int added = 0;
            foreach (GameObject root in Selection.gameObjects)
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.GetComponent<ArabicText>() != null) continue;
                    Undo.AddComponent<ArabicText>(text.gameObject);
                    added++;
                }
            Undo.SetCurrentGroupName("Add Arabic Text");
            Debug.Log($"Huroof: added Arabic Text to {added} object(s).");
        }

        [MenuItem(AddPath, true)]
        static bool CanAdd() => Selection.gameObjects.Length > 0;
    }
}
