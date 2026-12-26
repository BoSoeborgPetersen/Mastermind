using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;

namespace Mastermind.ViewModel;

public partial class PegVM(Brush[] _fills, Brush[] _borders, string _name = "", ICommand? _command = null) : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill), nameof(Border))]
    public partial int Value { get; set; }

    public Brush Fill => _fills[Value];
    public Brush Border => _borders[Value];
    public string Name => _name;
    public ICommand? Command => _command;
}
