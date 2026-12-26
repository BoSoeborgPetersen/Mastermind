using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Mastermind.ViewModel;

public partial class PegVM(string[] _fills, string[] _borders, string _name = "", ICommand? _command = null) : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill), nameof(Border))]
    public partial int Value { get; set; }

    public string Fill => _fills[Value];
    public string Border => _borders[Value];
    public string Name => _name;
    public ICommand? Command => _command;
}
