using MergingBlocks.Services.Progress;
using UnityEngine;
using VContainer;

namespace MergingBlocks.Game.Menu
{
    // The level markers on the menu: the current level and the ones after it, bottom to top. Where
    // each slot sits is authored in the scene; this only decides what number each one shows.
    public sealed class LevelPathView : MonoBehaviour
    {
        [Tooltip("Bottom to top: current level, then the ones after it.")]
        [SerializeField] private RectTransform[] _slots;

        [SerializeField] private LevelView _levelPrefab;

        private IUserDataStore _progress;

        [Inject]
        public void Construct(IUserDataStore progress) => _progress = progress;

        private void Start()
        {
            int current = _progress.CurrentLevel;

            for (int i = 0; i < _slots.Length; i++)
            {
                LevelView view = Instantiate(_levelPrefab, _slots[i], false);
                view.Show(current + i, isCurrent: i == 0);
            }
        }
    }
}
