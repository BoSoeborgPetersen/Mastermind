namespace Mastermind.Engine;

public enum GameState { InProgress, Solved, Failed }

/// <summary>The rules of the game. Colors are numbers, where 0 is an empty hole, so it knows nothing about how the game is shown.</summary>
public class TacticEngine(int _fieldCount, int _rowCount, int _colorCount, Random _random)
{
    public int[] Solution { get; private set; } = [];
    public int ActiveRow { get; private set; }
    public GameState State { get; private set; }

    /// <summary>An empty hole counts as a color, so without repeated colors there is at most one.</summary>
    public void New(bool colorsCanRepeat = true, bool holesCanBeEmpty = true)
    {
        int[] colors = [.. Enumerable.Range(0, _colorCount).Skip(holesCanBeEmpty ? 0 : 1)];
        if (!colorsCanRepeat) _random.Shuffle(colors);
        Solution = colorsCanRepeat ? _random.GetItems(colors, _fieldCount) : colors[.._fieldCount];
        (ActiveRow, State) = (0, GameState.InProgress);
    }

    public (int Black, int White) ProcessRow(int[] bid)
    {
        if (State != GameState.InProgress) throw new InvalidOperationException("The game is over.");

        var score = Score(bid, Solution);
        if (score.Black == _fieldCount) State = GameState.Solved;
        else if (ActiveRow == _rowCount - 1) State = GameState.Failed;
        else ActiveRow++;
        return score;
    }

    /// <summary>Black = correct color and position, white = correct color in the wrong position.</summary>
    public static (int Black, int White) Score(int[] bid, int[] solution)
    {
        int black = bid.Zip(solution).Count(p => p.First == p.Second);
        // Remove uses up each solution color as it is matched, so this counts the common colors in any position.
        List<int> unmatched = [.. solution];
        return (black, bid.Count(unmatched.Remove) - black);
    }
}
