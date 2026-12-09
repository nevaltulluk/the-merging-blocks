using System.Collections.Generic;
using System.Text;
using MergingBlocks.Core.Rules;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // The UI over the board: level title, back button, move count, and the result panel when the level
    // ends. Winning the level the player is on moves their progress forward and earns that level's
    // powerups (saved at once); replaying an earlier level or playing a saved level file does neither.
    public sealed class LevelScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private Button _backButton;
        [SerializeField] private ResultView _result;

        private SceneLoader _scenes;
        private IUserDataStore _progress;
        private bool _finished;

        [Inject]
        public void Construct(SceneLoader scenes, IUserDataStore progress)
        {
            _scenes = scenes;
            _progress = progress;
        }

        private void Awake() => _result.Hide();

        private void Start()
        {
            _title.text = _scenes.SelectedLevelName;
            _backButton.onClick.AddListener(_scenes.LoadMenu);
        }

        private void OnDestroy() => _backButton.onClick.RemoveListener(_scenes.LoadMenu);

        public bool IsShowingResult => _result.IsShown;

        public void Show(GameState state, int moves)
        {
            _details.text = moves == 1 ? "1 move" : $"{moves} moves";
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
            string message = moves == 1 ? "Cleared in 1 move!" : $"Cleared in {moves} moves!";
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
