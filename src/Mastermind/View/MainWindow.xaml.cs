using Mastermind.Config;
using Mastermind.ViewModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace Mastermind.View;

public sealed partial class MainWindow : Window
{
    public GameVM VM { get; } = new(AppConfig.Load(), Random.Shared);

    public MainWindow()
    {
        InitializeComponent();
        (AppWindow.Presenter as OverlappedPresenter)?.Maximize();
    }
}
