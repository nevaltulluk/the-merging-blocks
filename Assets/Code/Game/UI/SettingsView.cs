using DG.Tweening;
using MergingBlocks.Services.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.UI
{
    // The settings panel: sound and haptics toggles, saved as soon as they change. One prefab
    // (Prefabs/UI/SettingsPanel) is used in the menu and in a level; each scene wires its own open
    // button. The art is placeholder: every image is a plain field, so it can be swapped in the prefab.
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _card;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _dimButton;

        [SerializeField] private Button _soundToggle;
        [SerializeField] private Image _soundBackground;
        [SerializeField] private TMP_Text _soundState;
        [SerializeField] private Button _hapticsToggle;
        [SerializeField] private Image _hapticsBackground;
        [SerializeField] private TMP_Text _hapticsState;
        [SerializeField] private TMP_Text _version;

        [Header("Look")]
        [SerializeField] private Color _onColor = new Color(0.38f, 0.82f, 0.16f);
        [SerializeField] private Color _offColor = new Color(0.62f, 0.6f, 0.58f);
        // The On/Off label's look for each toggle colour, so its outline matches the toggle.
        [SerializeField] private TextStyle _onStyle;
        [SerializeField] private TextStyle _offStyle;
        [SerializeField] private float _openSeconds = 0.3f;

        private IUserDataStore _store;

        public bool IsOpen => _group.gameObject.activeSelf;

        // The dim and card, for other popups (the shop) to clone so they share the look.
        public GameObject PanelTemplate => _group.gameObject;

        [Inject]
        public void Construct(IUserDataStore store) => _store = store;

        private void Awake()
        {
            _group.gameObject.SetActive(false);
            if (_openButton != null)
            {
                _openButton.onClick.AddListener(Open);
            }

            _closeButton.onClick.AddListener(Close);
            _dimButton.onClick.AddListener(Close);
            _soundToggle.onClick.AddListener(ToggleSound);
            _hapticsToggle.onClick.AddListener(ToggleHaptics);
            _version.text = $"Version {Application.version}";
        }

        private void OnDestroy()
        {
            if (_openButton != null)
            {
                _openButton.onClick.RemoveListener(Open);
            }

            _closeButton.onClick.RemoveAllListeners();
            _dimButton.onClick.RemoveAllListeners();
            _soundToggle.onClick.RemoveAllListeners();
            _hapticsToggle.onClick.RemoveAllListeners();
        }

        public void Open()
        {
            Refresh();
            _group.gameObject.SetActive(true);
            _group.DOKill();
            _card.DOKill();
            _group.alpha = 0f;
            _card.localScale = Vector3.one * 0.85f;
            _group.DOFade(1f, _openSeconds * 0.6f).SetLink(gameObject);
            _card.DOScale(1f, _openSeconds).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        public void Close()
        {
            _group.DOKill();
            _card.DOKill();
            _group.gameObject.SetActive(false);
        }

        private void ToggleSound()
        {
            _store.SetSoundOn(!_store.SoundOn);
            Refresh();
        }

        private void ToggleHaptics()
        {
            _store.SetHapticsOn(!_store.HapticsOn);
            Refresh();
        }

        private void Refresh()
        {
            Show(_soundBackground, _soundState, _store.SoundOn);
            Show(_hapticsBackground, _hapticsState, _store.HapticsOn);
        }

        private void Show(Image background, TMP_Text state, bool on)
        {
            background.color = on ? _onColor : _offColor;
            state.text = on ? "On" : "Off";
            (on ? _onStyle : _offStyle).ApplyTo(state);
        }
    }
}
