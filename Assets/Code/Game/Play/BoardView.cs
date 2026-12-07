using System.Collections.Generic;
using DG.Tweening;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // The board on screen: background, cell slots, a jelly view per occupied cell, and the highlight
    // showing where a dragged jelly would land. Also owns the jelly view pool, which the tray shares.
    public sealed class BoardView : MonoBehaviour
    {
        public const int BackgroundOrder = 0;
        public const int CellOrder = 1;
        public const int HighlightOrder = 2;
        public const int JellyOrder = 10;
        public const int GhostOrder = 20;
        public const int DraggedOrder = 100;

        [SerializeField] private SpriteRenderer _background;
        [SerializeField] private SpriteRenderer _cellPrefab;
        [SerializeField] private SpriteRenderer _highlight;
        [SerializeField] private JellyView _jellyPrefab;
        [SerializeField] private Transform _jellyRoot;

        private readonly Stack<JellyView> _pool = new Stack<JellyView>();
        private readonly List<SpriteRenderer> _cells = new List<SpriteRenderer>();
        private JellyView[] _views;
        private JellyView _ghost;
        private JellySkin _skin;

        public BoardLayout Layout { get; private set; }

        public void Build(Board board, BoardLayout layout, JellySkin skin)
        {
            _skin = skin;
            Layout = layout;
            _views = new JellyView[board.CellCount];

            float padding = layout.CellSize * 0.18f;
            _background.sprite = skin.RoundedSquare;
            _background.drawMode = SpriteDrawMode.Sliced;
            _background.color = skin.BoardColor;
            _background.size = layout.Bounds.size + Vector2.one * padding * 2f;
            _background.transform.position = layout.Bounds.center;
            _background.sortingOrder = BackgroundOrder;

            float cellSize = layout.CellSize * (1f - 2f * skin.CellPadding);
            for (int y = 0; y < board.Rows; y++)
            {
                for (int x = 0; x < board.Columns; x++)
                {
                    SpriteRenderer cell = Instantiate(_cellPrefab, transform);
                    cell.name = $"Cell {x},{y}";
                    cell.sprite = skin.RoundedSquare;
                    cell.drawMode = SpriteDrawMode.Sliced;
                    cell.size = new Vector2(cellSize, cellSize);
                    cell.color = skin.CellColor;
                    cell.sortingOrder = CellOrder;
                    cell.transform.position = layout.CellCenter(new Cell(x, y));
                    _cells.Add(cell);

                    Cell at = new Cell(x, y);
                    if (board.HasJelly(at))
                    {
                        JellyView view = Spawn(board.Get(at), layout.CellSize);
                        view.transform.position = layout.CellCenter(at);
                        view.SetSortingOrder(JellyOrder);
                        _views[Index(at)] = view;
                    }
                }
            }

            _highlight.sprite = skin.RoundedSquare;
            _highlight.drawMode = SpriteDrawMode.Sliced;
            _highlight.size = new Vector2(cellSize, cellSize);
            _highlight.color = skin.HighlightColor;
            _highlight.sortingOrder = HighlightOrder;
            _highlight.gameObject.SetActive(false);

            _ghost = Spawn(Jelly.Empty, layout.CellSize);
            _ghost.name = "Ghost";
            _ghost.SetSortingOrder(GhostOrder);
            _ghost.gameObject.SetActive(false);
        }

        // Highlights the cell a jelly would land on, with a faded copy of the jelly in it.
        public void ShowLanding(Cell cell, Jelly jelly)
        {
            Vector3 center = Layout.CellCenter(cell);
            _highlight.transform.position = center;
            _highlight.gameObject.SetActive(true);

            if (!_ghost.gameObject.activeSelf || _ghost.Jelly != jelly)
            {
                _ghost.gameObject.SetActive(true);
                _ghost.Show(jelly, Layout.CellSize);
                _ghost.SetAlpha(_skin.GhostAlpha);
            }

            _ghost.transform.position = center;
        }

        public void HideLanding()
        {
            _highlight.gameObject.SetActive(false);
            _ghost.gameObject.SetActive(false);
        }

        public JellyView Spawn(Jelly jelly, float size)
        {
            JellyView view = _pool.Count > 0 ? _pool.Pop() : CreateView();
            view.gameObject.SetActive(true);
            view.SetAlpha(1f);
            view.Show(jelly, size);
            return view;
        }

        public void Release(JellyView view)
        {
            view.Show(Jelly.Empty, view.Size);
            view.gameObject.SetActive(false);
            _pool.Push(view);
        }

        // Plays a move: the dropped view (wherever it is now) slides into its cell, then each round of
        // the chain plays as blasts, then expands and removals, then falls. The board's own bookkeeping
        // of which view sits where is updated as the animation is built, in the same order.
        public Sequence PlayMove(MoveRecord record, JellyView dropped)
        {
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            HideLanding();

            Vector3 landing = Layout.CellCenter(record.Placed);
            dropped.SetSortingOrder(JellyOrder);
            _views[Index(record.Placed)] = dropped;
            sequence.Append(dropped.transform.DOMove(landing, _skin.DropSeconds).SetEase(Ease.InQuad));
            sequence.Append(dropped.transform.DOPunchScale(new Vector3(0.12f, -0.12f, 0f), 0.18f, 6, 0.6f));

            for (int r = 0; r < record.RoundCount; r++)
            {
                PlayRound(sequence, record.GetRound(r));
            }

            return sequence;
        }

        private void PlayRound(Sequence sequence, ResolveRound round)
        {
            float start = sequence.Duration(false);
            foreach (PieceBlast blast in round.Blasts)
            {
                sequence.Insert(start, ViewAt(blast.Cell).Blast(blast.Color));
            }

            float afterBlast = start + _skin.BlastSeconds;
            foreach (Cell cleared in round.Cleared)
            {
                JellyView view = ViewAt(cleared);
                _views[Index(cleared)] = null;
                sequence.Insert(afterBlast, view.Vanish());
                sequence.InsertCallback(afterBlast + _skin.BlastSeconds * 0.5f, () => Release(view));
            }

            foreach (JellyExpand expand in round.Expands)
            {
                sequence.Insert(afterBlast, ViewAt(expand.Cell).ExpandTo(expand.After));
            }

            float afterExpand = afterBlast + _skin.ExpandSeconds;
            foreach (JellyFall fall in round.Falls)
            {
                JellyView view = ViewAt(fall.From);
                _views[Index(fall.From)] = null;
                _views[Index(fall.To)] = view;

                float seconds = _skin.FallSecondsPerCell * (fall.From.Y - fall.To.Y) + 0.12f;
                sequence.Insert(afterExpand, view.transform.DOMove(Layout.CellCenter(fall.To), seconds).SetEase(Ease.OutBounce));
            }
        }

        private JellyView ViewAt(Cell cell) => _views[Index(cell)];

        private int Index(Cell cell) => cell.Y * Layout.Columns + cell.X;

        private JellyView CreateView()
        {
            JellyView view = Instantiate(_jellyPrefab, _jellyRoot);
            view.Init(_skin);
            return view;
        }
    }
}
