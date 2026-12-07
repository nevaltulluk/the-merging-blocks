using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // Placeholder for the round until the board view exists: builds the level's board, shows what was
    // loaded, and lets the menu -> level -> menu loop (and progress saving) be exercised end to end.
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
            LevelData data = _scenes.CreateSelectedLevel();
            LevelParams level = data.Params;
            int jellies = data.TryCreateBoard(out Board board, out string error) ? board.JellyCount : 0;
            if (error != null)
            {
                Debug.LogError($"[{nameof(LevelScreenView)}] {data.Name}: {error}");
            }

            _title.text = data.Name;
            _details.text = $"{level.GridColumns} x {level.GridRows} grid\n{level.Colors} colours\n" +
                            $"{jellies} jellies ({level.GridFillRate * 100f:0}% filled)\nseed {level.Seed}";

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
