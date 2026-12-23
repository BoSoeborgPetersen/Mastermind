[assembly: DoNotParallelize] // The view models share WeakReferenceMessenger.Default.

namespace Mastermind.Tests;

[TestClass]
public class GameTests
{
    private static readonly int[] Solution = [1, 2, 3, 4];

    private readonly AppConfig config = new(new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json").Build());
    private GameBoardVM board = null!;
    private ColorPickerVM picker = null!;

    [TestInitialize]
    public void Initialize() => StartGame(Solution);

    [TestMethod]
    public void NewGame_ActivatesOnlyTheBottomRow()
    {
        Assert.IsTrue(board.GameInProgress);
        Assert.HasCount(config.RowCount, board.Bids);
        Assert.AreSame(board.Bids[^1], ActiveBid);
        Assert.AreEqual(1, ActiveBid.Number);
    }

    [TestMethod]
    public void PickingAColor_FillsTheSelectedFieldAndClosesThePicker()
    {
        ActiveBid.Fields[2].SelectCommand.Execute(null);
        Assert.IsTrue(picker.Show);

        picker.ColorOptions[5].SelectCommand.Execute(null);

        Assert.IsFalse(picker.Show);
        Assert.AreEqual(5, ActiveBid.Fields[2].Value);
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
        Assert.AreSame(board.Bids[^2], ActiveBid);
    }

    [TestMethod]
    public void Solving_EndsTheGame()
    {
        Play(Solution);

        Assert.IsTrue(board.IsSolved);
        Assert.IsFalse(board.IsFailed);
        Assert.IsFalse(board.GameInProgress);
        Assert.IsFalse(board.Bids.Any(b => b.IsCurrent || b.ConfirmCommand.CanExecute(null)));
    }

    [TestMethod]
    public void SolvingOnTheLastRow_IsNotAFailure()
    {
        for (int i = 1; i < config.RowCount; i++) Play(0, 0, 0, 0);
        Play(Solution);

        Assert.IsTrue(board.IsSolved);
        Assert.IsFalse(board.IsFailed);
    }

    [TestMethod]
    public void UsingAllRows_Fails()
    {
        for (int i = 0; i < config.RowCount; i++) Play(0, 0, 0, 0);

        Assert.IsTrue(board.IsFailed);
        Assert.IsFalse(board.IsSolved);
        Assert.IsFalse(board.Bids.Any(b => b.IsCurrent));
    }

    [TestMethod]
    public void ConfirmedRow_CanNoLongerBeRecolored()
    {
        BidVM bid = ActiveBid;
        bid.Fields[0].SelectCommand.Execute(null);
        bid.ConfirmCommand.Execute(null);

        Assert.IsFalse(picker.Show);
        picker.ColorOptions[5].SelectCommand.Execute(null);
        Assert.AreEqual(0, bid.Fields[0].Value);
    }

    [TestMethod]
    public void Restarting_ResetsTheBoardAndClosesThePicker()
    {
        Play(4, 3, 2, 1);
        ActiveBid.Fields[0].SelectCommand.Execute(null);

        board.NewCommand.Execute(null);

        Assert.IsFalse(picker.Show);
        Assert.IsTrue(board.GameInProgress);
        Assert.AreSame(board.Bids[^1], ActiveBid);
        Assert.IsTrue(board.Bids.SelectMany(b => b.Fields).All(f => f.Value == 0));
        Assert.IsTrue(board.Answers.SelectMany(a => a.Fields).All(f => f.Value == 0));
    }

    [TestMethod]
    public void Settings_HaveABorderColorForEveryColor()
    {
        Assert.IsGreaterThanOrEqualTo(config.FieldColors.Count, config.BorderColors.Count);
        Assert.HasCount(3, config.AnswerColors);
    }

    private BidVM ActiveBid => board.Bids.Single(b => b.IsCurrent);

    private void StartGame(params int[] solution)
    {
        WeakReferenceMessenger.Default.Reset();
        board = new GameBoardVM(config, new TacticEngine(config, new FixedRandom(solution)));
        picker = new ColorPickerVM(config);
    }

    /// <summary>Plays the active row and returns its answer pins: 2 = black, 1 = white, 0 = none.</summary>
    private string Play(params int[] colors)
    {
        BidVM bid = ActiveBid;
        AnswerVM answer = board.Answers[board.Bids.IndexOf(bid)];
        for (int i = 0; i < colors.Length; i++)
        {
            bid.Fields[i].SelectCommand.Execute(null);
            picker.ColorOptions[colors[i]].SelectCommand.Execute(null);
        }
        bid.ConfirmCommand.Execute(null);
        return string.Concat(answer.Fields.Select(f => f.Value));
    }

    private static int[] Digits(string s) => [.. s.Select(c => c - '0')];

    private class FixedRandom(int[] values) : Random
    {
        private int next;
        public override int Next(int maxValue) => values[next++ % values.Length];
    }
}
