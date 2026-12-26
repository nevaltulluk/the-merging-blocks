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
        private SpriteRenderer _landingRing;
        private Cell _landingCell;
        private SpriteRenderer _beam;
        private JellySkin _skin;
        // Rounds run in sequence. Only simultaneous, disconnected matches need separate skins.
        private readonly List<JellyJoin> _joins = new List<JellyJoin>();
        private readonly List<int> _group = new List<int>();
        private bool[] _visited = System.Array.Empty<bool>();

        // Pick the audience just once, before PlayMove rearranges _views for the entire chain.
        private readonly (JellyView view, SpriteRenderer piece, float rank)[] _watchers =
            new (JellyView, SpriteRenderer, float)[4];
        private int _watcherCount;
        private Transform _watched;
        private float _openness;

        internal void Watch(JellyView target)
        {
            StopWatching();
            _watched = target.transform;
            int limit = Layout.Columns > 4 ? _watchers.Length : 3;
            foreach (JellyView view in _views)
            {
                if (view == null) continue;
                SpriteRenderer piece = view.Watcher();
                if (piece == null) continue;

                // Favour big faces near the top of the stack.
                float rank = view.transform.position.y + piece.size.x * 2f + piece.size.y;
                int at = 0;
                while (at < _watcherCount && _watchers[at].rank >= rank) at++;
                if (at == limit) continue;
                _watcherCount = Mathf.Min(_watcherCount + 1, limit);
                for (int i = _watcherCount - 1; i > at; i--) _watchers[i] = _watchers[i - 1];
                _watchers[at] = (view, piece, rank);
            }
        }

        private void LateUpdate()
        {
            if (_watcherCount == 0) return;
            _openness = Mathf.MoveTowards(_openness, 1f, Time.deltaTime * 12f);
            for (int i = 0; i < _watcherCount; i++)
            {
                var watcher = _watchers[i];
                Vector2 delta = _watched.position - watcher.piece.transform.position;
                Vector2 gaze = Vector2.ClampMagnitude(delta / (Layout.CellSize * 0.5f), 1f);
                watcher.view.SetGaze(watcher.piece, gaze, _openness);
            }
        }

        internal void StopWatching()
        {
            for (int i = 0; i < _watcherCount; i++)
            {
                var watcher = _watchers[i];
                if (watcher.piece != null)
                    watcher.view.SetGaze(watcher.piece, Vector2.zero, 0f);
                _watchers[i] = default;
            }
            _watcherCount = 0;
            _watched = null;
            _openness = 0f;
        }

        private void OnDestroy()
        {
            foreach (var join in _joins) join.Dispose();
        }

        private void HideJoins()
        {
            foreach (var join in _joins) join.Hide();
        }

        public BoardLayout Layout { get; private set; }

        public JellySkin Skin => _skin;

        public void Build(Board board, BoardLayout layout, JellySkin skin)
        {
            _skin = skin;
            Layout = layout;
            _views = new JellyView[board.CellCount];

            float padding = layout.CellSize * skin.BoardPadding;
            _background.sprite = skin.BoardFrame;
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
                    cell.sprite = skin.CellInset;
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
                        view.SetIce(board.IceAt(at));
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

            _landingRing = CreateGuide("Landing Ring", GuideSprites.Ring(layout.CellSize * skin.LandingRingWidth));
            _landingRing.drawMode = SpriteDrawMode.Sliced;
            _landingRing.size = new Vector2(cellSize, cellSize);
            _landingRing.color = skin.LandingRingColor;
            _landingRing.sortingOrder = GhostOrder + 5;

            _beam = CreateGuide("Drop Beam", GuideSprites.Beam);
            _beam.color = skin.BeamColor;
            _beam.sortingOrder = HighlightOrder;

            _ghost = Spawn(Jelly.Empty, layout.CellSize);
            _ghost.name = "Ghost";
            _ghost.SetSortingOrder(GhostOrder);
            _ghost.gameObject.SetActive(false);
        }

        // Highlights the cell a jelly would land on, with a faded copy of the jelly in it (grey, if the
        // jelly is still hidden).
        public void ShowLanding(Cell cell, Jelly jelly, bool hidden = false)
        {
            Vector3 center = Layout.CellCenter(cell);
            _highlight.transform.position = center;
            _highlight.gameObject.SetActive(true);

            if (!_ghost.gameObject.activeSelf || _ghost.Jelly != jelly || _ghost.IsHidden != hidden)
            {
                _ghost.gameObject.SetActive(true);
                _ghost.Show(jelly, Layout.CellSize);
                _ghost.SetHidden(hidden);
                _ghost.SetAlpha(_skin.GhostAlpha);
            }

            _ghost.transform.position = center;
            Transform ring = _landingRing.transform;
            ring.position = center;
            // The ring closes onto each new cell, so the change of column is seen, not just found.
            if (!_landingRing.gameObject.activeSelf || _landingCell != cell)
            {
                _landingCell = cell;
                _landingRing.gameObject.SetActive(true);
                ring.DOKill();
                ring.localScale = Vector3.one * 1.16f;
                ring.DOScale(1f, 0.12f).SetEase(Ease.OutQuad).SetLink(_landingRing.gameObject);
            }

            _beam.gameObject.SetActive(false);
        }

        // A fading beam from a dragged jelly's bottom edge (`fromY`) down to the landing cell, so the
        // column it will fall down is plain. Call after ShowLanding.
        public void ShowBeam(Cell cell, float fromY)
        {
            Vector3 center = Layout.CellCenter(cell);
            float bottom = center.y + Layout.CellSize * 0.5f;
            float height = fromY - bottom;
            if (height <= 0f)
            {
                _beam.gameObject.SetActive(false);
                return;
            }

            float width = Layout.CellSize * _skin.BeamWidth;
            _beam.transform.position = new Vector3(center.x, fromY, 0f);
            _beam.transform.localScale = new Vector3(width, height, 1f);
            _beam.gameObject.SetActive(true);
        }

        public void HideLanding()
        {
            _highlight.gameObject.SetActive(false);
            _ghost.gameObject.SetActive(false);
            _landingRing.gameObject.SetActive(false);
            _beam.gameObject.SetActive(false);
        }

        private SpriteRenderer CreateGuide(string name, Sprite sprite)
        {
            GameObject guide = new GameObject(name);
            guide.transform.SetParent(transform, false);
            guide.SetActive(false);
            SpriteRenderer renderer = guide.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            return renderer;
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

        // Plays a move: the dropped view (wherever it is now) stretches into its cell and squashes on
        // landing, then each round of the chain plays as blasts, then expands and removals, then falls.
        // The board's own bookkeeping of which view sits where is updated as the animation is built, in
        // the same order. `effects` hears about each moment as it plays.
        public Sequence PlayMove(MoveRecord record, JellyView dropped, IMoveEffects effects = null)
        {
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.OnKill(() =>
            {
                StopWatching();
                HideJoins();
            });
            HideLanding();
            effects?.MoveStarted(record.RoundCount);

            Vector3 landing = Layout.CellCenter(record.Placed);
            dropped.SetSortingOrder(JellyOrder);
            dropped.transform.DOKill();
            dropped.SetSize(Layout.CellSize);
            _views[Index(record.Placed)] = dropped;
            // Falling takes the square root of the distance, as it does in life, and lands as hard.
            float cells = Mathf.Abs(dropped.transform.position.y - landing.y) / Layout.CellSize;
            float weight = Mathf.Clamp(Mathf.Sqrt(cells / 3f), 0.75f, 1.6f);
            float dropSeconds = _skin.DropSeconds * weight;
            // It lines up with the column first, then falls straight down it.
            sequence.Append(dropped.transform.DOMoveY(landing.y, dropSeconds).SetEase(Ease.InQuad));
            sequence.Join(dropped.transform.DOMoveX(landing.x, dropSeconds * 0.5f).SetEase(Ease.OutQuad));
            sequence.Join(dropped.Stretch(_skin.DropStretch * weight, dropSeconds));
            sequence.Join(dropped.Settle(dropSeconds));
            sequence.AppendCallback(StopWatching);
            if (effects != null)
            {
                sequence.AppendCallback(() => effects.Landed(landing));
            }

            // The chain starts while the landing wobble settles, so it does not feel like a wait. A
            // hidden jelly shows its colors as it lands, and the chain waits for that.
            float squashStart = sequence.Duration(false);
            // The jelly it lands on gives a little under it.
            Cell under = record.Placed.Step(Direction.Down);
            float squash = _skin.LandSquash * weight;
            float give = under.Y >= 0 && ViewAt(under) != null ? squash * 0.5f : 0f;
            sequence.Append(dropped.Squash(squash, _skin.SquashSeconds, give));
            if (give > 0f)
            {
                sequence.Insert(squashStart, ViewAt(under).Squash(give, _skin.SquashSeconds));
            }

            float chainStart = squashStart + _skin.SquashSeconds * 0.45f;
            if (dropped.IsHidden)
            {
                sequence.Insert(squashStart, dropped.Reveal());
                if (effects != null)
                {
                    sequence.InsertCallback(squashStart, () => effects.Uncovered(landing));
                }

                chainStart = Mathf.Max(chainStart, squashStart + _skin.RevealSeconds);
            }

            for (int r = 0; r < record.RoundCount; r++)
            {
                bool finish = r == record.RoundCount - 1 && record.RoundCount >= _skin.SettleFromChain;
                chainStart = PlayRound(sequence, record.GetRound(r), r, chainStart, effects, finish);
            }

            return sequence;
        }

        // Builds one round from `start`, and returns when it ends.
        private float PlayRound(Sequence sequence, ResolveRound round, int index, float start, IMoveEffects effects,
            bool finish)
        {
            int blasts = round.Blasts.Count;
            bool fuse = _skin.JoinShader != null && _skin.JoinShader.isSupported;
            float duration = fuse ? _skin.JoinSeconds(index) : _skin.BlastSeconds;
            float popAt = start + duration * (fuse ? JellyJoin.Snap : 0.5f);
            if (effects != null)
                sequence.InsertCallback(fuse ? popAt : start, () => effects.RoundStarted(index, blasts));

            if (fuse)
                PlayJoins(sequence, round, index, start, duration, effects, finish);
            else
                PlaySeparateBlasts(sequence, round, index, start, popAt, effects);

            float afterBlast = start + duration;
            foreach (Cell cleared in round.Cleared)
            {
                JellyView view = ViewAt(cleared);
                _views[Index(cleared)] = null;
                sequence.Insert(afterBlast, view.Vanish());
                sequence.InsertCallback(afterBlast + _skin.BlastSeconds * 0.5f, () => Release(view));
            }

            // The space opens at the snap. Let the survivors push into it immediately.
            float expandAt = fuse ? popAt : afterBlast;
            foreach (JellyExpand expand in round.Expands)
            {
                sequence.Insert(expandAt, ViewAt(expand.Cell).ExpandTo(expand.After));
            }

            // Ice cracks as the blasts next to it pop.
            float crackAt = popAt;
            foreach (IceCrack crack in round.Cracks)
            {
                JellyView view = ViewAt(crack.Cell);
                sequence.Insert(crackAt, view.Crack(crack.LayersLeft));
                if (effects != null)
                {
                    Vector3 position = Layout.CellCenter(crack.Cell);
                    Color color = _skin.IceColor(crack.LayersLeft + 1);
                    bool thawed = crack.LayersLeft == 0;
                    sequence.InsertCallback(crackAt, () => effects.Cracked(position, color, thawed));
                }
            }

            float afterCracks = round.Cracks.Count > 0 ? crackAt + _skin.CrackSeconds : 0f;
            float afterExpand = Mathf.Max(afterBlast + _skin.ExpandSeconds, afterCracks);
            float end = afterExpand;
            float firstLanding = float.MaxValue;
            foreach (JellyFall fall in round.Falls)
            {
                JellyView view = ViewAt(fall.From);
                _views[Index(fall.From)] = null;
                _views[Index(fall.To)] = view;

                // Stretches as it speeds up, squashes when it lands.
                float seconds = _skin.FallSecondsPerCell * (fall.From.Y - fall.To.Y) + 0.1f;
                float landed = afterExpand + seconds;
                sequence.Insert(afterExpand, view.transform.DOMove(Layout.CellCenter(fall.To), seconds).SetEase(Ease.InQuad));
                sequence.Insert(afterExpand, view.Stretch(_skin.FallStretch, seconds));
                sequence.Insert(landed, view.Squash(_skin.FallSquash, _skin.SquashSeconds));
                firstLanding = Mathf.Min(firstLanding, landed);
                end = Mathf.Max(end, landed + _skin.SquashSeconds * 0.45f);
            }

            if (effects != null && round.Falls.Count > 0)
            {
                sequence.InsertCallback(firstLanding, effects.Fell);
            }

            if (finish)
            {
                PlaySettle(sequence, round, popAt);
            }

            return end;
        }

        // The last pop of a long chain goes through the whole board: every stack gives under it, the
        // nearest first. A stack closes up as one piece, each jelly sinking with those below it. Stacks
        // with a jelly falling in this round are left alone; that one squashes as it lands.
        private void PlaySettle(Sequence sequence, ResolveRound round, float at)
        {
            float center = 0f;
            foreach (PieceBlast blast in round.Blasts)
            {
                center += (float)blast.Cell.X / round.Blasts.Count;
            }

            for (int x = 0; x < Layout.Columns; x++)
            {
                int height = 0;
                while (height < Layout.Rows && ViewAt(new Cell(x, height)) != null)
                {
                    height++;
                }

                if (height == 0 || FallsInColumn(round, x))
                {
                    continue;
                }

                // Shared out, so a tall stack drops a little further than a low one but not many times.
                float distance = Mathf.Abs(x - center);
                float each = _skin.SettleSquash / Mathf.Sqrt(height) / (1f + distance * 0.12f);
                for (int y = 0; y < height; y++)
                {
                    sequence.Insert(at + distance * _skin.SettleDelayPerCell,
                        ViewAt(new Cell(x, y)).Squash(each, _skin.SquashSeconds, each * y));
                }
            }
        }

        private static bool FallsInColumn(ResolveRound round, int column)
        {
            foreach (JellyFall fall in round.Falls)
            {
                if (fall.To.X == column)
                {
                    return true;
                }
            }

            return false;
        }

        // Group only the pieces already selected by the resolver. Equal colours separated by
        // a gap or a diagonal get independent centres, even when they clear in the same frame.
        private void PlayJoins(Sequence sequence, ResolveRound round, int index,
            float start, float duration, IMoveEffects effects, bool finish)
        {
            var blasts = round.Blasts;
            if (_visited.Length < blasts.Count) _visited = new bool[blasts.Count];
            System.Array.Clear(_visited, 0, blasts.Count);
            int slot = 0;
            for (int seed = 0; seed < blasts.Count; seed++)
            {
                if (_visited[seed]) continue;
                _group.Clear();
                _group.Add(seed);
                _visited[seed] = true;
                for (int cursor = 0; cursor < _group.Count; cursor++)
                {
                    var source = blasts[_group[cursor]];
                    for (int i = seed + 1; i < blasts.Count; i++)
                    {
                        if (_visited[i] || !Connected(source, blasts[i])) continue;
                        _visited[i] = true;
                        _group.Add(i);
                    }
                }

                if (slot == _joins.Count) _joins.Add(new JellyJoin(transform, _skin.JoinShader, slot));
                // The entire chain is scheduled before playback. Capture sprite references now,
                // and let the surface sample their positions after any falls or reveals.
                var pieces = new SpriteRenderer[_group.Count];
                for (int i = 0; i < pieces.Length; i++)
                {
                    var blast = blasts[_group[i]];
                    pieces[i] = ViewAt(blast.Cell).TakeForJoin(blast.Color);
                }

                JellyColor color = blasts[seed].Color;
                sequence.Insert(start, _joins[slot++].Play(pieces, Layout.CellSize, duration, _skin.ExpandSeconds, index, finish,
                    position => effects?.Blasted(position, _skin.ColorOf(color), color.Index, index, true)));
            }
        }

        private static bool Connected(PieceBlast a, PieceBlast b)
        {
            if (a.Color != b.Color) return false;
            foreach (Direction side in Directions.All)
                if (a.Cell.Step(side) == b.Cell) return Touches(a.Quarters, b.Quarters, side);
            return false;
        }

        private void PlaySeparateBlasts(Sequence sequence, ResolveRound round, int index,
            float start, float popAt, IMoveEffects effects)
        {
            foreach (PieceBlast blast in round.Blasts)
            {
                JellyView view = ViewAt(blast.Cell);
                Vector2 toward = MatchDirection(round, blast);
                if (effects != null && view.TryGetPiece(blast.Color, out Transform piece))
                {
                    Color color = _skin.ColorOf(blast.Color);
                    int colorIndex = blast.Color.Index;
                    sequence.InsertCallback(popAt,
                        () => effects.Blasted(piece.position, color, colorIndex, index));
                }

                sequence.Insert(start, view.Blast(blast.Color, toward));
            }
        }

        // Which way a blasting piece reaches: one unit toward each neighbour whose piece of the same
        // color blasts in this round and touches it across their shared edge.
        private static Vector2 MatchDirection(ResolveRound round, PieceBlast blast)
        {
            Vector2 toward = Vector2.zero;
            foreach (Direction side in Directions.All)
            {
                Cell next = blast.Cell.Step(side);
                foreach (PieceBlast other in round.Blasts)
                {
                    if (other.Cell != next || other.Color != blast.Color || !Touches(blast.Quarters, other.Quarters, side))
                    {
                        continue;
                    }

                    toward += new Vector2(next.X - blast.Cell.X, next.Y - blast.Cell.Y);
                    break;
                }
            }

            return toward;
        }

        private static bool Touches(QuarterMask mine, QuarterMask theirs, Direction side)
        {
            for (int i = 0; i < Quarters.Count; i++)
            {
                Quarter quarter = (Quarter)i;
                if (mine.Contains(quarter) && Quarters.Edge(side).Contains(quarter) && theirs.Contains(quarter.Across(side)))
                {
                    return true;
                }
            }

            return false;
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
