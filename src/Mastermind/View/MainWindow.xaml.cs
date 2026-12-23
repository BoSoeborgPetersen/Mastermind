namespace Mastermind.View;

public sealed partial class MainWindow : Window
{
    public MainVM VM { get; }

    public MainWindow(MainVM vm)
    {
        VM = vm;
        InitializeComponent();
        (AppWindow.Presenter as OverlappedPresenter)?.Maximize();
    }
}
