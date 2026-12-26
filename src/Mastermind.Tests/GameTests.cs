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
    public void PickingAColor_FillsTheSelectedHoleAndClosesThePicker()
    {
        Click(ActiveRow.Holes[2]);
        Assert.IsTrue(game.IsPicking);

        Click(game.Colors[5]);

        Assert.IsFalse(game.IsPicking);
        Assert.AreEqual(5, ActiveRow.Holes[2].Value);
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
        AssertGameOver("Solved");
    }

    [TestMethod]
    public void SolvingOnTheLastRow_IsNotAFailure()
    {
        for (int i = 1; i < config.RowCount; i++) Play(0, 0, 0, 0);
        Play(Solution);
        AssertGameOver("Solved");
    }

    [TestMethod]
    public void UsingAllRows_Fails()
    {
        for (int i = 0; i < config.RowCount; i++) Play(0, 0, 0, 0);
        AssertGameOver("Not solved");
    }

    [TestMethod]
    public void ConfirmedRow_CanNoLongerBeRecolored()
    {
        RowVM row = ActiveRow;
        Click(row.Holes[0]);
        row.ConfirmCommand.Execute(row);

        Assert.IsFalse(game.IsPicking);
        Click(game.Colors[5]);
        Assert.AreEqual(0, row.Holes[0].Value);
    }

    [TestMethod]
    public void Restarting_ResetsTheBoardAndClosesThePicker()
    {
        Play(4, 3, 2, 1);
        Click(ActiveRow.Holes[0]);

        game.NewCommand.Execute(null);

        Assert.IsFalse(game.IsPicking);
        Assert.IsTrue(game.InProgress);
        Assert.AreSame(game.Rows[^1], ActiveRow);
        Assert.IsTrue(game.Rows.SelectMany(r => r.Holes.Concat(r.Pins)).All(p => p.Value == 0));
    }

    [TestMethod]
    public void Settings_HaveABorderColorForEveryColor()
    {
        Assert.IsGreaterThanOrEqualTo(config.FieldColors.Length, config.BorderColors.Length);
        Assert.HasCount(3, config.AnswerColors);
    }

    private RowVM ActiveRow => game.Rows.Single(r => r.IsCurrent);

    private void StartGame(params int[] solution) => game = new GameVM(config, new FixedRandom(solution));

    private static void Click(PegVM peg) => peg.Command!.Execute(peg);

    private void AssertGameOver(string result)
    {
        Assert.AreEqual(result, game.Result);
        Assert.IsFalse(game.InProgress);
        Assert.IsFalse(game.Rows.Any(r => r.IsCurrent));
    }

    /// <summary>Plays the active row and returns its answer pins: 2 = black, 1 = white, 0 = none.</summary>
    private string Play(params int[] colors)
    {
        RowVM row = ActiveRow;
        for (int i = 0; i < colors.Length; i++)
        {
            Click(row.Holes[i]);
            Click(game.Colors[colors[i]]);
        }
        row.ConfirmCommand.Execute(row);
        return string.Concat(row.Pins.Select(p => p.Value));
    }

    private static int[] Digits(string s) => [.. s.Select(c => c - '0')];

    private class FixedRandom(int[] values) : Random
    {
        private int next;
        public override int Next(int maxValue) => values[next++ % values.Length];
    }
}
