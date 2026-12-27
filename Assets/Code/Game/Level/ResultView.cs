using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Level
{
    // The panel shown when a level ends: a banner with the title, the mascot, a line about the round,
    // and two buttons (the main action, and back to the menu). All the art can be swapped in the inspector.
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _card;
        [SerializeField] private Image _banner;
        [SerializeField] private Image _mascot;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _primaryButton;
        [SerializeField] private TMP_Text _primaryLabel;
        [SerializeField] private Button _menuButton;

        // Optional: the line naming the powerups a first win earned. Without it the reward is added to
        // the message instead.
        [SerializeField] private TMP_Text _reward;

        [Header("Art")]
        [SerializeField] private Sprite _winBanner;
        [SerializeField] private Sprite _loseBanner;
        [SerializeField] private Sprite _winMascot;
        [SerializeField] private Sprite _loseMascot;

        [Header("Feel")]
        [SerializeField] private float _delaySeconds = 0.35f;
        [SerializeField] private float _fadeSeconds = 0.25f;
        [SerializeField] private float _popSeconds = 0.4f;
        [SerializeField] private float _rewardPopSeconds = 0.35f;

        private Action _onPrimary;
        private Action _onMenu;

        public bool IsShown => gameObject.activeSelf;

        private void Awake()
        {
            _primaryButton.onClick.AddListener(() => _onPrimary?.Invoke());
            _menuButton.onClick.AddListener(() => _onMenu?.Invoke());
        }

        private void OnDestroy()
        {
            _primaryButton.onClick.RemoveAllListeners();
            _menuButton.onClick.RemoveAllListeners();
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetReward(TMP_Text reward) => _reward = reward;

        // `reward` names what the player earned ("+1 Hint"), or is empty for none.
        public void Show(bool won, string title, string message, string primaryLabel, Action onPrimary, Action onMenu,
            string reward = null)
        {
            bool hasReward = !string.IsNullOrEmpty(reward);
            if (hasReward && _reward == null)
            {
                message = $"{message}\n{reward}";
            }

            if (_reward != null)
            {
                _reward.text = hasReward ? reward : string.Empty;
                _reward.gameObject.SetActive(hasReward);
                _reward.transform.DOKill();
                _reward.transform.localScale = Vector3.zero;
            }

            _onPrimary = onPrimary;
            _onMenu = onMenu;

            _banner.sprite = won ? _winBanner : _loseBanner;
            _mascot.sprite = won ? _winMascot : _loseMascot;
            // The banner is narrow: a longer title shrinks to fit rather than spilling off it.
            if (!_title.enableAutoSizing)
            {
                _title.fontSizeMax = _title.fontSize;
                _title.fontSizeMin = Mathf.Min(40f, _title.fontSize);
                _title.enableAutoSizing = true;
                _title.textWrappingMode = TextWrappingModes.NoWrap;
            }

            _title.text = title;
            _message.text = message;
            _primaryLabel.text = primaryLabel;

            gameObject.SetActive(true);
            _group.DOKill();
            _card.DOKill();

            // Buttons wait for the pop to finish, so a stray tap from the last move cannot hit them.
            _group.interactable = false;
            _group.alpha = 0f;
            _card.localScale = Vector3.one * 0.6f;

            Sequence show = DOTween.Sequence()
                .AppendInterval(_delaySeconds)
                .Append(_group.DOFade(1f, _fadeSeconds))
                .Join(_card.DOScale(1f, _popSeconds).SetEase(Ease.OutBack));

            if (won)
            {
                // Fire as the card overshoots, without extending the wait for the buttons.
                show.InsertCallback(_delaySeconds + _popSeconds * 0.45f,
                    () => WinConfetti.Burst(_card, _mascot.rectTransform));
            }

            // The reward pops in on its own beat, after the card has landed.
            if (_reward != null && hasReward)
            {
                show.Append(_reward.transform.DOScale(1f, _rewardPopSeconds).SetEase(Ease.OutBack));
            }

            show.OnComplete(() => _group.interactable = true).SetLink(gameObject);
        }
    }
}
