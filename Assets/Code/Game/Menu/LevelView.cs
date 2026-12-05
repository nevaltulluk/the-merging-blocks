using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Menu
{
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _numberText;
        [SerializeField] private Image _background;
        [SerializeField] private Color _currentColor = Color.white;
        [SerializeField] private Color _upcomingColor = new(1f, 1f, 1f, 0.6f);

        public void Show(int number, bool isCurrent)
        {
            _numberText.text = number.ToString();
            _background.color = isCurrent ? _currentColor : _upcomingColor;
        }
    }
}
