namespace Mastermind.Engine;

public class TacticEngine(AppConfig _appConfig, Random _rand)
{
    public int ActiveBidIndex { get; private set; }

    public void ProcessRow(GameBoardVM gb)
    {
        if (!gb.GameInProgress) return;

        BidVM activeBid = gb.Bids[ActiveBidIndex];
        AnswerVM activeAnswer = gb.Answers[ActiveBidIndex];

        List<int> usedPositions = [];
        int c = 0;
        foreach (var f in activeBid.Fields.Where(x => gb.Solution.Fields[x.Index].Value == x.Value))
        {
            activeAnswer.Fields[c++].Value = 2;
            usedPositions.Add(f.Index);
        }

        foreach (var f in activeBid.Fields.Where(x => gb.Solution.Fields[x.Index].Value != x.Value))
        {
            BidFieldVM match = gb.Solution.Fields.Find(y => !usedPositions.Contains(y.Index) && y.Value == f.Value);
            if (match != null)
            {
                activeAnswer.Fields[c++].Value = 1;
                usedPositions.Add(match.Index);
            }
        }

        activeBid.IsCurrent = false;
        if (activeAnswer.Fields.All(x => x.Value == 2)) gb.IsSolved = true;
        else if (ActiveBidIndex == 0) gb.IsFailed = true;
        else gb.Bids[--ActiveBidIndex].IsCurrent = true;
    }

    public void New(GameBoardVM gb)
    {
        // Cover the solution again before it is changed.
        gb.IsSolved = gb.IsFailed = false;
        gb.Solution ??= new BidVM(_appConfig, false, -1);
        gb.Solution.Fields.ForEach(f => f.Value = _rand.Next(_appConfig.ColorCount));
        gb.Bids = Enumerable.Range(0, _appConfig.RowCount).Select(i => new BidVM(_appConfig, i == _appConfig.RowCount - 1, _appConfig.RowCount - i)).ToList();
        gb.Answers = Enumerable.Range(0, _appConfig.RowCount).Select(_ => new AnswerVM(_appConfig)).ToList();
        ActiveBidIndex = _appConfig.RowCount - 1;
    }
}
