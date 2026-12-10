using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.UI
{
    // Copies a two-layer text (front letters plus its TextBackLayer outline) to a new parent, so code
    // can make new labels that keep the game's look without a prefab for each.
    public static class TextCloner
    {
        public static TMP_Text Clone(TMP_Text front, Transform parent, string name)
        {
            TextBackLayer back = TextBackLayer.Find(front);
            TextBackLayer backCopy = null;
            if (back != null)
            {
                backCopy = Object.Instantiate(back, parent, false);
                backCopy.gameObject.name = name + " Back";
                backCopy.gameObject.SetActive(true);
            }

            TMP_Text copy = Object.Instantiate(front, parent, false);
            copy.gameObject.name = name;
            copy.gameObject.SetActive(true);
            if (backCopy != null)
            {
                backCopy.Front = copy;
            }

            return copy;
        }

        // The front text of a two-layer label under root: a text that is not itself an outline layer.
        public static TMP_Text FindFront(Transform root)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponent<TextBackLayer>() == null)
                {
                    return text;
                }
            }

            return null;
        }

        // Moves both layers of a label: the front's rect, which its back layer copies every frame.
        public static void Place(TMP_Text text, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = (RectTransform)text.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
