using DG.Tweening;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Menu
{
    // Play the level the player is on, and open the (mock) shop. The shop button and the gold counter
    // in the top-right corner are made at runtime from the play button and its label, so they keep the
    // game's look without scene changes.
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playLabel;

        [Header("Shop")]
        [SerializeField] private float _shopButtonScale = 0.55f;
        [SerializeField] private Vector2 _shopButtonPosition = new Vector2(-190f, -130f);
        [SerializeField] private Vector2 _goldPosition = new Vector2(-190f, -250f);

        private static readonly Color GoldColor = new Color32(0xFC, 0xDE, 0x26, 0xFF);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private SceneLoader _scenes;
        private IUserDataStore _progress;
        private Button _shopButton;
        private TMP_Text _gold;
        private ShopView _shop;

        [Inject]
        public void Construct(SceneLoader scenes, IUserDataStore progress)
        {
            _scenes = scenes;
            _progress = progress;
        }

        private void Start()
        {
            _playLabel.text = $"Level {_progress.CurrentLevel}";
            CreateShop();
            _playButton.onClick.AddListener(OnPlayClicked);
        }

        private void OnDestroy()
        {
            _playButton.onClick.RemoveListener(OnPlayClicked);
            if (_shopButton != null)
            {
                _shopButton.onClick.RemoveListener(OpenShop);
            }

            _progress.GoldChanged -= RefreshGold;
        }

        private void CreateShop()
        {
            SettingsView settings = FindAnyObjectByType<SettingsView>(FindObjectsInactive.Include);
            Transform canvas = _playButton.GetComponentInParent<Canvas>().rootCanvas.transform;
            if (settings != null)
            {
                _shop = ShopView.Create(settings.PanelTemplate, canvas, _progress);
            }

            if (_shop == null)
            {
                return;
            }

            // A smaller copy of the play button, in the corner.
            Button shopButton = Instantiate(_playButton, _playButton.transform.parent, false);
            shopButton.name = "ShopButton";
            RectTransform rect = (RectTransform)shopButton.transform;
            rect.anchorMin = TopRight;
            rect.anchorMax = TopRight;
            rect.anchoredPosition = _shopButtonPosition;
            rect.localScale = Vector3.one * _shopButtonScale;
            TMP_Text label = TextCloner.FindFront(rect);
            if (label != null)
            {
                label.text = "Shop";
            }

            _shopButton = shopButton;
            _shopButton.onClick.AddListener(OpenShop);

            _gold = TextCloner.Clone(_playLabel, _playButton.transform.parent, "Gold");
            TextCloner.Place(_gold, TopRight, _goldPosition, new Vector2(380f, 90f));
            _gold.enableAutoSizing = false;
            _gold.fontSize = 52f;
            _gold.color = GoldColor;
            _gold.alignment = TextAlignmentOptions.Center;
            _gold.raycastTarget = false;
            RefreshGold();
            _progress.GoldChanged += RefreshGold;
        }

        private void OpenShop()
        {
            _shopButton.transform.DOKill(true);
            _shopButton.transform.DOPunchScale(Vector3.one * 0.08f, 0.18f, 8, 0.6f).SetLink(gameObject);
            _shop.Open();
        }

        private void RefreshGold() => _gold.text = $"{_progress.Gold} Gold";

        private void OnPlayClicked()
        {
            _playButton.interactable = false;

            // A quick punch so the press registers before the scene swaps.
            _playButton.transform
                .DOPunchScale(Vector3.one * 0.12f, 0.18f, 8, 0.6f)
                .SetLink(gameObject)
                .OnComplete(_scenes.LoadCurrentLevel);
        }
    }
}
