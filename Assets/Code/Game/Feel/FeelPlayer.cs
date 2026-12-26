using System;
using System.Collections.Generic;
using DG.Tweening;
using MergingBlocks.Game.Play;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace MergingBlocks.Game.Feel
{
    // Plays the feedback for what happens on the board: sounds, a splash of jelly, a chain
    // count stamped on the spot that popped, a thump of the camera on big chains, and a buzz on phones. Its
    // objects are made on first use, under the board, so they go with the scene.
    public sealed class FeelPlayer : IMoveEffects, IDisposable
    {
        private const int Voices = 8;
        private const int PopsPerRound = 3;
        private const int ParticleOrder = 250;
        private const int ComboOrder = 300;

        // Where a sheet of ice breaks, as fractions of its width and height: uneven, straight cuts.
        private static readonly float[] IceCutsX = { 0f, 0.3f, 0.64f, 1f };
        private static readonly float[] IceCutsY = { 0f, 0.38f, 0.7f, 1f };

        private readonly GameFeel _feel;
        private readonly BoardView _board;
        private readonly Camera _camera;
        private readonly Stack<SpriteRenderer> _particles = new Stack<SpriteRenderer>();

        private Sprite[] _shards;
        private Transform _root;
        private AudioSource[] _voices;
        private int _nextVoice;
        private int _popsThisRound;
        private int _thumpsThisMove;
        private int _roundsThisMove;
        private int _countedRound;

        private TextMeshPro _combo;
        private Sequence _comboTween;
        private Tween _thump;
        private Vector3 _cameraHome;

        public FeelPlayer(GameFeel feel, BoardView board, Camera camera)
        {
            _feel = feel;
            _board = board;
            _camera = camera;
        }

        public void PickedUp()
        {
            // A fast second pickup should never have to drag through the previous score.
            _comboTween?.Kill();
            if (_combo != null) _combo.gameObject.SetActive(false);
            Play(_feel.Pickup, 1f);
        }

        // A quiet tick each time the held jelly moves over another column.
        public void Aimed() => Play(_feel.Pickup, 1.4f, 0.25f);

        public void PutBack() => Play(_feel.PutBack, 1f);

        public void MoveStarted(int rounds)
        {
            _countedRound = -1;
            _roundsThisMove = rounds;
            _thumpsThisMove = 0;
        }

        // The last link of a long chain: everything about it is bigger, so the chain ends on a hit.
        private bool IsFinish(int round) => round + 1 == _roundsThisMove && _roundsThisMove >= _feel.FinishFromChain;

        public void Landed(Vector3 position) => Play(_feel.Land, 1f);

        public void Fell() => Play(_feel.Land, 0.9f, 0.6f);

        public void RoundStarted(int round, int blasts)
        {
            _popsThisRound = 0;
            int chain = round + 1;
            if (chain >= 2)
            {
                Play(_feel.Combo, _feel.ChainPitch(round));
            }

            if (IsFinish(round))
            {
                Thump(_feel.FinishStrength);
                // A fifth over the last note, on a low hit, so the tune ends on a chord.
                Play(_feel.Combo, _feel.ChainPitch(round) * 1.5f, 0.6f);
                Play(_feel.Land, 0.6f);
            }
            else if (chain >= _feel.ShakeFromChain)
            {
                // Grows gently with the chain up to a low cap, and each one after the first is held
                // back a little, so the finish is the one that stands out.
                float grown = _feel.ShakeStrength * (1f + _feel.ShakeGrowth * (chain - _feel.ShakeFromChain));
                Thump(Mathf.Min(_feel.ShakeMaxStrength, grown) * Mathf.Pow(_feel.ShakeRepeatFalloff, _thumpsThisMove++));
            }

            if (_feel.Haptics && chain >= _feel.HapticsFromChain)
            {
                Haptics.Pulse();
            }
        }

        public void Blasted(Vector3 position, Color color, int colorIndex, int round, bool sharedSurface = false)
        {
            if (!sharedSurface)
                Burst(position, color, IsFinish(round) && round != _countedRound ? 1.35f : 1f);

            // One count per link, on the first pop.
            if (round != _countedRound)
            {
                _countedRound = round;
                if (round > 0)
                {
                    ShowCount(position, round + 1, color, IsFinish(round));
                }
            }

            // A round can pop many pieces at the same moment; a few voices say it, more just clip.
            if (_popsThisRound++ < PopsPerRound)
            {
                Play(_feel.Pop, _feel.ChainPitch(round));
            }
        }

        // The landing knocks the cover off: it is thrown up in one piece, turning over, and drops away.
        public void Uncovered(Vector3 position)
        {
            Sprite cover = _board.Skin.HiddenOverlay;
            if (cover == null)
            {
                return;
            }

            float cell = _board.Layout.CellSize;
            float side = Random.value < 0.5f ? -1f : 1f;
            float scale = cell * (1f - 2f * _board.Skin.JellyPadding) / cover.bounds.size.x;
            Fling(cover, Color.white, position, scale, new Vector3(side * 0.35f, 1f, 0f) * _feel.CoverSpeed * cell,
                -side * 260f, _feel.CoverSeconds);
            Play(_feel.Pop, 1.6f, 0.5f);
        }

        // The last layer breaks the whole sheet apart; one before it only loses its corners. The last
        // sounds like a pop, a bit higher.
        public void Cracked(Vector3 position, Color color, bool thawed)
        {
            color.a = 1f;
            Shatter(position, color, thawed);
            if (thawed && _popsThisRound++ < PopsPerRound)
            {
                Play(_feel.Pop, 1.4f);
            }
        }

        public void LevelEnded(bool won)
        {
            Play(won ? _feel.Win : _feel.Lose, 1f);
            if (_feel.Haptics)
            {
                Haptics.Pulse();
            }
        }

        public void Dispose()
        {
            _thump?.Kill();
            _comboTween?.Kill();
            if (_shards != null)
            {
                foreach (Sprite shard in _shards)
                {
                    Object.Destroy(shard);
                }
            }
        }

        private void Play(AudioClip clip, float pitch, float volume = 1f)
        {
            if (clip == null)
            {
                return;
            }

            EnsureRoot();
            AudioSource voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % Voices;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, _feel.Volume * volume);
        }

        private void Burst(Vector3 position, Color color, float power)
        {
            if (_feel.Particle == null || _feel.BurstCount == 0)
            {
                return;
            }

            EnsureRoot();
            float cell = _board.Layout.CellSize;
            float scale = _feel.ParticleSize * cell / Mathf.Max(0.01f, _feel.Particle.bounds.size.x);
            float seconds = _feel.BurstSeconds;
            float drag = _feel.BurstDrag;
            float gravity = _feel.BurstGravity * cell;
            for (int i = 0; i < _feel.BurstCount; i++)
            {
                SpriteRenderer dot = TakeParticle(_feel.Particle);
                dot.color = color;
                dot.transform.position = position;
                dot.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
                dot.transform.localScale = Vector3.one * scale * Random.Range(0.5f, 1.25f);

                // Out in a ring, a little more upward than down, fast at first and slowed by drag
                // (so it would stop after BurstRadius cells), while gravity pulls it down.
                float angle = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / _feel.BurstCount;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) + 0.35f, 0f).normalized;
                Vector3 velocity = direction * _feel.BurstRadius * power * cell * drag * Random.Range(0.55f, 1f);
                Transform transform = dot.transform;

                DOTween.Sequence()
                    .Join(DOVirtual.Float(0f, seconds, seconds, t =>
                    {
                        // Linear drag with gravity, solved exactly, so the frame rate does not matter.
                        float slowed = (1f - Mathf.Exp(-drag * t)) / drag;
                        float fall = gravity * (t - slowed) / drag;
                        transform.position = position + velocity * slowed + Vector3.down * fall;
                    }).SetEase(Ease.Linear))
                    .Join(transform.DOScale(0f, seconds).SetEase(Ease.InQuad))
                    .OnComplete(() => ReturnParticle(dot))
                    .SetLink(dot.gameObject);
            }
        }

        private void Shatter(Vector3 position, Color color, bool whole)
        {
            JellySkin skin = _board.Skin;
            _shards ??= Cut(skin.IceOverlay);
            float cell = _board.Layout.CellSize;
            float width = cell * (1f - 2f * skin.JellyPadding + 2f * skin.IceOverhang);
            float scale = width / skin.IceOverlay.bounds.size.x;
            int columns = IceCutsX.Length - 1;
            int rows = IceCutsY.Length - 1;
            for (int i = 0; i < _shards.Length; i++)
            {
                int x = i % columns;
                int y = i / columns;
                bool corner = (x == 0 || x == columns - 1) && (y == 0 || y == rows - 1);
                if (!whole && !corner)
                {
                    continue;
                }

                // Each piece starts exactly where it was in the sheet and leaves the middle.
                Vector3 offset = new Vector3((IceCutsX[x] + IceCutsX[x + 1]) * 0.5f - 0.5f,
                    (IceCutsY[y] + IceCutsY[y + 1]) * 0.5f - 0.5f, 0f);
                Vector3 velocity = (offset * 2.2f + Vector3.up * 0.55f) * Random.Range(0.8f, 1.25f);
                Fling(_shards[i], color, position + offset * width, whole ? scale : scale * 0.6f,
                    velocity * _feel.ShardSpeed * cell, Random.Range(-240f, 240f), _feel.ShardSeconds);
            }
        }

        private static Sprite[] Cut(Sprite sheet)
        {
            Rect rect = sheet.textureRect;
            int columns = IceCutsX.Length - 1;
            Sprite[] pieces = new Sprite[columns * (IceCutsY.Length - 1)];
            for (int i = 0; i < pieces.Length; i++)
            {
                int x = i % columns;
                int y = i / columns;
                Rect piece = Rect.MinMaxRect(rect.x + rect.width * IceCutsX[x], rect.y + rect.height * IceCutsY[y],
                    rect.x + rect.width * IceCutsX[x + 1], rect.y + rect.height * IceCutsY[y + 1]);
                pieces[i] = Sprite.Create(sheet.texture, piece, new Vector2(0.5f, 0.5f), sheet.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect);
            }

            return pieces;
        }

        // Throws one piece from where it is: it turns, falls, and shrinks away over its last part.
        private void Fling(Sprite sprite, Color color, Vector3 from, float scale, Vector3 velocity, float spin,
            float seconds)
        {
            EnsureRoot();
            SpriteRenderer piece = TakeParticle(sprite);
            piece.color = color;
            Transform transform = piece.transform;
            float gravity = _feel.PieceGravity * _board.Layout.CellSize;

            void Place(float t)
            {
                float time = t * seconds;
                transform.position = from + velocity * time + Vector3.down * (0.5f * gravity * time * time);
                transform.rotation = Quaternion.Euler(0f, 0f, spin * time);
                transform.localScale = Vector3.one * (scale * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t))));
            }

            // The tween first runs next frame; until then a reused piece would show where it last was.
            Place(0f);
            DOVirtual.Float(0f, 1f, seconds, Place)
                .SetEase(Ease.Linear)
                .OnComplete(() => ReturnParticle(piece))
                .SetLink(piece.gameObject);
        }

        // Reuse one label. A new link interrupts the old one instead of stacking numbers.
        private void ShowCount(Vector3 pop, int chain, Color color, bool finish)
        {
            EnsureRoot();
            if (_combo == null) CreateCount();
            _comboTween?.Kill();
            _combo.gameObject.SetActive(true);
            _combo.text = $"<size=72%>×</size><space=-0.014em>{chain}";
            _combo.color = Color.Lerp(color, new Color(0.05f, 0.02f, 0.22f), 0.14f);

            float cell = _board.Layout.CellSize;
            float size = cell * _feel.ChainCountSize(chain) * (finish ? _feel.FinishCountScale : 1f);
            float seconds = _feel.ChainCountSeconds * (finish ? _feel.FinishCountHold : 1f);

            // Rise from the seam. Keep the type and its overshoot inside the grid at every edge.
            Rect bounds = _board.Layout.Bounds;
            float marginX = Mathf.Min(bounds.width * 0.5f, size * (chain < 10 ? 0.5f : 0.78f));
            float marginY = Mathf.Min(bounds.height * 0.5f, size * 0.42f);
            float x = Mathf.Clamp(pop.x, bounds.xMin + marginX, bounds.xMax - marginX);
            float y = Mathf.Clamp(pop.y, bounds.yMin + marginY, bounds.yMax - marginY);
            float endY = Mathf.Min(y + cell * 0.46f, bounds.yMax - marginY);

            Transform count = _combo.transform;
            count.position = new Vector3(x, y, 0f);
            count.localScale = Vector3.one * (size * 0.42f);
            count.localRotation = Quaternion.Euler(0f, 0f, 5f);
            _comboTween = DOTween.Sequence()
                .Append(count.DOScale(size, Mathf.Min(0.11f, seconds * 0.4f)).SetEase(Ease.OutBack, 1.6f))
                .Join(count.DOMoveY(endY, seconds).SetEase(Ease.OutQuad))
                .Insert(seconds * 0.72f, count.DOScale(0f, seconds * 0.28f).SetEase(Ease.InQuad))
                .OnComplete(() => count.gameObject.SetActive(false))
                .SetLink(count.gameObject);
        }

        // The camera jumps up, which knocks the board down, and it springs back past its place once.
        private void Thump(float strength)
        {
            Transform camera = _camera.transform;
            if (_thump == null || !_thump.IsActive())
            {
                _cameraHome = camera.position;
            }

            _thump?.Kill();
            Vector3 home = _cameraHome;
            camera.position = home;
            float seconds = _feel.ShakeSeconds;
            _thump = DOTween.Sequence()
                .Append(camera.DOMoveY(home.y + strength, seconds * 0.16f).SetEase(Ease.OutQuad))
                .Append(camera.DOMoveY(home.y - strength * 0.22f, seconds * 0.44f).SetEase(Ease.InOutQuad))
                .Append(camera.DOMoveY(home.y, seconds * 0.4f).SetEase(Ease.InOutQuad))
                .OnKill(() =>
                {
                    // A scene change can destroy the camera before the thump is over.
                    if (camera != null) camera.position = home;
                })
                .SetLink(camera.gameObject);
        }

        private void EnsureRoot()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("Feel").transform;
            _root.SetParent(_board.transform, false);
            _root.position = Vector3.zero;

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = _root.gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }

            // Sound needs a listener; the scene camera is the natural place for one.
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private void CreateCount()
        {
            _combo = new GameObject("Chain count").AddComponent<TextMeshPro>();
            _combo.transform.SetParent(_root, false);
            if (_feel.ComboFont != null) _combo.font = _feel.ComboFont;
            if (_feel.ChainCountMaterial != null) _combo.fontSharedMaterial = _feel.ChainCountMaterial;
            _combo.alignment = TextAlignmentOptions.MidlineGeoAligned;
            _combo.textWrappingMode = TextWrappingModes.NoWrap;
            _combo.rectTransform.sizeDelta = new Vector2(3f, 1.5f);
            _combo.fontSize = 7.5f;
            _combo.sortingOrder = ComboOrder;
        }

        private SpriteRenderer TakeParticle(Sprite sprite)
        {
            SpriteRenderer dot;
            if (_particles.Count > 0)
            {
                dot = _particles.Pop();
            }
            else
            {
                dot = new GameObject("Particle").AddComponent<SpriteRenderer>();
                dot.transform.SetParent(_root, false);
                dot.sortingOrder = ParticleOrder;
            }

            dot.sprite = sprite;
            dot.gameObject.SetActive(true);
            return dot;
        }

        private void ReturnParticle(SpriteRenderer dot)
        {
            dot.gameObject.SetActive(false);
            _particles.Push(dot);
        }
    }
}
