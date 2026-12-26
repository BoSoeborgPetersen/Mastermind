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
    public void NoRowCanBeProcessedAfterTheGame()
    {
        engine.ProcessRow(engine.Solution);
        Assert.ThrowsExactly<InvalidOperationException>(() => engine.ProcessRow(WrongBid));
    }
}
