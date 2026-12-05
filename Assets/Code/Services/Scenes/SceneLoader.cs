using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Levels;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Signals;
using UnityEngine.SceneManagement;

namespace MergingBlocks.Services.Scenes
{
    // Every scene change goes through here, and it carries the one piece of state that has to cross
    // a scene boundary: which level the game scene should build.
    public sealed class SceneLoader : IDisposable
    {
        private readonly SignalBus _signals;
        private readonly IUserDataStore _progress;
        private readonly LevelList _levels;

        private int _selectedLevel;

        public SceneLoader(SignalBus signals, IUserDataStore progress, LevelList levels)
        {
            _signals = signals;
            _progress = progress;
            _levels = levels;

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Entering play mode directly in the game scene never goes through LoadLevel, so the level
        // falls back to wherever the player's progress is.
        public int SelectedLevelNumber => _selectedLevel > 0 ? _selectedLevel : _progress.CurrentLevel;

        public LevelParams SelectedLevel => _levels.Get(SelectedLevelNumber);

        public void LoadMenu() => SceneManager.LoadScene(SceneNames.Menu);

        public void LoadCurrentLevel() => LoadLevel(_progress.CurrentLevel);

        public void LoadLevel(int number)
        {
            _selectedLevel = Math.Max(1, number);
            SceneManager.LoadScene(SceneNames.Game);
        }

        public void ReloadLevel() => LoadLevel(SelectedLevelNumber);

        public void Dispose() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // A single load has already torn the outgoing scene down by the time this runs, which makes it
        // the one moment its leaked handlers are both dead and still subscribed.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _signals.PruneDeadSubscribers();
    }
}
