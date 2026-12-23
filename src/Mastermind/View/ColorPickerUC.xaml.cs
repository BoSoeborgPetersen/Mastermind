namespace Mastermind.View;

public sealed partial class ColorPickerUC : UserControl
{
    public ColorPickerVM VM { get; set; } = null!;

    public ColorPickerUC()
    {
        InitializeComponent();
    }
}
