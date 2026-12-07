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
        }
    }
}
