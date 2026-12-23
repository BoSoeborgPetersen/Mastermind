namespace Mastermind.ViewModel;

public partial class ColorPickerVM : ObservableRecipient, IRecipient<ShowColorPicker>, IRecipient<ColorPicked>, IRecipient<BidConfirmed>, IRecipient<GameStarted>
{
    [ObservableProperty]
    public partial bool Show { get; private set; }
    public List<ColorPickerFieldVM> ColorOptions { get; }

    private BidFieldVM? currentBidField;

    public ColorPickerVM(AppConfig appConfig)
    {
        ColorOptions = [.. Enumerable.Range(0, appConfig.ColorCount).Select(i => new ColorPickerFieldVM(i, appConfig.FieldColors[i], appConfig.BorderColors[i]))];

        IsActive = true;
    }

    public void Receive(ShowColorPicker message) { currentBidField = message.Value; Show = true; }
    public void Receive(ColorPicked message)
    {
        currentBidField?.Value = message.Value;
        Close();
    }
    // Otherwise a color could still be picked for a row that is already confirmed, or belongs to the previous game.
    public void Receive(BidConfirmed message) => Close();
    public void Receive(GameStarted message) => Close();

    private void Close() { Show = false; currentBidField = null; }
}
