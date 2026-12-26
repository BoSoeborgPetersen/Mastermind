using Mastermind.Engine;

namespace Mastermind.Tests;

[TestClass]
public class TacticEngineTests
{
    private readonly TacticEngine engine = new(4, 2, 7, new Random(1));

    [TestInitialize]
    public void Initialize() => engine.New();

    private int[] WrongBid => [.. engine.Solution.Select(c => (c + 1) % 7)];

    [TestMethod]
    public void NewGame_StartsOnTheFirstRow()
    {
        engine.ProcessRow(WrongBid);
        engine.New();

        Assert.HasCount(4, engine.Solution);
        Assert.AreEqual(0, engine.ActiveRow);
        Assert.AreEqual(GameState.InProgress, engine.State);
    }

    [TestMethod]
    public void WrongBids_MoveToTheNextRowUntilTheGameIsLost()
    {
        engine.ProcessRow(WrongBid);
        Assert.AreEqual(1, engine.ActiveRow);
        Assert.AreEqual(GameState.InProgress, engine.State);

        engine.ProcessRow(WrongBid);
        Assert.AreEqual(GameState.Failed, engine.State);
    }

    [TestMethod]
    public void CorrectBidOnTheLastRow_Wins()
    {
        engine.ProcessRow(WrongBid);
        Assert.AreEqual((4, 0), engine.ProcessRow(engine.Solution));
        Assert.AreEqual(GameState.Solved, engine.State);
    }

    [TestMethod]
    [DataRow(true, true, 7 * 7 * 7 * 7)]
    [DataRow(true, false, 6 * 6 * 6 * 6)]
    [DataRow(false, true, 7 * 6 * 5 * 4)]
    [DataRow(false, false, 6 * 5 * 4 * 3)]
    public void EveryCodeThatTheRulesAllow_CanBeTheSolution(bool colorsCanRepeat, bool holesCanBeEmpty, int expected)
    {
        HashSet<string> codes = [];
        for (int i = 0; i < 100_000; i++)
        {
            engine.New(colorsCanRepeat, holesCanBeEmpty);
            codes.Add(string.Concat(engine.Solution));
        }

        Assert.HasCount(expected, codes);
        Assert.IsTrue(holesCanBeEmpty || !codes.Any(c => c.Contains('0')));
        Assert.IsTrue(colorsCanRepeat || codes.All(c => c.Distinct().Count() == 4));
    }

    [TestMethod]
    public void NoRowCanBeProcessedAfterTheGame()
    {
        engine.ProcessRow(engine.Solution);
        Assert.ThrowsExactly<InvalidOperationException>(() => engine.ProcessRow(WrongBid));
    }
}
