using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Mastermind.ViewModel;

public partial class RowVM(int _number, PegVM[] _holes, PegVM[] _pins, ICommand _confirmCommand) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial bool CanConfirm { get; set; }

    public int Number => _number;
    public PegVM[] Holes => _holes;
    public PegVM[] Pins => _pins;
    public ICommand ConfirmCommand => _confirmCommand;
}
