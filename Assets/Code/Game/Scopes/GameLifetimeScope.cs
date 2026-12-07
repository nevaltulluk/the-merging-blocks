using MergingBlocks.Game.Level;
using MergingBlocks.Game.Play;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    // The level scene: the presenter that runs the round, the drag input, and the views they drive.
    public sealed class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private JellySkin _skin;
        [SerializeField] private Camera _camera;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_skin);
            builder.RegisterInstance(_camera);

            builder.RegisterComponentInHierarchy<LevelScreenView>();
            builder.RegisterComponentInHierarchy<BoardView>();
            builder.RegisterComponentInHierarchy<TrayView>();

            builder.RegisterEntryPoint<GamePresenter>().AsSelf();
            builder.RegisterEntryPoint<DragController>();
        }
    }
}
