namespace Mastermind.ViewModel;

public partial class BidVM(AppConfig _appConfig, bool _isCurrent, int _number) : ObservableRecipient
{
    public List<BidFieldVM> Fields { get; } = [.. Enumerable.Range(0, _appConfig.FieldCount).Select(i => new BidFieldVM(_appConfig, i))];
    public int Number { get; } = _number;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial bool IsCurrent { get; set; } = _isCurrent;

    [RelayCommand(CanExecute = nameof(IsCurrent))]
    private void Confirm() => Messenger.Send(new BidConfirmed());
}
