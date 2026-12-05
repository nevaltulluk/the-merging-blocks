using MergingBlocks.Core.Levels;
using UnityEngine;

namespace MergingBlocks.Services.Levels
{
    // The authored level sequence: the generation params for each level, in order. Level numbers are
    // 1-based and wrap past the end, so the player's level counter keeps climbing even once the
    // authored list runs out.
    [CreateAssetMenu(menuName = "Merging Blocks/Level List", fileName = "LevelList")]
    public sealed class LevelList : ScriptableObject
    {
        // Seeds a freshly created asset so it is playable at once. Once saved, the asset's values win.
        [SerializeField] private LevelParams[] _levels = Defaults();

        public int Count => _levels?.Length ?? 0;

        public LevelParams Get(int number)
        {
            if (_levels == null || _levels.Length == 0)
            {
                Debug.LogError($"[{nameof(LevelList)}] {name} has no levels.");
                return Defaults()[0];
            }

            // A clone, so nothing at runtime can edit the authored asset through the reference.
            return _levels[(Mathf.Max(1, number) - 1) % _levels.Length].Clone();
        }

        // Gentle ramp: the board grows first, then a colour is added, then the board starts fuller.
        private static LevelParams[] Defaults()
        {
            return new[]
            {
                new LevelParams(1001, 3, 4, 5, 0.30f),
                new LevelParams(1002, 3, 4, 6, 0.35f),
                new LevelParams(1003, 3, 5, 6, 0.35f),
                new LevelParams(1004, 4, 5, 6, 0.40f),
                new LevelParams(1005, 4, 5, 7, 0.40f),
                new LevelParams(1006, 4, 5, 7, 0.45f),
                new LevelParams(1007, 5, 5, 7, 0.45f),
                new LevelParams(1008, 5, 6, 8, 0.50f),
                new LevelParams(1009, 5, 6, 8, 0.55f),
                new LevelParams(1010, 6, 6, 8, 0.55f)
            };
        }
    }
}
