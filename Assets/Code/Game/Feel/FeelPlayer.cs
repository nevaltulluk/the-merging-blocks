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
    // Plays the feedback for what happens on the board: sounds, a burst of dots for every popped piece,
    // combo text that grows with the chain, a camera shake on big chains, and a buzz on phones. Its
    // objects are made on first use, under the board, so they go with the scene.
    public sealed class FeelPlayer : IMoveEffects, IDisposable
    {
        private const int Voices = 8;
        private const int PopsPerRound = 3;
        private const int ParticleOrder = 250;
        private const int ComboOrder = 300;

        private readonly GameFeel _feel;
        private readonly BoardView _board;
        private readonly Camera _camera;
        private readonly Stack<SpriteRenderer> _particles = new Stack<SpriteRenderer>();

        private Transform _root;
        private AudioSource[] _voices;
        private int _nextVoice;
        private int _popsThisRound;
        private int _shakesThisMove;

        private TextMeshPro _combo;
        private Sequence _comboTween;
        private Tween _shake;
        private Vector3 _cameraHome;

        public FeelPlayer(GameFeel feel, BoardView board, Camera camera)
        {
            _feel = feel;
            _board = board;
            _camera = camera;
        }

        public void PickedUp() => Play(_feel.Pickup, 1f);

        public void PutBack() => Play(_feel.PutBack, 1f);

        public void Landed(Vector3 position) => Play(_feel.Land, 1f);

        public void Fell() => Play(_feel.Land, 0.9f, 0.6f);

        public void RoundStarted(int round, int blasts)
        {
            _popsThisRound = 0;
            if (round == 0)
            {
                _shakesThisMove = 0;
            }

            int chain = round + 1;
            if (chain >= 2)
            {
                ShowCombo(chain);
                Play(_feel.Combo, 1f + _feel.PitchPerChain * (chain - 2));
            }

            if (chain >= _feel.ShakeFromChain)
            {
                Shake(chain);
            }

            if (_feel.Haptics && chain >= _feel.HapticsFromChain)
            {
                Haptics.Pulse();
            }
        }

        public void Blasted(Vector3 position, Color color, int colorIndex, int round)
        {
            Burst(position, color);

            // A round can pop many pieces at the same moment; a few voices say it, more just clip.
            if (_popsThisRound++ < PopsPerRound)
            {
                Play(_feel.Pop, 1f + _feel.PopPitchPerColor * (colorIndex - 1) + _feel.PitchPerChain * round);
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
            _shake?.Kill();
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

        private void Burst(Vector3 position, Color color)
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
                dot.transform.localScale = Vector3.one * scale * Random.Range(0.5f, 1.25f);

                // Out in a ring, a little more upward than down, fast at first and slowed by drag
                // (so it would stop after BurstRadius cells), while gravity pulls it down.
                float angle = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / _feel.BurstCount;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) + 0.35f, 0f).normalized;
                Vector3 velocity = direction * _feel.BurstRadius * cell * drag * Random.Range(0.55f, 1f);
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

        private void ShowCombo(int chain)
        {
            EnsureRoot();
            if (_combo == null)
            {
                _combo = CreateComboText();
            }

            Rect bounds = _board.Layout.Bounds;
            Vector3 start = new Vector3(bounds.center.x, bounds.center.y + bounds.height * 0.15f, 0f);
            float seconds = _feel.ComboSeconds;

            _comboTween?.Kill();
            _combo.gameObject.SetActive(true);
            _combo.text = $"{_feel.ComboWord(chain)}\n<size=60%>Combo x{chain}</size>";
            _combo.color = _feel.ComboColor(chain);
            // Grows with the chain up to a cap, and shrinks further if the words would run past the board.
            _combo.rectTransform.sizeDelta = new Vector2(bounds.width, Mathf.Max(4f, bounds.height * 0.5f));
            _combo.enableAutoSizing = true;
            _combo.fontSizeMin = 1f;
            _combo.fontSizeMax = Mathf.Min(_feel.ComboMaxSize, _feel.ComboSize + _feel.ComboSizeStep * (chain - 2));
            _combo.alpha = 1f;
            _combo.transform.position = start;
            _combo.transform.localScale = Vector3.zero;

            TextMeshPro text = _combo;
            _comboTween = DOTween.Sequence()
                .Append(text.transform.DOScale(1f, seconds * 0.3f).SetEase(Ease.OutBack, 2.5f))
                .Join(text.transform.DOMoveY(start.y + _board.Layout.CellSize * 0.8f, seconds).SetEase(Ease.OutQuad))
                .Insert(seconds * 0.6f, DOTween.To(() => text.alpha, value => text.alpha = value, 0f, seconds * 0.4f))
                .OnComplete(() => text.gameObject.SetActive(false))
                .SetLink(text.gameObject);
        }

        private void Shake(int chain)
        {
            Transform camera = _camera.transform;
            if (_shake == null || !_shake.IsActive())
            {
                _cameraHome = camera.position;
            }

            _shake?.Kill();
            camera.position = _cameraHome;
            // Grows gently with the chain up to a low cap, and each further shake in the same move is
            // weaker than the last, so a 5- or 6-link chain eases off instead of rattling the board.
            float grown = _feel.ShakeStrength * (1f + _feel.ShakeGrowth * (chain - _feel.ShakeFromChain));
            float strength = Mathf.Min(_feel.ShakeMaxStrength, grown)
                             * Mathf.Pow(_feel.ShakeRepeatFalloff, _shakesThisMove++);
            Vector3 home = _cameraHome;
            _shake = camera.DOShakePosition(_feel.ShakeSeconds, new Vector3(strength, strength, 0f), 18, 90f, false, true)
                .OnKill(() => camera.position = home)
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

        private TextMeshPro CreateComboText()
        {
            GameObject go = new GameObject("Combo");
            go.transform.SetParent(_root, false);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            if (_feel.ComboFont != null)
            {
                text.font = _feel.ComboFont;
            }

            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(12f, 4f);
            text.sortingOrder = ComboOrder;
            text.outlineWidth = 0.22f;
            text.outlineColor = _feel.ComboOutline;
            go.SetActive(false);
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
