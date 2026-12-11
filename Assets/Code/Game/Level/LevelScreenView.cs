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
        [Tooltip("Prefabs/UI/TargetsBar: the row of target chips shown in place of the details text.")]
        [SerializeField] private TargetsBarView _targetsPrefab;

        private const float DoneAlpha = 0.45f;
        private const char DoneMark = '\u2713';

        // Under the ice art on the ice target's chip, so it reads as a frozen jelly.
        private static readonly Color IceChipColor = new Color(0.62f, 0.85f, 1f);

        private readonly List<Chip> _chips = new List<Chip>();

        // While a move animates, the model is already at its end; the chips show only the rounds that
        // have played so far, holding back what the later rounds of this record will count.
        private MoveRecord _playing;
        private int _roundsShown;
        private bool _clearBoard;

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

        // Called as each round of a move's chain starts on screen: the targets count down with the
        // combo instead of jumping when the move ends. roundsShown is how many rounds have started.
        public void ShowMoveProgress(LevelGoal goal, MoveRecord record, int roundsShown)
        {
            if (goal == null || goal.IsEmpty || goal.ClearsBoard || _finished)
            {
                return;
            }

            _playing = record;
            _roundsShown = roundsShown;
            ShowGoal(goal);
        }

        public void Show(GameState state, int moves, LevelGoal goal = null)
        {
            _playing = null;
            _clearBoard = goal != null && goal.ClearsBoard;
            if (_clearBoard)
            {
                // No counter on a clear-the-board level: the board itself shows what is left.
                _details.text = "Clear the board";
            }
            else if (goal != null && !goal.IsEmpty)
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
            string message = _clearBoard ? "Congratulations!"
                : moves == 1 ? "Done in 1 move!" : $"Done in {moves} moves!";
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

            // Just the level on the banner; the celebrating is the message's job.
            _result.Show(true, $"Level {level}", message, "Next level",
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

        // The targets bar (Prefabs/UI/TargetsBar) takes the details text's place: a jelly-coloured chip
        // per color target and an ice-covered one for the ice target, copied from the bar's template.
        private void BuildChips(LevelGoal goal)
        {
            if (_targetsPrefab == null)
            {
                Debug.LogWarning($"[{nameof(LevelScreenView)}] No targets bar prefab set.", this);
                return;
            }

            RectTransform details = (RectTransform)_details.transform;
            TargetsBarView bar = Instantiate(_targetsPrefab, details.parent, false);
            bar.name = _targetsPrefab.name;
            bar.transform.SetSiblingIndex(details.GetSiblingIndex());

            foreach (JellyColor color in goal.Colors)
            {
                JellyColor target = color;
                _chips.Add(CreateChip(bar, $"Target {color}", _skin.ColorOf(color), false,
                    () => goal.RemainingBefore(target, NotYetShown(round => CountBlasts(round, target)))));
            }

            if (goal.HasIceTarget)
            {
                _chips.Add(CreateChip(bar, "Target Ice", IceChipColor, true,
                    () => goal.IceRemainingBefore(NotYetShown(round => round.Cracks.Count))));
            }

            // Hiding the details text hides its outline layer too.
            _details.gameObject.SetActive(false);
        }

        // What the rounds of the playing move that have not started yet will count.
        private int NotYetShown(System.Func<ResolveRound, int> count)
        {
            if (_playing == null)
            {
                return 0;
            }

            int total = 0;
            for (int r = _roundsShown; r < _playing.RoundCount; r++)
            {
                total += count(_playing.GetRound(r));
            }

            return total;
        }

        private static int CountBlasts(ResolveRound round, JellyColor color)
        {
            int count = 0;
            foreach (PieceBlast blast in round.Blasts)
            {
                if (blast.Color == color)
                {
                    count++;
                }
            }

            return count;
        }

        private Chip CreateChip(TargetsBarView bar, string name, Color tint, bool ice, System.Func<int> remaining)
        {
            TargetChipView view = bar.AddChip(name);
            Image overlay = null;
            if (view.Overlay != null)
            {
                view.Overlay.gameObject.SetActive(ice);
                if (ice)
                {
                    overlay = view.Overlay;
                    Color iceTint = _skin.IceColor(1);
                    iceTint.a = 1f;
                    overlay.color = iceTint;
                }
            }

            return new Chip
            {
                Rect = view.Rect, Image = view.Image, Overlay = overlay, Count = view.Count, Tint = tint,
                Remaining = remaining
            };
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
