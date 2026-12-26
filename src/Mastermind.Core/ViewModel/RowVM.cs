using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Mastermind.ViewModel;

public partial class RowVM(int _number, PegVM[] _holes, PegVM[] _pins, ICommand _confirmCommand) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial bool CanConfirm { get; set; }

    /// <summary>What the pins mean, or empty if the row hasn't been confirmed.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsConfirmed))]
    public partial string Answer { get; private set; } = "";

    public bool IsConfirmed => Answer is not "";
    public int Number => _number;
    public PegVM[] Holes => _holes;
    public PegVM[] Pins => _pins;
    public ICommand ConfirmCommand => _confirmCommand;

    public void ShowAnswer(int black, int white)
    {
        for (int i = 0; i < black + white; i++) Pins[i].Value = i < black ? 2 : 1;
        Answer = $"{black} in the right place, {white} in the wrong place";
    }
}
