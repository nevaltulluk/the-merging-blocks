using MergingBlocks.Game.Feel;
using MergingBlocks.Game.Level;
using MergingBlocks.Game.Play;
using MergingBlocks.Game.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MergingBlocks.Game.Scopes
{
    // The level scene: the presenter that runs the round, the drag input, the views they drive, and
    // the feedback (sounds and effects) that plays over them.
    public sealed class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private JellySkin _skin;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameFeel _feel;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_skin);
            builder.RegisterInstance(_camera);

            // Without the asset the game still runs, just silent and without effects.
            if (_feel == null)
            {
                Debug.LogWarning($"[{nameof(GameLifetimeScope)}] No GameFeel set; using empty defaults.", this);
                _feel = ScriptableObject.CreateInstance<GameFeel>();
            }

            builder.RegisterInstance(_feel);
            builder.Register<FeelPlayer>(Lifetime.Scoped);

            builder.RegisterComponentInHierarchy<LevelScreenView>();
            builder.RegisterComponentInHierarchy<BoardView>();
            builder.RegisterComponentInHierarchy<TrayView>();
            builder.RegisterComponentInHierarchy<SettingsView>();

            // Optional, so the scene still runs before Window > Merging Blocks > Add Powerup Buttons.
            PowerupBarView powerups = FindAnyObjectByType<PowerupBarView>(FindObjectsInactive.Include);
            if (powerups != null)
            {
                builder.RegisterComponent(powerups);
            }

            builder.RegisterEntryPoint<GamePresenter>().AsSelf();
            builder.RegisterEntryPoint<DragController>().AsSelf();
        }
    }
}
