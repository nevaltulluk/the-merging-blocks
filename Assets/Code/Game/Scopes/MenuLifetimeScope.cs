using MergingBlocks.Game.Menu;
using MergingBlocks.Game.UI;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    public sealed class MenuLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<MainMenuView>();
            builder.RegisterComponentInHierarchy<LevelPathView>();
            builder.RegisterComponentInHierarchy<SettingsView>();
        }
    }
}
