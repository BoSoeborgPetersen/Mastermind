using Mastermind.Engine;

namespace Mastermind.Tests;

[TestClass]
public class ScoreTests
{
    [TestMethod]
    public void EveryBidAgainstEverySolution_MatchesColorCounts()
    {
        const int colors = 7;
        int[][] codes = [.. Enumerable.Range(0, colors * colors * colors * colors).Select(i => new[] { i / 343, i / 49 % 7, i / 7 % 7, i % 7 })];
        int[][] counts = [.. codes.Select(code => Enumerable.Range(0, colors).Select(color => code.Count(c => c == color)).ToArray())];

        for (int s = 0; s < codes.Length; s++)
        {
            for (int b = 0; b < codes.Length; b++)
            {
                // All pins together are the colors that the codes have in common, regardless of position.
                int black = 0, total = 0;
                for (int i = 0; i < 4; i++) if (codes[b][i] == codes[s][i]) black++;
                for (int c = 0; c < colors; c++) total += Math.Min(counts[b][c], counts[s][c]);

                if (TacticEngine.Score(codes[b], codes[s]) != (black, total - black))
                    Assert.Fail($"Wrong score for bid {string.Concat(codes[b])} against solution {string.Concat(codes[s])}.");
            }
        }
    }
}
