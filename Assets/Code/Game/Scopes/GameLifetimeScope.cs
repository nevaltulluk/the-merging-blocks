using MergingBlocks.Game.Level;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    // Grows with the gameplay: board, input, jelly generation and presentation register here.
    public sealed class GameLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<LevelScreenView>();
        }
    }
}
