using DG.Tweening;
using MergingBlocks.Game.Feel;
using MergingBlocks.Services.Files;
using MergingBlocks.Services.Levels;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using MergingBlocks.Services.Signals;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    // App-wide services. VContainerSettings points at this prefab, so VContainer spawns it (and keeps it
    // across scene loads) before any scene scope builds - which means play mode can start from any
    // scene and still find everything registered here.
    public sealed class RootLifetimeScope : LifetimeScope
    {
        [SerializeField] private LevelList _levels;

        // A big chain runs a few hundred tweens at once (every piece, plus a burst of dots per pop).
        // Sizing the pool up front avoids DOTween growing it mid-move.
        private const int TweenCapacity = 500;
        private const int SequenceCapacity = 200;

        protected override void Awake()
        {
            DOTween.SetTweensCapacity(TweenCapacity, SequenceCapacity);
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_levels);

            builder.Register<SignalBus>(Lifetime.Singleton);
            builder.Register<FileManager>(Lifetime.Singleton).As<IFileStore>();
            builder.Register<UserDataStore>(Lifetime.Singleton)
                .WithParameter("path", StoragePaths.GetWritablePath(StoragePaths.UserDataFileName))
                .As<IUserDataStore>();
            builder.Register<LevelStore>(Lifetime.Singleton)
                .WithParameter("folder", StoragePaths.GetWritablePath(StoragePaths.LevelsFolderName));
            builder.Register<SceneLoader>(Lifetime.Singleton);

            // Nothing asks for it; it only listens. Built with the container so it is subscribed before
            // any level can end, and disposed (unsubscribed) with it.
            builder.Register<ProgressionService>(Lifetime.Singleton);
            builder.RegisterBuildCallback(container => container.Resolve<ProgressionService>());
            builder.RegisterEntryPoint<SettingsApplier>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            builder.RegisterEntryPoint<Cheats.CheatMenu>();
#endif
        }
    }
}
