using System.Collections.Generic;
using System.Text;

namespace MergingBlocks.Core.Levels
{
    // One level's numbers in the difficulty report.
    public readonly struct LevelDifficulty
    {
        public readonly LevelParams Level;
        public readonly SimulationResult Careful;
        public readonly float RandomWinRate;
        public readonly float RandomMoves;

        public LevelDifficulty(LevelParams level, SimulationResult careful, float randomWinRate, float randomMoves)
        {
            Level = level;
            Careful = careful;
            RandomWinRate = randomWinRate;
            RandomMoves = randomMoves;
        }
    }

    // Plays every level with the careful bot once and the random bot several times, for tuning the
    // level list: careful moves should climb and the random win rate should fall as levels go on.
    //
    // A random player rarely loses outright (the right slot always offers a blast), it just never
    // finishes; so its games stop at a move budget, and only clearing the board within it is a win.
    public static class DifficultyReport
    {
        public const int DefaultRandomGames = 20;
        public const int DefaultRandomMoveBudget = 100;

        public static LevelDifficulty[] Run(IReadOnlyList<LevelParams> levels, int randomGames = DefaultRandomGames,
            int randomMoveBudget = DefaultRandomMoveBudget)
        {
            LevelDifficulty[] report = new LevelDifficulty[levels.Count];
            for (int i = 0; i < levels.Count; i++)
            {
                LevelParams level = levels[i];
                SimulationResult careful = LevelSimulator.Play(level, PlayStyle.Careful);

                int wins = 0;
                int moves = 0;
                for (int game = 0; game < randomGames; game++)
                {
                    SimulationResult result = LevelSimulator.Play(level, PlayStyle.Random, game + 1, randomMoveBudget);
                    wins += result.Won ? 1 : 0;
                    moves += result.Moves;
                }

                float games = System.Math.Max(1, randomGames);
                report[i] = new LevelDifficulty(level, careful, wins / games, moves / games);
            }

            return report;
        }

        public static string Format(IReadOnlyList<LevelDifficulty> report)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("Level | Colors | Grid | Fill | Careful        | Random win | Random moves");
            text.AppendLine("      |        |      |      | (looks ahead)  | (in budget)| (average)");
            for (int i = 0; i < report.Count; i++)
            {
                LevelDifficulty row = report[i];
                LevelParams level = row.Level;
                string careful = $"{(row.Careful.Won ? "won" : "lost")} in {row.Careful.Moves}";
                text.AppendLine($"{i + 1,5} | {level.Colors,6} | {level.GridColumns}x{level.GridRows,-2} | " +
                                $"{level.GridFillRate,4:0.00} | {careful,-14} | {row.RandomWinRate,10:P0} | {row.RandomMoves,12:0.0}");
            }

            return text.ToString();
        }
    }
}
