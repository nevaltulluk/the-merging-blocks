using System;
using MergingBlocks.Services.Progress;
using UnityEngine;
using VContainer.Unity;

namespace MergingBlocks.Game.Feel
{
    // Applies the player's sound and haptics settings to the whole app, at startup and whenever they
    // change. Sound goes through the listener's master volume, so every clip in every scene obeys it
    // without each player of sounds having to check.
    public sealed class SettingsApplier : IStartable, IDisposable
    {
        private readonly IUserDataStore _store;

        public SettingsApplier(IUserDataStore store) => _store = store;

        public void Start()
        {
            _store.SettingsChanged += Apply;
            Apply();
        }

        public void Dispose() => _store.SettingsChanged -= Apply;

        private void Apply()
        {
            AudioListener.volume = _store.SoundOn ? 1f : 0f;
            Haptics.Enabled = _store.HapticsOn;
        }
    }
}
