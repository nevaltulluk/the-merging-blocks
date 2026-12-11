using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Level
{
    // One chip in the level's targets bar: a jelly square, an optional ice sheet over it, and the count
    // on top. Laid out in Prefabs/UI/TargetsBar; LevelScreenView tints it and sets the count.
    public sealed class TargetChipView : MonoBehaviour
    {
        [SerializeField] private Image _image;
        [Tooltip("Shown only on the ice target's chip.")]
        [SerializeField] private Image _overlay;
        [SerializeField] private TMP_Text _count;

        public RectTransform Rect => (RectTransform)transform;
        public Image Image => _image;
        public Image Overlay => _overlay;
        public TMP_Text Count => _count;
    }
}
