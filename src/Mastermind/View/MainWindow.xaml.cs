using System.Numerics;
using System.Windows.Input;
using Mastermind.Config;
using Mastermind.Engine;
using Mastermind.ViewModel;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Windows.UI;
using Windows.UI.ViewManagement;
using Rectangle = Microsoft.UI.Xaml.Shapes.Rectangle;

namespace Mastermind.View;

public sealed partial class MainWindow : Window
{
    public GameVM VM { get; } = new(AppConfig.Load(), Random.Shared);

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "Mastermind.ico"));
        AppWindow.TitleBar.ButtonForegroundColor = AppWindow.TitleBar.ButtonInactiveForegroundColor = Colors.White;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            (presenter.PreferredMinimumWidth, presenter.PreferredMinimumHeight) = (800, 540);
            presenter.Maximize();
        }

        Table.Loaded += (_, _) => NewButton.Focus(FocusState.Programmatic); // Without focus, there are no key presses.
        VM.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(VM.State) && VM.State is GameState.Solved) ThrowConfetti(); };
    }

    public static double Fade(bool isShown, double faded) => isShown ? 1 : faded;
    public static double RowOpacity(bool isCurrent, bool isConfirmed) => isCurrent || isConfirmed ? 1 : 0.45;
    public static Vector3 PegScale(bool isFilled) => new(isFilled ? 1 : 0.4f);
    public static Vector3 LidOffset(bool isClosed) => new(0, isClosed ? 0 : -50, 0);
    public static Visibility HiddenIf(bool isHidden) => isHidden ? Visibility.Collapsed : Visibility.Visible;

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        (ICommand? command, object? parameter) = e.Key switch
        {
            >= VirtualKey.Number0 and <= VirtualKey.Number9 => (VM.PickColorCommand, Color(e.Key - VirtualKey.Number0)),
            >= VirtualKey.NumberPad0 and <= VirtualKey.NumberPad9 => (VM.PickColorCommand, Color(e.Key - VirtualKey.NumberPad0)),
            VirtualKey.Left => (VM.MoveSelectionCommand, -1),
            VirtualKey.Right => (VM.MoveSelectionCommand, 1),
            VirtualKey.Back or VirtualKey.Delete => (VM.EraseCommand, null),
            VirtualKey.F2 => (VM.NewCommand, null),
            // Enter also presses the button that was reached with Tab, and holding it down shouldn't confirm more rows.
            VirtualKey.Enter when !e.KeyStatus.WasKeyDown && FocusManager.GetFocusedElement(Table.XamlRoot) is not Control { FocusState: FocusState.Keyboard } => (VM.ConfirmCommand, null),
            _ => ((ICommand?)null, (object?)null)
        };
        if (command is null || parameter is null && command == VM.PickColorCommand) return;
        command.Execute(parameter);
        e.Handled = true;

        PegVM? Color(int number) => VM.Colors.FirstOrDefault(c => c.Value == number);
    }

    private void ThrowConfetti()
    {
        if (!new UISettings().AnimationsEnabled) return;

        Brush[] brushes = [.. VM.Colors.Where(c => c.IsFilled).Select(c => new SolidColorBrush((Color)XamlBindingHelper.ConvertValue(typeof(Color), c.Fill)))];
        Storyboard storyboard = new();
        for (int i = 0; i < 150; i++)
        {
            double x = Random.Shared.NextDouble() * Table.ActualWidth;
            CompositeTransform transform = new() { TranslateX = x, TranslateY = -30 };
            Sky.Children.Add(new Rectangle { Width = 10, Height = 16, RadiusX = 2, RadiusY = 2, Fill = brushes[i % brushes.Length], RenderTransform = transform });

            TimeSpan delay = TimeSpan.FromSeconds(Random.Shared.NextDouble());
            Duration duration = TimeSpan.FromSeconds(1.5 + 2 * Random.Shared.NextDouble());
            Animate(nameof(transform.TranslateY), Table.ActualHeight + 30);
            Animate(nameof(transform.TranslateX), x + Random.Shared.Next(-150, 150));
            Animate(nameof(transform.Rotation), Random.Shared.Next(-900, 900));

            void Animate(string property, double to)
            {
                DoubleAnimation animation = new() { To = to, BeginTime = delay, Duration = duration };
                Storyboard.SetTarget(animation, transform);
                Storyboard.SetTargetProperty(animation, property);
                storyboard.Children.Add(animation);
            }
        }
        storyboard.Completed += (_, _) => Sky.Children.Clear();
        storyboard.Begin();
    }
}
