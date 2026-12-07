using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Level
{
    // The panel shown when a level ends: a banner with the title, the mascot, a line about the round,
    // and two buttons (the main action, and back to the menu). Win and lose differ only in sprites and
    // text, so every image is a field here and the art can be swapped in the inspector.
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

        [Header("Art")]
        [SerializeField] private Sprite _winBanner;
        [SerializeField] private Sprite _loseBanner;
        [SerializeField] private Sprite _winMascot;
        [SerializeField] private Sprite _loseMascot;

        [Header("Feel")]
        [SerializeField] private float _delaySeconds = 0.35f;
        [SerializeField] private float _fadeSeconds = 0.25f;
        [SerializeField] private float _popSeconds = 0.4f;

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

        public void Show(bool won, string title, string message, string primaryLabel, Action onPrimary, Action onMenu)
        {
            _onPrimary = onPrimary;
            _onMenu = onMenu;

            _banner.sprite = won ? _winBanner : _loseBanner;
            _mascot.sprite = won ? _winMascot : _loseMascot;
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

            DOTween.Sequence()
                .AppendInterval(_delaySeconds)
                .Append(_group.DOFade(1f, _fadeSeconds))
                .Join(_card.DOScale(1f, _popSeconds).SetEase(Ease.OutBack))
                .OnComplete(() => _group.interactable = true)
                .SetLink(gameObject);
        }
    }
}
