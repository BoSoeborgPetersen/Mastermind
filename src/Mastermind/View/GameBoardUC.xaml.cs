namespace Mastermind.View;

public sealed partial class GameBoardUC : UserControl
{
    public GameBoardVM VM { get; set; } = null!;

    public GameBoardUC()
    {
        InitializeComponent();
    }
}
