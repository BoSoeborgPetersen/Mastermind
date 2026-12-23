namespace Mastermind.Engine;

public class TacticEngine(AppConfig _appConfig, Random _rand)
{
    public int ActiveBidIndex { get; private set; }

    public void ProcessRow(GameBoardVM gb)
    {
        if (!gb.GameInProgress) return;

        BidVM activeBid = gb.Bids[ActiveBidIndex];
        AnswerVM activeAnswer = gb.Answers[ActiveBidIndex];

        var (black, white) = Score(activeBid.Fields.Select(f => f.Value), gb.Solution.Fields.Select(f => f.Value));
        for (int i = 0; i < black + white; i++) activeAnswer.Fields[i].Value = i < black ? 2 : 1;

        activeBid.IsCurrent = false;
        if (black == _appConfig.FieldCount) gb.IsSolved = true;
        else if (ActiveBidIndex == 0) gb.IsFailed = true;
        else gb.Bids[--ActiveBidIndex].IsCurrent = true;
    }

    /// <summary>Black = correct color and position, white = correct color in the wrong position.</summary>
    internal static (int Black, int White) Score(IEnumerable<int> bid, IEnumerable<int> solution)
    {
        var pairs = bid.Zip(solution, (b, s) => (Bid: b, Solution: s)).ToList();
        var misses = pairs.Where(p => p.Bid != p.Solution).ToList();
        // Remove uses up each solution color as it is matched, so that repeated colors aren't counted twice.
        List<int> unmatched = [.. misses.Select(p => p.Solution)];
        return (pairs.Count - misses.Count, misses.Count(p => unmatched.Remove(p.Bid)));
    }

    public void New(GameBoardVM gb)
    {
        // Cover the solution again before it is changed.
        gb.IsSolved = gb.IsFailed = false;
        gb.Solution.Fields.ForEach(f => f.Value = _rand.Next(_appConfig.ColorCount));
        gb.Bids = [.. Enumerable.Range(0, _appConfig.RowCount).Select(i => new BidVM(_appConfig, i == _appConfig.RowCount - 1, _appConfig.RowCount - i))];
        gb.Answers = [.. Enumerable.Range(0, _appConfig.RowCount).Select(_ => new AnswerVM(_appConfig))];
        ActiveBidIndex = _appConfig.RowCount - 1;
    }
}
