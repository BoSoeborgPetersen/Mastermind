using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace Mastermind;

public partial class GameVM : ObservableObject
{
    private readonly AppConfig config;
    private readonly Random random;
    private readonly Brush[] fills, borders, pinFills;

    [ObservableProperty]
    public partial RowVM[] Rows { get; private set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(InProgress))]
    public partial string Result { get; private set; } = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsPicking))]
    private partial PegVM? SelectedHole { get; set; }

    public PegVM[] Solution { get; }
    public PegVM[] Colors { get; }
    public bool InProgress => Result is "";
    public bool IsPicking => SelectedHole is not null;

    public GameVM(AppConfig config, Random random)
    {
        (this.config, this.random) = (config, random);
        (fills, borders, pinFills) = (ToBrushes(config.FieldColors), ToBrushes(config.BorderColors), ToBrushes(config.AnswerColors));
        Solution = Holes();
        Colors = [.. fills.Select((_, i) => new PegVM(fills, borders, "Color", PickColorCommand) { Value = i })];
        New();
    }

    /// <summary>Black = correct color and position, white = correct color in the wrong position.</summary>
    public static (int Black, int White) Score(int[] bid, int[] solution)
    {
        int black = bid.Zip(solution).Count(p => p.First == p.Second);
        // Remove uses up each solution color as it is matched, so this counts the common colors in any position.
        List<int> unmatched = [.. solution];
        return (black, bid.Count(unmatched.Remove) - black);
    }

    [RelayCommand, MemberNotNull(nameof(Rows))]
    private void New()
    {
        (SelectedHole, Result) = (null, "");
        foreach (var peg in Solution) peg.Value = random.Next(fills.Length);
        Rows = [.. Enumerable.Range(1, config.RowCount).Reverse().Select(i => new RowVM(i, Holes(SelectHoleCommand), Pegs(pinFills), ConfirmCommand))];
        Rows[^1].IsCurrent = true;
    }

    [RelayCommand]
    private void SelectHole(PegVM hole) => SelectedHole = hole;

    [RelayCommand]
    private void PickColor(PegVM color)
    {
        SelectedHole?.Value = color.Value;
        SelectedHole = null;
    }

    [RelayCommand]
    private void Confirm(RowVM row)
    {
        (SelectedHole, row.IsCurrent) = (null, false);

        var (black, white) = Score(Values(row.Holes), Values(Solution));
        for (int i = 0; i < black + white; i++) row.Pins[i].Value = i < black ? 2 : 1;

        if (black == config.FieldCount) Result = "Solved";
        else if (row.Number == config.RowCount) Result = "Not solved";
        else Rows[^(row.Number + 1)].IsCurrent = true;
    }

    private PegVM[] Holes(ICommand? command = null) => Pegs(fills, "Pick color", command);
    private PegVM[] Pegs(Brush[] fills, string name = "", ICommand? command = null) =>
        [.. Enumerable.Range(0, config.FieldCount).Select(_ => new PegVM(fills, borders, name, command))];
    private static int[] Values(PegVM[] pegs) => [.. pegs.Select(p => p.Value)];
    private static Brush[] ToBrushes(string[] colors) => [.. colors.Select(c => (Brush)XamlBindingHelper.ConvertValue(typeof(Brush), c))];
}
