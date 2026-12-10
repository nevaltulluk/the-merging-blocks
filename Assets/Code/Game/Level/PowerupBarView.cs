using MergingBlocks.Game.Play;
using MergingBlocks.Services.Progress;
using UnityEngine;
using VContainer;

namespace MergingBlocks.Game.Level
{
    // The powerup buttons in the level header. They show the counts the save holds; a tap asks the presenter
    // to use the powerup, and a tap that cannot do anything right now (a move still playing, the level
    // over, a hint with no blast to show) shakes the button and spends nothing.
    // Added to GameScene by Window > Merging Blocks > Add Powerup Buttons.
    public sealed class PowerupBarView : MonoBehaviour
    {
        [SerializeField] private PowerupButtonView[] _buttons = new PowerupButtonView[0];

        private GamePresenter _game;
        private IUserDataStore _progress;

        [Inject]
        public void Construct(GamePresenter game, IUserDataStore progress)
        {
            _game = game;
            _progress = progress;
        }

        public void SetButtons(PowerupButtonView[] buttons) => _buttons = buttons;

        private void Start()
        {
            foreach (PowerupButtonView button in _buttons)
            {
                button.Bind(OnClick);
            }

            _progress.PowerupsChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_progress != null)
            {
                _progress.PowerupsChanged -= Refresh;
            }
        }

        private void Refresh()
        {
            foreach (PowerupButtonView button in _buttons)
            {
                button.Show(_progress.GetPowerupCount(button.Powerup));
            }
        }

        private void OnClick(PowerupButtonView button)
        {
            if (_game.TryUse(button.Powerup))
            {
                button.Punch();
            }
            else
            {
                button.Refuse();
            }
        }
    }
}
