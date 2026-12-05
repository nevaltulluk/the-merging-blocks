using MergingBlocks.Game.Menu;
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
        }
    }
}
