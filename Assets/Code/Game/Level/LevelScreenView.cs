using MergingBlocks.Core.Rules;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // The UI over the board: level title, back button and a status line. The Win button is a
    // shortcut that counts the level as cleared; it goes when Phase 6 adds the real result screens.
    public sealed class LevelScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _winButton;

        private SceneLoader _scenes;
        private IUserDataStore _progress;

        [Inject]
        public void Construct(SceneLoader scenes, IUserDataStore progress)
        {
            _scenes = scenes;
            _progress = progress;
        }

        private void Start()
        {
            _title.text = _scenes.SelectedLevelName;
            _backButton.onClick.AddListener(_scenes.LoadMenu);
            _winButton.onClick.AddListener(OnWin);
        }

        private void OnDestroy()
        {
            _backButton.onClick.RemoveListener(_scenes.LoadMenu);
            _winButton.onClick.RemoveListener(OnWin);
        }

        public void ShowState(GameState state)
        {
            _details.text = state switch
            {
                GameState.Won => "Board cleared!",
                GameState.Lost => "No room left",
                _ => string.Empty
            };
        }

        private void OnWin()
        {
            // Only clearing the level the player is on moves progress; replaying an old one or playing
            // a saved file does not.
            if (!_scenes.IsPlayingSavedLevel && _scenes.SelectedLevelNumber == _progress.CurrentLevel)
            {
                _progress.AdvanceLevel();
            }

            _scenes.LoadMenu();
        }
    }
}
