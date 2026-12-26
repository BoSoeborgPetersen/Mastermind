using Mastermind.View;
using Microsoft.UI.Xaml;

namespace Mastermind;

public partial class App : Application
{
    private Window? window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args) => (window = new MainWindow()).Activate();
}
