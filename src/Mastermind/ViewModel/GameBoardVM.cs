namespace Mastermind.ViewModel;

public partial class GameBoardVM : ObservableRecipient, IRecipient<BidConfirmed>
{
    private readonly TacticEngine tacticEngine;

    public BidVM Solution { get; }
    [ObservableProperty]
    public partial List<AnswerVM> Answers { get; set; } = [];
    [ObservableProperty]
    public partial List<BidVM> Bids { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameInProgress))]
    public partial bool IsSolved { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameInProgress))]
    public partial bool IsFailed { get; set; }
    public bool GameInProgress => !IsSolved && !IsFailed;

    public GameBoardVM(AppConfig appConfig, TacticEngine _tacticEngine)
    {
        tacticEngine = _tacticEngine;
        Solution = new BidVM(appConfig, false, -1);

        New();

        IsActive = true;
    }

    [RelayCommand]
    private void New()
    {
        tacticEngine.New(this);
        Messenger.Send(new GameStarted());
    }

    public void Receive(BidConfirmed message) => tacticEngine.ProcessRow(this);
}
