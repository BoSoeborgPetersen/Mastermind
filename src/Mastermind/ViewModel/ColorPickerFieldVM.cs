namespace Mastermind.ViewModel;

public partial class ColorPickerFieldVM(int _value, Color _color, Color _borderColor) : ObservableRecipient
{
    public SolidColorBrush Color { get; } = new(_color);
    public SolidColorBrush BorderColor { get; } = new(_borderColor);

    [RelayCommand]
    private void Select() => Messenger.Send(new ColorPicked(_value));
}
