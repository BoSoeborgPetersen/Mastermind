using System.Text.RegularExpressions;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Mastermind.ViewModel;

/// <summary>A place for a peg, where 0 is an empty hole.</summary>
public partial class PegVM(string[] _colors, string _place = "", ICommand? _command = null) : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill), nameof(IsFilled), nameof(Name))]
    public partial int Value { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public string Fill => _colors[Value];
    public bool IsFilled => Value != 0;
    /// <summary>For screen readers and tooltips, for example "Hole 2: royal blue".</summary>
    public string Name => _place + (IsFilled ? CapitalInsideName.Replace(Fill, " ").ToLowerInvariant() : "empty");
    public ICommand? Command => _command;

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex CapitalInsideName { get; }
}
