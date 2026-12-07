using System.Collections.Generic;
using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Levels;
using UnityEditor;
using UnityEngine;

namespace MergingBlocks.Editor
{
    // Plays every level in the level list with two simulated players and logs how hard each one is:
    // moves for a careful player, and how often a random one clears it within a move budget. Run it
    // after editing the level list to check the difficulty still climbs.
    public static class DifficultyReportMenu
    {
        private const string LevelListPath = "Assets/Data/LevelList.asset";

        [MenuItem("Window/Merging Blocks/Difficulty Report")]
        public static void Run()
        {
            LevelList list = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
            if (list == null)
            {
                Debug.LogError($"[Difficulty Report] No level list at {LevelListPath}.");
                return;
            }

            List<LevelDifficulty> rows = new List<LevelDifficulty>();
            try
            {
                for (int number = 1; number <= list.Count; number++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Difficulty Report", $"Playing level {number}",
                            (number - 1f) / list.Count))
                    {
                        break;
                    }

                    rows.AddRange(DifficultyReport.Run(new[] { list.Get(number) }));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Difficulty Report] {list.name}\n{DifficultyReport.Format(rows)}");
        }
    }
}
