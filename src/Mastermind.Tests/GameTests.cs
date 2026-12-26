using Mastermind.Config;
using Mastermind.ViewModel;

namespace Mastermind.Tests;

[TestClass]
public class GameTests
{
    private static readonly int[] Solution = [1, 2, 3, 4];

    private readonly AppConfig config = AppConfig.Load();
    private GameVM game = null!;

    [TestInitialize]
    public void Initialize() => StartGame(Solution);

    [TestMethod]
    public void NewGame_ActivatesOnlyTheBottomRow()
    {
        Assert.IsTrue(game.InProgress);
        Assert.HasCount(config.RowCount, game.Rows);
        Assert.AreSame(game.Rows[^1], ActiveRow);
        Assert.AreEqual(1, ActiveRow.Number);
    }

    [TestMethod]
    public void PickingAColor_FillsTheSelectedHoleAndSelectsTheNext()
    {
        Assert.AreSame(ActiveRow.Holes[0], Selected);
        Pick(5);
        Assert.AreSame(ActiveRow.Holes[1], Selected);

        // After the last hole, the first empty one is next.
        Click(ActiveRow.Holes[3]);
        Pick(6);
        Assert.AreSame(ActiveRow.Holes[1], Selected);
        AssertHoles(5, 0, 0, 6);
    }

    [TestMethod]
    public void AFullRow_CanOnlyBeChangedAfterSelectingAHole()
    {
        Pick(1, 2, 3, 4);
        Assert.IsNull(Selected);
        Assert.IsFalse(game.IsPicking);
        Pick(5);
        AssertHoles(1, 2, 3, 4);

        Click(ActiveRow.Holes[1]);
        Pick(5);
        AssertHoles(1, 5, 3, 4);
    }

    [TestMethod]
    public void TheSelectionMovesAroundTheRow()
    {
        game.MoveSelectionCommand.Execute(-1);
        Assert.AreSame(ActiveRow.Holes[3], Selected);
        game.MoveSelectionCommand.Execute(1);
        Assert.AreSame(ActiveRow.Holes[0], Selected);

        Pick(1, 2, 3, 4);
        game.MoveSelectionCommand.Execute(1);
        Assert.AreSame(ActiveRow.Holes[0], Selected);
    }

    [TestMethod]
    public void Erasing_WorksLikeWithText()
    {
        Pick(1, 2, 3, 4);
        game.EraseCommand.Execute(null);
        AssertHoles(1, 2, 3, 0);
        game.EraseCommand.Execute(null);
        AssertHoles(1, 2, 0, 0);

        Click(ActiveRow.Holes[0]);
        game.EraseCommand.Execute(null);
        game.EraseCommand.Execute(null);
        AssertHoles(0, 2, 0, 0);
        Assert.AreSame(ActiveRow.Holes[0], Selected);
    }

    [TestMethod]
    public void NothingHappensAfterTheGame()
    {
        Play(Solution);
        Pick(5);
        game.EraseCommand.Execute(null);
        game.MoveSelectionCommand.Execute(1);
        game.ConfirmCommand.Execute(null);
        AssertGameOver("Solved in 1 guess!");
        Assert.IsNull(Selected);
    }

    [TestMethod]
    public void TheSolutionIsHiddenUntilTheGameIsOver()
    {
        Play(4, 3, 2, 1);
        Assert.IsTrue(game.Solution.All(p => p.Value == 0));
        Play(Solution);
        Assert.IsTrue(game.Solution.Select(p => p.Value).SequenceEqual(Solution));
    }

    [TestMethod]
    public void ScreenReaders_CanTellWhatIsOnTheBoard()
    {
        RowVM row = ActiveRow;
        Play(4, 0, 3, 5);
        Assert.AreEqual("Hole 1: royal blue", row.Holes[0].Name);
        Assert.AreEqual("Hole 2: empty", row.Holes[1].Name);
        Assert.AreEqual("1 in the right place, 1 in the wrong place", row.Answer);
        Assert.AreEqual("Guess 2 of 10", game.Status);
    }

    [TestMethod]
    [DataRow("1234", "1234", "2222")]
    [DataRow("1234", "4321", "1111")]
    [DataRow("1234", "1243", "2211")]
    [DataRow("1234", "5555", "0000")]
    [DataRow("1234", "1111", "2000")]
    [DataRow("1123", "4411", "1100")]
    [DataRow("1122", "1212", "2211")]
    [DataRow("0012", "1000", "2110")]
    public void Scoring(string solution, string bid, string expected)
    {
        StartGame(Digits(solution));
        Assert.AreEqual(expected, Play(Digits(bid)));
    }

    [TestMethod]
    public void WrongBid_ActivatesTheNextRow()
    {
        Play(4, 3, 2, 1);
        Assert.AreSame(game.Rows[^2], ActiveRow);
    }

    [TestMethod]
    public void Solving_EndsTheGame()
    {
        Play(Solution);
        AssertGameOver("Solved in 1 guess!");
    }

    [TestMethod]
    public void SolvingOnTheLastRow_IsNotAFailure()
    {
        for (int i = 1; i < config.RowCount; i++) Play(0, 0, 0, 0);
        Play(Solution);
        AssertGameOver($"Solved in {config.RowCount} guesses!");
    }

    [TestMethod]
    public void UsingAllRows_Fails()
    {
        for (int i = 0; i < config.RowCount; i++) Play(0, 0, 0, 0);
        AssertGameOver("Not solved. This was the code.");
    }

    [TestMethod]
    public void ConfirmedRow_CanNoLongerBeRecolored()
    {
        RowVM row = ActiveRow;
        Click(row.Holes[0]);
        row.ConfirmCommand.Execute(null);

        Pick(5);
        Assert.AreEqual(0, row.Holes[0].Value);
        AssertHoles(5, 0, 0, 0);
    }

    [TestMethod]
    public void Restarting_ResetsTheBoard()
    {
        Play(4, 3, 2, 1);
        Click(ActiveRow.Holes[0]);

        game.NewCommand.Execute(null);

        Assert.AreSame(ActiveRow.Holes[0], Selected);
        Assert.IsTrue(game.InProgress);
        Assert.AreSame(game.Rows[^1], ActiveRow);
        Assert.IsTrue(game.Rows.SelectMany(r => r.Holes.Concat(r.Pins)).All(p => p.Value == 0));
    }

    [TestMethod]
    public void WithoutEmptyHoles_OnlyAFullRowCanBeConfirmed()
    {
        game.HolesCanBeEmpty = false;
        Assert.IsFalse(game.Colors.Any(c => c.Value == 0));

        RowVM row = ActiveRow;
        foreach (PegVM hole in row.Holes)
        {
            row.ConfirmCommand.Execute(null);
            Assert.AreSame(row, ActiveRow);
            Assert.IsFalse(row.CanConfirm);
            Click(hole);
            Click(game.Colors[0]);
        }

        Assert.IsTrue(row.CanConfirm);
        row.ConfirmCommand.Execute(null);
        Assert.AreSame(game.Rows[^2], ActiveRow);
        Assert.IsFalse(ActiveRow.CanConfirm);
    }

    [TestMethod]
    public void ChangingARule_StartsANewGame()
    {
        game = new GameVM(config, new Random(1));
        Play(1, 1, 1, 1);
        game.ColorsCanRepeat = false;
        Assert.AreSame(game.Rows[^1], ActiveRow);

        Play(1, 1, 1, 1);
        game.HolesCanBeEmpty = false;
        Assert.AreSame(game.Rows[^1], ActiveRow);
    }

    [TestMethod]
    public void MoreHolesThanColors_MustHaveRepeats()
    {
        Assert.IsTrue(new GameVM(config with { FieldCount = 6 }, new Random(1)).CanChooseRepeats);
        Assert.IsFalse(new GameVM(config with { FieldCount = 7 }, new Random(1)).CanChooseRepeats);
    }

    [TestMethod]
    public void Settings_HaveAColorForEveryPin() => Assert.HasCount(3, config.AnswerColors);

    private RowVM ActiveRow => game.Rows.Single(r => r.IsCurrent);

    private void StartGame(params int[] solution) => game = new GameVM(config, new FixedRandom(solution));

    private PegVM? Selected => game.Rows.SelectMany(r => r.Holes).SingleOrDefault(h => h.IsSelected);

    private void Pick(params int[] colors)
    {
        foreach (int color in colors) Click(game.Colors.Single(c => c.Value == color));
    }

    private void AssertHoles(params int[] colors) => Assert.AreEqual(string.Concat(colors), string.Concat(ActiveRow.Holes.Select(h => h.Value)));

    private static void Click(PegVM peg) => peg.Command!.Execute(peg);

    private void AssertGameOver(string result)
    {
        Assert.AreEqual(result, game.Status);
        Assert.IsFalse(game.InProgress);
        Assert.IsFalse(game.Rows.Any(r => r.IsCurrent));
    }

    /// <summary>Plays the active row and returns its answer pins: 2 = black, 1 = white, 0 = none.</summary>
    private string Play(params int[] colors)
    {
        RowVM row = ActiveRow;
        Pick(colors);
        row.ConfirmCommand.Execute(null);
        return string.Concat(row.Pins.Select(p => p.Value));
    }

    private static int[] Digits(string s) => [.. s.Select(c => c - '0')];

    private class FixedRandom(int[] values) : Random
    {
        private int next;
        public override int Next(int maxValue) => values[next++ % values.Length];
    }
}
