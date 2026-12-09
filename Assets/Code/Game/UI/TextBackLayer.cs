using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.UI
{
    // The thick outline behind a text: a second TextMeshPro drawn just before the front one (its previous
    // sibling), using a material whose face is dilated in the outline colour. It copies the front text's
    // words, size, layout and visibility every frame, so code only ever talks to the front text.
    // Created by Window > Merging Blocks > Apply Game Font.
    [ExecuteAlways]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TextBackLayer : MonoBehaviour
    {
        [SerializeField] private TMP_Text _front;

        private TMP_Text _back;
        private RectTransform _backRect;

        public TMP_Text Front
        {
            get => _front;
            set => _front = value;
        }

        // The back layer drawn behind a text: a sibling that names it as its front.
        public static TextBackLayer Find(TMP_Text front)
        {
            Transform parent = front.transform.parent;
            if (parent == null)
            {
                return null;
            }

            foreach (Transform sibling in parent)
            {
                TextBackLayer layer = sibling.GetComponent<TextBackLayer>();
                if (layer != null && layer._front == front)
                {
                    return layer;
                }
            }

            return null;
        }

        private void OnEnable()
        {
            _back = GetComponent<TMP_Text>();
            _backRect = (RectTransform)transform;
            _back.raycastTarget = false;
            Sync();
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (_back == null)
            {
                return;
            }

            bool show = _front != null && _front.isActiveAndEnabled;
            if (_back.enabled != show)
            {
                _back.enabled = show;
            }

            if (!show)
            {
                return;
            }

            if (_back.text != _front.text)
            {
                _back.text = _front.text;
            }

            // An auto-sized front text keeps its fitted size in fontSize, so the back copies that size.
            if (_back.enableAutoSizing)
            {
                _back.enableAutoSizing = false;
            }

            if (!Mathf.Approximately(_back.fontSize, _front.fontSize))
            {
                _back.fontSize = _front.fontSize;
            }

            if (_back.alignment != _front.alignment)
            {
                _back.alignment = _front.alignment;
            }

            if (_back.textWrappingMode != _front.textWrappingMode)
            {
                _back.textWrappingMode = _front.textWrappingMode;
            }

            if (_back.fontStyle != _front.fontStyle)
            {
                _back.fontStyle = _front.fontStyle;
            }

            if (_back.characterSpacing != _front.characterSpacing)
            {
                _back.characterSpacing = _front.characterSpacing;
            }

            if (_back.lineSpacing != _front.lineSpacing)
            {
                _back.lineSpacing = _front.lineSpacing;
            }

            Color tint = new Color(1f, 1f, 1f, _front.color.a);
            if (_back.color != tint)
            {
                _back.color = tint;
            }

            CopyRect((RectTransform)_front.transform);
        }

        private void CopyRect(RectTransform front)
        {
            if (_backRect.anchorMin != front.anchorMin) _backRect.anchorMin = front.anchorMin;
            if (_backRect.anchorMax != front.anchorMax) _backRect.anchorMax = front.anchorMax;
            if (_backRect.pivot != front.pivot) _backRect.pivot = front.pivot;
            if (_backRect.anchoredPosition != front.anchoredPosition) _backRect.anchoredPosition = front.anchoredPosition;
            if (_backRect.sizeDelta != front.sizeDelta) _backRect.sizeDelta = front.sizeDelta;
            if (_backRect.localScale != front.localScale) _backRect.localScale = front.localScale;
            if (_backRect.localRotation != front.localRotation) _backRect.localRotation = front.localRotation;
        }
    }
}
