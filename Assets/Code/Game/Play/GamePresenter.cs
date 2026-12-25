using System;
using System.Threading.Tasks;
using DG.Tweening;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Feel;
using MergingBlocks.Game.Level;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using MergingBlocks.Services.Signals;
using UnityEngine;
using VContainer.Unity;

namespace MergingBlocks.Game.Play
{
    // Runs a level: builds the session from the selected level, lays out the board and tray for the
    // camera, and turns a drop into a played move plus its animation. Input is refused while a move
    // animates, so the model and the screen never disagree about the board.
    public sealed class GamePresenter : IStartable, IDisposable
    {
        // World-space margins, in units of the camera's view (19.2 tall for the reference 1080x1920).
        private const float HeaderHeight = 3.6f;
        private const float TrayHeight = 3.4f;
        // Under the tray: HudLayout's bottom margin and powerup band (canvas pixels, converted to world
        // units for this screen in Start), then this gap.
        private const float PowerupTrayGap = 0.3f;
        private const float SideMargin = 0.5f;
        private const float BoardTrayGap = 0.6f;
        private const float MaxCellSize = 1.6f;

        private readonly SceneLoader _scenes;
        private readonly JellySkin _skin;
        private readonly BoardView _board;
        private readonly TrayView _tray;
        private readonly Camera _camera;
        private readonly LevelScreenView _screen;
        private readonly FeelPlayer _feel;
        private readonly IUserDataStore _progress;
        private readonly SignalBus _signals;
        private readonly MoveRecord _record = new MoveRecord();

        private GameSession _session;
        private Sequence _move;
        private Task<SlotOffer> _nextOffer;

        public GamePresenter(SceneLoader scenes, JellySkin skin, BoardView board, TrayView tray, Camera camera,
            LevelScreenView screen, FeelPlayer feel, IUserDataStore progress, SignalBus signals)
        {
            _progress = progress;
            _signals = signals;
            _feel = feel;
            _scenes = scenes;
            _skin = skin;
            _board = board;
            _tray = tray;
            _camera = camera;
            _screen = screen;
        }

        public bool IsBusy => _move != null && _move.IsActive();

        public bool AcceptsInput => _session != null && !IsBusy && _session.State == GameState.Playing;

        public BoardLayout Layout => _board.Layout;

        public GameSession Session => _session;

        public void Start()
        {
            LevelData level = _scenes.CreateSelectedLevel();
            if (!level.TryCreateBoard(out Board board, out string error))
            {
                Debug.LogError($"[{nameof(GamePresenter)}] {level.Name}: {error}");
                return;
            }

            // The next set of three is made here, while the move animates, not inside Play.
            _session = new GameSession(board, level.Params.Colors, level.Params.Seed, refillOnPlay: false,
                hiddenRate: level.Params.HiddenRate, goal: LevelGoal.For(level.Params.Targets, level.Params.IceTarget, board, level.Params.ClearBoard));

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            Vector2 center = _camera.transform.position;

            // The UI sits inside the screen's safe area (see SafeArea), so the board keeps clear of the
            // same notch and home-indicator insets, converted from viewport share to world units.
            Rect safe = SafeArea.Normalized;
            float insetLeft = safe.xMin * halfWidth * 2f;
            float insetRight = (1f - safe.xMax) * halfWidth * 2f;
            float insetBottom = safe.yMin * halfHeight * 2f;
            float insetTop = (1f - safe.yMax) * halfHeight * 2f;

            float left = center.x - halfWidth + SideMargin + insetLeft;
            float width = halfWidth * 2f - SideMargin * 2f - insetLeft - insetRight;
            float bottom = center.y - halfHeight + HudToWorld(HudLayout.BottomMargin) + insetBottom;
            float top = center.y + halfHeight - HeaderHeight - insetTop;

            float trayBottom = bottom + HudToWorld(HudLayout.PowerupBandHeight) + PowerupTrayGap;
            Rect trayArea = new Rect(left, trayBottom, width, TrayHeight);
            float boardBottom = trayArea.yMax + BoardTrayGap;
            Rect boardArea = new Rect(left, boardBottom, width, top - boardBottom);

            _board.Build(board, new BoardLayout(board.Columns, board.Rows, boardArea, MaxCellSize), _skin);
            _tray.Build(trayArea, _board, _skin);
            _tray.Show(_session.Tray);
            _screen.Show(_session.State, _session.Moves, _session.Goal);
        }

        // Canvas pixels to world units through the canvas the level screen is drawn on. Without one, the
        // reference ratio (1920 canvas pixels over the camera's height) stands in.
        private float HudToWorld(float canvasPixels)
        {
            Canvas canvas = _screen.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return canvasPixels * _camera.orthographicSize * 2f / 1920f;
            }

            return HudLayout.ToWorld(canvasPixels, canvas.rootCanvas, _camera);
        }

        // Can the jelly in this slot go into this column right now?
        public bool CanDrop(int slot, int column) => AcceptsInput && _session.CanPlay(slot, column);

        public bool TryGetLanding(int column, out Cell cell) => _session.Board.TryGetDropCell(column, out cell);

        // A powerup can be used between moves while the tray has jellies, if the player holds one.
        public bool CanUse(Powerup powerup) =>
            AcceptsInput && _session.CanChangeTray && _progress.GetPowerupCount(powerup) > 0;

        // Uses the powerup and spends one. False, spending nothing, when it cannot be used now or would
        // do nothing (a hint when no jelly in the tray can blast anything).
        public bool TryUse(Powerup powerup)
        {
            if (!CanUse(powerup))
            {
                return false;
            }

            switch (powerup)
            {
                case Powerup.Hint:
                    if (!_session.TryFindHint(out int slot, out int column)
                        || !_session.Board.TryGetDropCell(column, out Cell cell))
                    {
                        return false;
                    }

                    _progress.TrySpendPowerup(powerup);

                    // The landing preview stays until the player drags a jelly or drops one.
                    SlotJelly hinted = _session.Tray.Get(slot);
                    _board.ShowLanding(cell, hinted.Jelly, hinted.Hidden);
                    _tray.Nudge(slot);
                    _feel.PickedUp();
                    return true;

                case Powerup.FreshTray:
                    _progress.TrySpendPowerup(powerup);
                    _session.ReplaceTray();
                    _board.HideLanding();
                    _tray.Replace(_session.Tray);
                    _feel.PutBack();
                    return true;

                default:
                    return false;
            }
        }

        public void Drop(int slot, int column, JellyView view)
        {
            _session.Play(slot, column, _record);
            if (_session.NeedsRefill)
            {
                _nextOffer = StartOffer(_session.Board.Clone());
            }

            _move = _board.PlayMove(_record, view, new GoalProgress(this)).OnComplete(OnMoveFinished);
        }

        // Passes a move's moments on to the feel player, and counts the targets down on screen as each
        // round of the chain starts.
        private sealed class GoalProgress : IMoveEffects
        {
            private readonly GamePresenter _owner;

            public GoalProgress(GamePresenter owner) => _owner = owner;

            public void MoveStarted(int rounds) => _owner._feel.MoveStarted(rounds);

            public void Landed(Vector3 position) => _owner._feel.Landed(position);

            public void Uncovered(Vector3 position) => _owner._feel.Uncovered(position);

            public void RoundStarted(int round, int blasts)
            {
                _owner._feel.RoundStarted(round, blasts);
                _owner._screen.ShowMoveProgress(_owner._session.Goal, _owner._record, round + 1);
            }

            public void Blasted(Vector3 position, Color color, int colorIndex, int round, bool sharedSurface = false) =>
                _owner._feel.Blasted(position, color, colorIndex, round, sharedSurface);

            public void Cracked(Vector3 position, Color color, bool thawed) =>
                _owner._feel.Cracked(position, color, thawed);

            public void Fell() => _owner._feel.Fell();
        }

        // Working out the next three simulates every jelly in every column, which can take tens of
        // milliseconds on a big board. On a worker thread it overlaps the move's animation instead of
        // stalling the frame the jelly is let go. It reads only the board copy and the tray's own
        // generator and random stream, and nothing else touches those until the move ends.
        private Task<SlotOffer> StartOffer(Board snapshot)
        {
            GameSession session = _session;
#if UNITY_WEBGL && !UNITY_EDITOR
            return Task.FromResult(session.CreateOffer(snapshot));
#else
            return Task.Run(() => session.CreateOffer(snapshot));
#endif
        }

        public void Dispose() => _move?.Kill();

        private void OnMoveFinished()
        {
            _move = null;
            if (_nextOffer != null)
            {
                // Almost always finished by now; if not, this waits for the rest of it.
                _session.Refill(_nextOffer.GetAwaiter().GetResult());
                _nextOffer = null;
            }

            if (_session.TrayRefilled)
            {
                _tray.Show(_session.Tray);
            }

            if (_session.State != GameState.Playing)
            {
                bool won = _session.State == GameState.Won;
                _feel.LevelEnded(won);

                // Before the result screen shows: delivery is synchronous, so by the time Show runs the
                // save has moved on and the screen has heard (LevelRewarded) what the win earned.
                _signals.Fire(new LevelCompleted(_scenes.SelectedLevelNumber, _scenes.IsPlayingSavedLevel, won,
                    _session.Moves));
            }

            _screen.Show(_session.State, _session.Moves, _session.Goal);
        }
    }
}
