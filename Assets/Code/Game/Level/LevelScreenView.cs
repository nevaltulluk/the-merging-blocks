using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // Placeholder for the round until the board exists: shows which level was loaded and with what
    // params, and lets the menu -> level -> menu loop (and progress saving) be exercised end to end.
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
            LevelParams level = _scenes.SelectedLevel;

            _title.text = $"Level {_scenes.SelectedLevelNumber}";
            _details.text = $"{level.GridColumns} x {level.GridRows} grid\n{level.Colors} colours\n" +
                            $"{level.GridFillRate * 100f:0}% filled\nseed {level.Seed}";

            _backButton.onClick.AddListener(_scenes.LoadMenu);
            _winButton.onClick.AddListener(OnWin);
        }

        private void OnDestroy()
        {
            _backButton.onClick.RemoveListener(_scenes.LoadMenu);
            _winButton.onClick.RemoveListener(OnWin);
        }

        private void OnWin()
        {
            // Only clearing the level the player is on moves progress; replaying an old one does not.
            if (_scenes.SelectedLevelNumber == _progress.CurrentLevel)
            {
                _progress.AdvanceLevel();
            }

            _scenes.LoadMenu();
        }
    }
}
