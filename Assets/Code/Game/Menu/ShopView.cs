using System.Collections.Generic;
using DG.Tweening;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Menu
{
    // The full-screen shop, laid out in Prefabs/UI/ShopPage. Every card is authored in the prefab with
    // a ShopOfferCard naming its ShopCatalog package; this only wires the buttons, shows the balance,
    // and scales the offers to fit the screen's width. What a package gives stays ShopCatalog's job.
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Button _back;
        [SerializeField] private TMP_Text _gold;
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("The viewport the offers scroll in; the offers are scaled down to fit its width.")]
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private RectTransform _content;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private ShopOfferCard[] _cards;

        [Tooltip("Space kept clear on each side of the offers, in canvas units.")]
        [SerializeField] private float _sideMargin = 16f;
        [SerializeField] private float _fadeSeconds = 0.18f;

        private readonly List<Button> _wired = new List<Button>();
        private IUserDataStore _store;
        private float _lastWidth = -1f;

        public bool IsOpen => gameObject.activeSelf;

        // Makes the shop from its prefab under `parent`, closed.
        public static ShopView Create(ShopView prefab, Transform parent, IUserDataStore store)
        {
            ShopView shop = Instantiate(prefab, parent, false);
            shop.name = prefab.name;
            shop.Init(store);
            shop.gameObject.SetActive(false);
            return shop;
        }

        private void Init(IUserDataStore store)
        {
            _store = store;
            _back.onClick.AddListener(Close);
            foreach (ShopOfferCard card in _cards)
            {
                ShopPackage package = Find(card.PackageId);
                card.gameObject.SetActive(package != null);
                if (package == null || card.Claim == null)
                {
                    continue;
                }

                Button claim = card.Claim;
                claim.onClick.AddListener(() => OnBuy(package, claim.transform));
                _wired.Add(claim);
            }

            _store.GoldChanged += RefreshGold;
            RefreshGold();
        }

        private void OnDestroy()
        {
            if (_store != null)
            {
                _store.GoldChanged -= RefreshGold;
            }

            if (_back != null)
            {
                _back.onClick.RemoveListener(Close);
            }

            foreach (Button button in _wired)
            {
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                }
            }
        }

        public void Open()
        {
            RefreshGold();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _group.DOKill();
            _group.alpha = 0f;
            _group.DOFade(1f, _fadeSeconds).SetLink(gameObject);
            Fit();
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            _group.DOKill();
            _scroll.StopMovement();
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_viewport.rect.width, _lastWidth))
            {
                Fit();
            }
        }

        // The offers are laid out at the prefab's content width; on a narrower screen they shrink as a
        // whole so no card runs past the edges.
        private void Fit()
        {
            _lastWidth = _viewport.rect.width;
            float designWidth = Mathf.Max(1f, _content.sizeDelta.x);
            float scale = Mathf.Clamp((_lastWidth - _sideMargin * 2f) / designWidth, 0.1f, 1f);
            _content.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnBuy(ShopPackage package, Transform button)
        {
            int boostersAdded = ShopCatalog.Buy(package, _store);
            if (_message != null)
            {
                _message.text = boostersAdded > 0
                    ? $"Added {package.Gold:N0} gold + {boostersAdded} boosters!"
                    : $"Added {package.Gold:N0} gold!";
            }

            button.DOKill(true);
            button.DOPunchScale(Vector3.one * 0.07f, 0.22f, 6, 0.6f).SetLink(button.gameObject);
            _gold.transform.DOKill(true);
            _gold.transform.DOPunchScale(Vector3.one * 0.1f, 0.25f, 6, 0.6f).SetLink(_gold.gameObject);
        }

        private void RefreshGold() => GoldCounter.Show(_gold, _store.Gold);

        private static ShopPackage Find(string id)
        {
            foreach (ShopPackage package in ShopCatalog.Packages)
            {
                if (package.Id == id)
                {
                    return package;
                }
            }

            return null;
        }
    }
}
