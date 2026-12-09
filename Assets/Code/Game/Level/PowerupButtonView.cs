using System;
using DG.Tweening;
using MergingBlocks.Services.Powerups;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Level
{
    // One powerup button over the board: how many the player holds, and a faded look when there are
    // none. On a round icon button the count sits in a small badge on the icon's corner (hidden at 0);
    // without a badge the label reads "Hint ×2". The bar decides what a tap does.
    public sealed class PowerupButtonView : MonoBehaviour
    {
        [SerializeField] private Powerup _powerup;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private GameObject _badge;
        [SerializeField] private float _disabledAlpha = 0.45f;

        private Action<PowerupButtonView> _onClick;
        private int _shownCount = -1;

        public Powerup Powerup => _powerup;

        public void Init(Powerup powerup, Button button, TMP_Text label, CanvasGroup group)
        {
            _powerup = powerup;
            _button = button;
            _label = label;
            _group = group;
        }

        // The badge holding the count label, set up by Window > Merging Blocks > Add Powerup Buttons.
        public void SetBadge(GameObject badge, TMP_Text label)
        {
            _badge = badge;
            _label = label;
        }

        public void Bind(Action<PowerupButtonView> onClick)
        {
            _onClick = onClick;
            _button.onClick.AddListener(Click);
        }

        private void OnDestroy() => _button.onClick.RemoveListener(Click);

        private void Click() => _onClick?.Invoke(this);

        public void Show(int count)
        {
            if (count == _shownCount)
            {
                return;
            }

            bool gained = _shownCount >= 0 && count > _shownCount;
            _shownCount = count;

            if (_badge != null)
            {
                _label.text = count.ToString();
                _badge.SetActive(count > 0);
            }
            else
            {
                _label.text = $"{PowerupRewards.DisplayName(_powerup)} ×{count}";
            }

            // Only an empty button fades. While a move plays the button stays lit and a tap just shakes
            // it, so the buttons do not flicker with every move.
            _button.interactable = count > 0;
            _group.alpha = count > 0 ? 1f : _disabledAlpha;

            if (gained)
            {
                Punch();
            }
        }

        // A bounce for "used" or "got one".
        public void Punch()
        {
            transform.DOComplete();
            transform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6, 0.6f).SetLink(gameObject);
        }

        // A shake for "nothing to do right now".
        public void Refuse()
        {
            transform.DOComplete();
            transform.DOShakePosition(0.3f, new Vector3(12f, 0f, 0f), 20, 0f).SetLink(gameObject);
        }
    }
}
