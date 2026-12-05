using MergingBlocks.Game.UI;
using MergingBlocks.Services.Scenes;
using UnityEngine;
using VContainer.Unity;

namespace MergingBlocks.Game.Boot
{
    // The boot scene's whole job: show the bar, let the root services finish constructing, then hand
    // over to the menu. Everything it waits on is already built by the time it ticks (the save file is
    // read in UserDataStore's constructor), so the bar runs on the clock. Async work - remote config,
    // asset bundles - would cap the bar's progress here rather than adding a second screen.
    public sealed class BootFlow : ITickable
    {
        private readonly LoadingBarView _bar;
        private readonly SceneLoader _scenes;
        private readonly BootSettings _settings;

        private float _elapsed;
        private bool _done;

        public BootFlow(LoadingBarView bar, SceneLoader scenes, BootSettings settings)
        {
            _bar = bar;
            _scenes = scenes;
            _settings = settings;
        }

        public void Tick()
        {
            if (_done)
            {
                return;
            }

            // Unscaled, so a time scale left low while debugging does not stretch the boot.
            _elapsed += Time.unscaledDeltaTime;

            float progress = _settings.MinimumBarSeconds > 0f ? Mathf.Clamp01(_elapsed / _settings.MinimumBarSeconds) : 1f;
            _bar.SetProgress(progress);

            if (progress < 1f)
            {
                return;
            }

            _done = true;
            _scenes.LoadMenu();
        }
    }
}
