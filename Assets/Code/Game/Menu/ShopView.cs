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
    // The mock shop: a popup listing ShopCatalog's packages, each with a FREE button that gives it at
    // once, and the player's gold at the top. Built at runtime from a copy of the settings panel (dim,
    // card, title, rows and close button), so it shares that look without a prefab of its own.
    public sealed class ShopView : MonoBehaviour
    {
        private const float CardHeight = 1400f;
        private const float TitleY = 600f;
        private const float GoldY = 485f;
        private const float FirstRowY = 330f;
        private const float RowStep = 145f;
        private const float NoteY = -400f;
        private const float CloseY = -560f;
        private const float LabelX = -105f;
        private const float LabelWidth = 470f;
        private const float BuyX = 230f;
        private const float OpenSeconds = 0.3f;

        private static readonly Color BuyColor = new Color(0.38f, 0.82f, 0.16f);
        private static readonly Color GoldColor = new Color32(0xFC, 0xDE, 0x26, 0xFF);

        private readonly List<Button> _buyButtons = new List<Button>();

        private IUserDataStore _store;
        private CanvasGroup _group;
        private RectTransform _card;
        private TMP_Text _gold;
        private Button _close;
        private Button _dim;

        public bool IsOpen => _group != null && _group.gameObject.activeSelf;

        // Copies the settings panel under `parent` and turns the copy into the shop. Null when the
        // template is missing the parts the shop is built from.
        public static ShopView Create(GameObject settingsPanel, Transform parent, IUserDataStore store)
        {
            GameObject panel = Instantiate(settingsPanel, parent, false);
            panel.name = "ShopPanel";
            panel.SetActive(false);

            ShopView shop = panel.AddComponent<ShopView>();
            if (!shop.Build(store))
            {
                Destroy(panel);
                return null;
            }

            return shop;
        }

        private void OnDestroy()
        {
            if (_store != null)
            {
                _store.GoldChanged -= RefreshGold;
            }
        }

        public void Open()
        {
            RefreshGold();
            _group.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _group.DOKill();
            _card.DOKill();
            _group.alpha = 0f;
            _card.localScale = Vector3.one * 0.85f;
            _group.DOFade(1f, OpenSeconds * 0.6f).SetLink(gameObject);
            _card.DOScale(1f, OpenSeconds).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        public void Close()
        {
            _group.DOKill();
            _card.DOKill();
            _group.gameObject.SetActive(false);
        }

        private bool Build(IUserDataStore store)
        {
            _store = store;
            _group = GetComponent<CanvasGroup>();
            _card = Find(transform, "Card") as RectTransform;
            Transform rowTemplate = Find(transform, "SoundRow");
            Transform title = Find(transform, "Title");
            Transform version = Find(transform, "Version");
            Transform close = Find(transform, "CloseButton");
            Transform dim = Find(transform, "Dim");
            if (_group == null || _card == null || rowTemplate == null || title == null || version == null
                || close == null || dim == null)
            {
                Debug.LogWarning($"[{nameof(ShopView)}] The settings panel is missing a part the shop needs.");
                return false;
            }

            _card.sizeDelta = new Vector2(_card.sizeDelta.x, CardHeight);

            TMP_Text titleText = title.GetComponent<TMP_Text>();
            titleText.text = "Shop";
            Move(titleText, TitleY);

            TMP_Text versionText = version.GetComponent<TMP_Text>();
            _gold = TextCloner.Clone(versionText, _card, "Gold");
            _gold.color = GoldColor;
            _gold.enableAutoSizing = false;
            _gold.fontSize = 64f;
            Move(_gold, GoldY, 90f);

            TMP_Text note = versionText;
            note.text = "Test shop: everything is free";
            Move(note, NoteY);

            _close = close.GetComponent<Button>();
            _close.onClick.AddListener(Close);
            ((RectTransform)close).anchoredPosition = new Vector2(0f, CloseY);

            _dim = dim.GetComponent<Button>();
            if (_dim != null)
            {
                _dim.onClick.AddListener(Close);
            }

            for (int i = 0; i < ShopCatalog.Packages.Count; i++)
            {
                AddRow(rowTemplate, ShopCatalog.Packages[i], FirstRowY - RowStep * i);
            }

            Destroy(rowTemplate.gameObject);
            Transform haptics = Find(transform, "HapticsRow");
            if (haptics != null)
            {
                Destroy(haptics.gameObject);
            }

            _store.GoldChanged += RefreshGold;
            return true;
        }

        private void AddRow(Transform template, ShopPackage package, float y)
        {
            Transform row = Instantiate(template, template.parent, false);
            row.name = $"Package {package.Id}";
            ((RectTransform)row).anchoredPosition = new Vector2(0f, y);

            TMP_Text label = FindFront(row, "Label");
            if (label != null)
            {
                label.text = Describe(package);
                label.enableAutoSizing = true;
                label.fontSizeMin = 24f;
                label.fontSizeMax = label.fontSize;
                RectTransform rect = (RectTransform)label.transform;
                rect.anchoredPosition = new Vector2(LabelX, rect.anchoredPosition.y);
                rect.sizeDelta = new Vector2(LabelWidth, rect.sizeDelta.y);
            }

            Transform toggle = Find(row, "Toggle");
            Button buy = toggle != null ? toggle.GetComponent<Button>() : null;
            if (buy == null)
            {
                return;
            }

            ((RectTransform)toggle).anchoredPosition = new Vector2(BuyX, 0f);
            if (toggle.GetComponent<Image>() is Image background)
            {
                background.color = BuyColor;
            }

            TMP_Text state = FindFront(toggle, "State");
            if (state != null)
            {
                state.text = "FREE";
            }

            buy.onClick.AddListener(() => OnBuy(package, buy.transform));
            _buyButtons.Add(buy);
        }

        private void OnBuy(ShopPackage package, Transform button)
        {
            ShopCatalog.Buy(package, _store);
            button.DOKill(true);
            button.DOPunchScale(Vector3.one * 0.15f, 0.25f, 8, 0.6f).SetLink(button.gameObject);
            _gold.transform.DOKill(true);
            _gold.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f).SetLink(_gold.gameObject);
        }

        private void RefreshGold() => _gold.text = $"{_store.Gold} Gold";

        private static string Describe(ShopPackage package)
        {
            if (package.Boosters == 0)
            {
                return $"{package.Gold} Gold";
            }

            string boosters = package.Boosters == 1 ? "1 Booster" : $"{package.Boosters} Boosters";
            return package.Gold > 0 ? $"{package.Gold} Gold\n<size=75%>+ {boosters}</size>" : boosters;
        }

        private static void Move(TMP_Text text, float y, float height = -1f)
        {
            RectTransform rect = (RectTransform)text.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            if (height > 0f)
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            }
        }

        // The front text named `name` under root (its back layer shares the name with " Back" added).
        private static TMP_Text FindFront(Transform root, string name)
        {
            Transform found = Find(root, name);
            return found != null ? found.GetComponent<TMP_Text>() : null;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = Find(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
