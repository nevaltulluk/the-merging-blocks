using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Levels;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Signals;
using UnityEngine.SceneManagement;

namespace MergingBlocks.Services.Scenes
{
    // Every scene change goes through here, and it carries the one piece of state that has to cross
    // a scene boundary: which level the game scene should build. That is either a numbered level from
    // the level list (generated from its params) or a saved level file played as it is.
    public sealed class SceneLoader : IDisposable
    {
        private readonly SignalBus _signals;
        private readonly IUserDataStore _progress;
        private readonly LevelList _levels;

        private int _selectedLevel;
        private LevelData _savedLevel;

        public SceneLoader(SignalBus signals, IUserDataStore progress, LevelList levels, LevelStore savedLevels)
        {
            _signals = signals;
            _progress = progress;
            _levels = levels;

            SceneManager.sceneLoaded += OnSceneLoaded;
            TakeEditorPlayRequest(savedLevels);
        }

#if UNITY_EDITOR
        // Set by the level generator window's Play button just before it enters play mode. SessionState
        // survives the domain reload that play mode starts with, and is gone when the editor closes.
        public const string EditorPlayLevelKey = "MergingBlocks.PlayLevelPath";
#endif

        // Entering play mode directly in the game scene never goes through LoadLevel, so the level
        // falls back to wherever the player's progress is.
        public int SelectedLevelNumber => _selectedLevel > 0 ? _selectedLevel : _progress.CurrentLevel;

        public LevelParams SelectedLevel => _savedLevel != null ? _savedLevel.Params.Clone() : _levels.Get(SelectedLevelNumber);

        // A saved level is played for its own sake: it is not part of the level path and does not
        // move the player's progress.
        public bool IsPlayingSavedLevel => _savedLevel != null;

        public string SelectedLevelName => _savedLevel != null ? _savedLevel.Name : $"Level {SelectedLevelNumber}";

        // The level for the game scene to build: the saved file as it is, or a fresh generation from
        // the selected params (deterministic, so the same level number always gives the same board).
        public LevelData CreateSelectedLevel()
        {
            return _savedLevel ?? LevelData.Generate(SelectedLevelName, SelectedLevel);
        }

        public void LoadMenu() => SceneManager.LoadScene(SceneNames.Menu);

        public void LoadCurrentLevel() => LoadLevel(_progress.CurrentLevel);

        public void LoadLevel(int number)
        {
            _savedLevel = null;
            _selectedLevel = Math.Max(1, number);
            SceneManager.LoadScene(SceneNames.Game);
        }

        public void LoadSavedLevel(LevelData level)
        {
            _savedLevel = level ?? throw new ArgumentNullException(nameof(level));
            SceneManager.LoadScene(SceneNames.Game);
        }

        public void ReloadLevel()
        {
            if (_savedLevel != null)
            {
                LoadSavedLevel(_savedLevel);
            }
            else
            {
                LoadLevel(SelectedLevelNumber);
            }
        }

        public void Dispose() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // A single load has already torn the outgoing scene down by the time this runs, which makes it
        // the one moment its leaked handlers are both dead and still subscribed.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _signals.PruneDeadSubscribers();

        private void TakeEditorPlayRequest(LevelStore savedLevels)
        {
#if UNITY_EDITOR
            string path = UnityEditor.SessionState.GetString(EditorPlayLevelKey, string.Empty);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            UnityEditor.SessionState.EraseString(EditorPlayLevelKey);
            if (savedLevels.TryLoadPath(path, out LevelData level))
            {
                _savedLevel = level;
            }
#endif
        }
    }
}
