using MergingBlocks.Game.Boot;
using MergingBlocks.Game.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    public sealed class BootLifetimeScope : LifetimeScope
    {
        [SerializeField] private LoadingBarView _loadingBar;
        [SerializeField] private BootSettings _settings = new();

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_loadingBar);
            builder.RegisterInstance(_settings);
            builder.RegisterEntryPoint<BootFlow>();
        }
    }
}
