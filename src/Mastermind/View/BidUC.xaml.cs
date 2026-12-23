namespace Mastermind.View;

public sealed partial class BidUC : UserControl
{
    public BidVM VM { get; set; } = null!;

    public BidUC()
    {
        InitializeComponent();
    }
}
