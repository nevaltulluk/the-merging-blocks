using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Play;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // The UI over the board: level title, back button, the level's targets (a jelly chip per color with
    // how many pieces are still to blast, and an ice chip with the layers still to break, where the
    // move count used to be), and the result panel when
    // the level ends. Winning the level the player is on moves their progress forward and earns that level's
    // powerups (saved at once); replaying an earlier level or playing a saved level file does neither.
    public sealed class LevelScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private Button _backButton;
        [SerializeField] private ResultView _result;

        private const float ChipSize = 110f;
        private const float ChipSpacing = 36f;
        private const float ChipFontSize = 58f;
        private const float DoneAlpha = 0.45f;
        private const char DoneMark = '\u2713';

        // Under the ice art on the ice target's chip, so it reads as a frozen jelly.
        private static readonly Color IceChipColor = new Color(0.62f, 0.85f, 1f);

        private readonly List<Chip> _chips = new List<Chip>();

        private SceneLoader _scenes;
        private IUserDataStore _progress;
        private JellySkin _skin;
        private bool _finished;

        private sealed class Chip
        {
            public RectTransform Rect;
            public Image Image;
            public Image Overlay;
            public TMP_Text Count;
            public Color Tint;
            public System.Func<int> Remaining;
            public int Shown = -1;
        }

        [Inject]
        public void Construct(SceneLoader scenes, IUserDataStore progress, JellySkin skin)
        {
            _scenes = scenes;
            _progress = progress;
            _skin = skin;
        }

        private void Awake() => _result.Hide();

        private void Start()
        {
            _title.text = _scenes.SelectedLevelName;
            _backButton.onClick.AddListener(_scenes.LoadMenu);
        }

        private void OnDestroy() => _backButton.onClick.RemoveListener(_scenes.LoadMenu);

        public bool IsShowingResult => _result.IsShown;

        public void Show(GameState state, int moves, LevelGoal goal = null)
        {
            if (goal != null && !goal.IsEmpty)
            {
                ShowGoal(goal);
            }
            else
            {
                _details.text = moves == 1 ? "1 move" : $"{moves} moves";
            }

            if (state == GameState.Playing || _finished)
            {
                return;
            }

            _finished = true;
            if (state == GameState.Won)
            {
                ShowWin(moves);
            }
            else
            {
                _result.Show(false, "Out of room", "The board filled up.\nTry a different order.", "Retry",
                    _scenes.ReloadLevel, _scenes.LoadMenu);
            }
        }

        private void ShowWin(int moves)
        {
            string message = moves == 1 ? "Done in 1 move!" : $"Done in {moves} moves!";
            if (_scenes.IsPlayingSavedLevel)
            {
                _result.Show(true, "Board cleared!", message, "Play again", _scenes.ReloadLevel, _scenes.LoadMenu);
                return;
            }

            int level = _scenes.SelectedLevelNumber;
            string reward = null;
            if (level == _progress.CurrentLevel)
            {
                _progress.AdvanceLevel();
                reward = GrantRewards(level);
            }

            _result.Show(true, $"Level {level} cleared!", message, "Next level",
                () => _scenes.LoadLevel(level + 1), _scenes.LoadMenu, reward);
        }

        // Builds the chips the first time, then updates each count, with a bounce when it goes down.
        private void ShowGoal(LevelGoal goal)
        {
            if (_chips.Count == 0)
            {
                BuildChips(goal);
            }

            foreach (Chip chip in _chips)
            {
                int remaining = chip.Remaining();
                if (remaining == chip.Shown)
                {
                    continue;
                }

                bool changed = chip.Shown >= 0;
                chip.Shown = remaining;
                bool done = remaining == 0;
                chip.Count.text = done && chip.Count.font != null && chip.Count.font.HasCharacter(DoneMark, true, true)
                    ? DoneMark.ToString()
                    : remaining.ToString();

                Color tint = chip.Tint;
                tint.a *= done ? DoneAlpha : 1f;
                chip.Image.color = tint;
                if (chip.Overlay != null)
                {
                    Color overlay = chip.Overlay.color;
                    overlay.a = done ? DoneAlpha : 1f;
                    chip.Overlay.color = overlay;
                }

                if (changed)
                {
                    chip.Rect.DOKill(true);
                    chip.Rect.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6, 0.5f).SetLink(chip.Rect.gameObject);
                }
            }
        }

        // A row of chips where the details text sits: a jelly-coloured square per color target, and an
        // ice-covered one for the ice target, each with its count on top in the details text's look
        // (front letters plus the thick outline layer behind them).
        private void BuildChips(LevelGoal goal)
        {
            RectTransform details = (RectTransform)_details.transform;

            GameObject rowObject = new GameObject("Targets", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            RectTransform row = (RectTransform)rowObject.transform;
            row.SetParent(details.parent, false);
            row.SetSiblingIndex(details.GetSiblingIndex());
            row.anchorMin = details.anchorMin;
            row.anchorMax = details.anchorMax;
            row.pivot = details.pivot;
            row.anchoredPosition = details.anchoredPosition;
            row.sizeDelta = details.sizeDelta;

            HorizontalLayoutGroup layout = rowObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = ChipSpacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            foreach (JellyColor color in goal.Colors)
            {
                JellyColor target = color;
                _chips.Add(CreateChip(row, $"Target {color}", _skin.ColorOf(color), null,
                    () => goal.Remaining(target)));
            }

            if (goal.HasIceTarget)
            {
                _chips.Add(CreateChip(row, "Target Ice", IceChipColor, _skin.IceOverlay, () => goal.IceRemaining));
            }

            // The chips take the details text's place; hiding it hides its outline layer too.
            _details.gameObject.SetActive(false);
        }

        private Chip CreateChip(RectTransform row, string name, Color tint, Sprite overlaySprite, System.Func<int> remaining)
        {
            GameObject chipObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)chipObject.transform;
            rect.SetParent(row, false);
            rect.sizeDelta = new Vector2(ChipSize, ChipSize);

            Image image = chipObject.GetComponent<Image>();
            SetSprite(image, _skin.JellyBody);

            Image overlay = null;
            if (overlaySprite != null)
            {
                GameObject overlayObject = new GameObject("Ice", typeof(RectTransform), typeof(Image));
                RectTransform overlayRect = (RectTransform)overlayObject.transform;
                overlayRect.SetParent(rect, false);
                Stretch(overlayRect);
                overlay = overlayObject.GetComponent<Image>();
                SetSprite(overlay, overlaySprite);
            }

            TextBackLayer back = TextBackLayer.Find(_details);
            TextBackLayer chipBack = null;
            if (back != null)
            {
                chipBack = Instantiate(back, rect, false);
                chipBack.gameObject.name = "Count Back";
                Stretch((RectTransform)chipBack.transform);
            }

            TMP_Text count = CreateCount(rect);
            if (chipBack != null)
            {
                chipBack.Front = count;
            }

            return new Chip { Rect = rect, Image = image, Overlay = overlay, Count = count, Tint = tint, Remaining = remaining };
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
        }

        private TMP_Text CreateCount(RectTransform chip)
        {
            TMP_Text count = Instantiate(_details, chip, false);
            count.gameObject.name = "Count";
            count.gameObject.SetActive(true);
            count.enableAutoSizing = false;
            count.fontSize = ChipFontSize;
            count.alignment = TextAlignmentOptions.Center;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.raycastTarget = false;
            Stretch((RectTransform)count.transform);
            return count;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        // Adds the level's powerups and describes what was actually added ("+1 Hint  +1 Fresh Tray"),
        // or returns null when the player was already at the cap for all of them.
        private string GrantRewards(int level)
        {
            IReadOnlyList<Powerup> rewards = PowerupRewards.ForLevel(level);
            StringBuilder text = new StringBuilder();
            foreach (Powerup powerup in rewards)
            {
                int added = _progress.AddPowerup(powerup);
                if (added == 0)
                {
                    continue;
                }

                if (text.Length > 0)
                {
                    text.Append("   ");
                }

                text.Append('+').Append(added).Append(' ').Append(PowerupRewards.DisplayName(powerup));
            }

            return text.Length > 0 ? text.ToString() : null;
        }
    }
}
