using System;
using DG.Tweening;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using MergingBlocks.Game.Feel;
using MergingBlocks.Game.Level;
using MergingBlocks.Services.Scenes;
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
        private const float BottomMargin = 0.5f;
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
        private readonly MoveRecord _record = new MoveRecord();

        private GameSession _session;
        private Sequence _move;

        public GamePresenter(SceneLoader scenes, JellySkin skin, BoardView board, TrayView tray, Camera camera,
            LevelScreenView screen, FeelPlayer feel)
        {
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

            _session = new GameSession(board, level.Params.Colors, level.Params.Seed);

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            Vector2 center = _camera.transform.position;
            float left = center.x - halfWidth + SideMargin;
            float width = (halfWidth - SideMargin) * 2f;
            float bottom = center.y - halfHeight + BottomMargin;
            float top = center.y + halfHeight - HeaderHeight;

            Rect trayArea = new Rect(left, bottom, width, TrayHeight);
            float boardBottom = trayArea.yMax + BoardTrayGap;
            Rect boardArea = new Rect(left, boardBottom, width, top - boardBottom);

            _board.Build(board, new BoardLayout(board.Columns, board.Rows, boardArea, MaxCellSize), _skin);
            _tray.Build(trayArea, _board, _skin);
            _tray.Show(_session.Tray);
            _screen.Show(_session.State, _session.Moves);
        }

        // Can the jelly in this slot go into this column right now?
        public bool CanDrop(int slot, int column) => AcceptsInput && _session.CanPlay(slot, column);

        public bool TryGetLanding(int column, out Cell cell) => _session.Board.TryGetDropCell(column, out cell);

        public void Drop(int slot, int column, JellyView view)
        {
            _session.Play(slot, column, _record);
            _move = _board.PlayMove(_record, view, _feel).OnComplete(OnMoveFinished);
        }

        public void Dispose() => _move?.Kill();

        private void OnMoveFinished()
        {
            _move = null;
            if (_session.TrayRefilled)
            {
                _tray.Show(_session.Tray);
            }

            if (_session.State != GameState.Playing)
            {
                _feel.LevelEnded(_session.State == GameState.Won);
            }

            _screen.Show(_session.State, _session.Moves);
        }
    }
}
