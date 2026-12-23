namespace Mastermind.View;

public sealed partial class AnswerUC : UserControl
{
    public AnswerVM VM { get; set; } = null!;

    public AnswerUC()
    {
        InitializeComponent();
    }
}
