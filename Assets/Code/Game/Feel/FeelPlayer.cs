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
    // Plays the feedback for what happens on the board: sounds, a burst of chips, a chain
    // count stamped on the spot that popped, a thump of the camera on big chains, and a buzz on phones. Its
    // objects are made on first use, under the board, so they go with the scene.
    public sealed class FeelPlayer : IMoveEffects, IDisposable
    {
        private const int Voices = 8;
        private const int PopsPerRound = 3;
        private const int ParticleOrder = 250;
        private const int ComboOrder = 300;

        private static readonly int PieceSizeId = Shader.PropertyToID("_PieceSize");

        private readonly GameFeel _feel;
        private readonly BoardView _board;
        private readonly Camera _camera;
        private readonly Stack<SpriteRenderer> _particles = new Stack<SpriteRenderer>();

        private Transform _root;
        private AudioSource[] _voices;
        private int _nextVoice;
        private int _popsThisRound;
        private int _thumpsThisMove;
        private int _roundsThisMove;
        private int _countedRound;

        private Transform _count;
        private SpriteRenderer _countPlate;
        private TextMeshPro _combo;
        private TextMeshPro _comboBack;
        private Sequence _comboTween;
        private Tween _thump;
        private Vector3 _cameraHome;

        public FeelPlayer(GameFeel feel, BoardView board, Camera camera)
        {
            _feel = feel;
            _board = board;
            _camera = camera;
        }

        public void PickedUp() => Play(_feel.Pickup, 1f);

        // A quiet tick each time the held jelly moves over another column.
        public void Aimed() => Play(_feel.Pickup, 1.4f, 0.25f);

        public void PutBack() => Play(_feel.PutBack, 1f);

        public void MoveStarted(int rounds)
        {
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
                Burst(position, color);

            // One count per link, on the first pop, so the eye is already there.
            if (round != _countedRound)
            {
                _countedRound = round;
                if (round > 0)
                {
                    ShowCount(round + 1, position, color, IsFinish(round));
                    if (IsFinish(round))
                    {
                        Burst(position, color, 1.7f);
                    }
                }
            }

            // A round can pop many pieces at the same moment; a few voices say it, more just clip.
            if (_popsThisRound++ < PopsPerRound)
            {
                Play(_feel.Pop, _feel.ChainPitch(round));
            }
        }

        // Ice shards fly like a pop; the last layer breaking sounds like one, a bit higher.
        public void Cracked(Vector3 position, Color color, bool thawed)
        {
            color.a = 1f;
            Burst(position, color);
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

        private void Burst(Vector3 position, Color color, float power = 1f)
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
                SpriteRenderer dot = TakeParticle();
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

        private void ShowCount(int chain, Vector3 position, Color color, bool finish)
        {
            EnsureRoot();
            if (_count == null)
            {
                CreateCount();
            }

            Rect bounds = _board.Layout.Bounds;
            float size = _feel.ChainCountSize(chain) * _board.Layout.CellSize * (finish ? _feel.FinishCountScale : 1f);
            // Keep the whole block on the board when the pop is in an edge column or row.
            float margin = size * 0.6f;
            position.x = Mathf.Clamp(position.x, bounds.xMin + margin, bounds.xMax - margin);
            position.y = Mathf.Clamp(position.y, bounds.yMin + margin, bounds.yMax - margin);
            position.z = 0f;

            _comboTween?.Kill();
            Transform count = _count;
            count.gameObject.SetActive(true);
            color.a = 1f;
            _countPlate.color = color;
            _combo.text = _comboBack.text = $"x{chain}";
            count.position = position;
            // Tilted, a little the other way each link, so it never reads as a piece on the board.
            count.rotation = Quaternion.Euler(0f, 0f, chain % 2 == 0 ? 7f : -7f);
            count.localScale = Vector3.one * (size * 1.7f);

            // Stamped down onto the board, held long enough to read, then gone. It never drifts.
            float seconds = _feel.ChainCountSeconds;
            float hold = seconds * (finish ? _feel.FinishCountHold - 0.6f : 0.4f);
            _comboTween = DOTween.Sequence()
                .Append(count.DOScale(size, seconds * 0.12f).SetEase(Ease.InQuad))
                .Append(count.DOPunchScale(new Vector3(0.14f, -0.14f, 0f) * size, seconds * 0.28f, 6, 0.5f))
                .AppendInterval(hold)
                .Append(count.DOScale(0f, seconds * 0.2f).SetEase(Ease.InBack))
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

        // One unit wide, so its scale is its size: a block with the number on its face.
        private void CreateCount()
        {
            _count = new GameObject("Chain count").transform;
            _count.SetParent(_root, false);

            _countPlate = new GameObject("Plate").AddComponent<SpriteRenderer>();
            _countPlate.transform.SetParent(_count, false);
            _countPlate.sprite = _feel.ChainPlate;
            _countPlate.drawMode = SpriteDrawMode.Sliced;
            _countPlate.size = Vector2.one;
            _countPlate.sortingOrder = ComboOrder;
            if (_feel.ChainPlateMaterial != null)
            {
                _countPlate.sharedMaterial = _feel.ChainPlateMaterial;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                _countPlate.GetPropertyBlock(block);
                block.SetVector(PieceSizeId, new Vector4(1f, 1f, 0f, 0f));
                _countPlate.SetPropertyBlock(block);
            }

            _comboBack = CreateNumber("Number outline", ComboOrder + 1);
            if (_feel.ChainOutlineMaterial != null)
            {
                _comboBack.fontSharedMaterial = _feel.ChainOutlineMaterial;
            }

            _combo = CreateNumber("Number", ComboOrder + 2);
            _count.gameObject.SetActive(false);
        }

        private TextMeshPro CreateNumber(string name, int order)
        {
            TextMeshPro text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(_count, false);
            // The lip takes the bottom of the block, so the middle of the face is a little higher.
            text.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            if (_feel.ComboFont != null)
            {
                text.font = _feel.ComboFont;
            }

            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(0.86f, 0.8f);
            // Shrinks to fit from x10 on.
            text.enableAutoSizing = true;
            text.fontSizeMin = 1f;
            text.fontSizeMax = 6.2f;
            text.color = Color.white;
            text.sortingOrder = order;
            return text;
        }

        private SpriteRenderer TakeParticle()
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
                dot.sprite = _feel.Particle;
                dot.sortingOrder = ParticleOrder;
            }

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
