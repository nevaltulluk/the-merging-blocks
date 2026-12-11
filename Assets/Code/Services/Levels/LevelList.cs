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
        // New kinds of jelly come in along the way (noted on their levels). Odd levels from 3 on are
        // clear-the-board levels; the rest ask for color (and ice) targets. Seeds were picked with the
        // difficulty report (Window > Merging Blocks > Difficulty Report) so a careful player never
        // needs fewer moves than on the level before; LevelListTests.ShippedLevels_AreClearable_AndGetHarder
        // checks that.
        private static LevelParams[] Defaults()
        {
            return new[]
            {
                new LevelParams(1000, 3, 4, 5, 0.30f),
                new LevelParams(2024, 3, 4, 6, 0.35f),
                new LevelParams(3003, 3, 5, 6, 0.35f, clearBoard: true), // first clear-the-board level
                new LevelParams(4047, 4, 5, 6, 0.40f, frozenJellies: 2, iceLayers: 1), // first ice
                new LevelParams(5002, 4, 5, 7, 0.40f, clearBoard: true),
                new LevelParams(6000, 4, 5, 7, 0.45f, hiddenRate: 0.25f), // first hidden jellies
                new LevelParams(7046, 5, 5, 7, 0.45f, clearBoard: true),
                new LevelParams(8066, 5, 6, 8, 0.50f, frozenJellies: 4, iceLayers: 2), // thicker ice
                new LevelParams(9000, 5, 6, 8, 0.55f, clearBoard: true),
                new LevelParams(10002, 6, 6, 8, 0.55f, hiddenRate: 0.4f) // more hidden jellies
            };
        }
    }
}
