using DG.Tweening;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MergingBlocks.Game.Menu
{
    // One action for now: play the level the player is on.
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playLabel;

        [Header("Feel")]
        [SerializeField] private float _pulseScale = 1.06f;
        [SerializeField] private float _pulseSeconds = 0.6f;

        private SceneLoader _scenes;
        private IUserDataStore _progress;
        private Tween _pulse;

        [Inject]
        public void Construct(SceneLoader scenes, IUserDataStore progress)
        {
            _scenes = scenes;
            _progress = progress;
        }

        private void Start()
        {
            _playLabel.text = $"Level {_progress.CurrentLevel}";
            _playButton.onClick.AddListener(OnPlayClicked);

            // A slow breathe draws the eye to the only thing worth pressing.
            _pulse = _playButton.transform
                .DOScale(_pulseScale, _pulseSeconds)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        private void OnDestroy()
        {
            _playButton.onClick.RemoveListener(OnPlayClicked);
        }

        private void OnPlayClicked()
        {
            _playButton.interactable = false;
            _pulse?.Kill();

            // A quick punch so the press registers before the scene swaps.
            _playButton.transform
                .DOPunchScale(Vector3.one * 0.12f, 0.18f, 8, 0.6f)
                .SetLink(gameObject)
                .OnComplete(_scenes.LoadCurrentLevel);
        }
    }
}
