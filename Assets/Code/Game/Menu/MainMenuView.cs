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
    // use dedicated artwork in the header, separate from Play and Settings.
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playLabel;

        [Header("Shop")]
        [Tooltip("Prefabs/UI/ShopButton, placed in the menu's top-left corner by its own anchors.")]
        [SerializeField] private Button _shopButtonPrefab;
        [Tooltip("Prefabs/UI/GoldCounter, placed at the top of the menu by its own anchors.")]
        [SerializeField] private GoldCounterView _goldCounterPrefab;
        [Tooltip("Prefabs/UI/ShopPage: the whole shop, cards included.")]
        [SerializeField] private ShopView _shopPrefab;

        private SceneLoader _scenes;
        private IUserDataStore _progress;
        private Button _shopButton;
        private GoldCounterView _gold;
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

            if (_progress != null) _progress.GoldChanged -= RefreshGold;
        }

        private void CreateShop()
        {
            // The balance belongs to the menu even if the shop is unavailable.
            Transform parent = _playButton.transform.parent;
            if (_goldCounterPrefab != null)
            {
                _gold = Instantiate(_goldCounterPrefab, parent, false);
                _gold.name = _goldCounterPrefab.name;
                RefreshGold();
                _progress.GoldChanged += RefreshGold;
            }

            Transform canvas = _playButton.GetComponentInParent<Canvas>().rootCanvas.transform;
            if (_shopPrefab == null || _shopButtonPrefab == null)
            {
                Debug.LogWarning($"[{nameof(MainMenuView)}] Shop or shop button prefab not set; the shop is hidden.", this);
                return;
            }

            _shop = ShopView.Create(_shopPrefab, canvas, _progress);

            _shopButton = Instantiate(_shopButtonPrefab, parent, false);
            _shopButton.name = _shopButtonPrefab.name;
            _shopButton.onClick.AddListener(OpenShop);
        }

        private void OpenShop()
        {
            _shopButton.transform.DOKill(true);
            _shopButton.transform.DOPunchScale(Vector3.one * 0.08f, 0.18f, 8, 0.6f).SetLink(gameObject);
            _shop.Open();
        }

        private void RefreshGold() => _gold.Show(_progress.Gold);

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
