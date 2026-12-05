using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.UI
{
    // The track and fill sprites share one canvas size and layout, so the fill sits exactly over the
    // track and a horizontal Filled image reveals it left to right without needing 9-slice borders.
    public sealed class LoadingBarView : MonoBehaviour
    {
        [SerializeField] private Image _fill;

        private void Awake() => SetProgress(0f);

        public void SetProgress(float normalized)
        {
            if (_fill != null)
            {
                _fill.fillAmount = Mathf.Clamp01(normalized);
            }
        }
    }
}
