using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mastermind.Config;
using Mastermind.Engine;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace Mastermind.ViewModel;

public partial class GameVM : ObservableObject
{
    private readonly AppConfig config;
    private readonly TacticEngine engine;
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
        this.config = config;
        engine = new(config.FieldCount, config.RowCount, config.FieldColors.Length, random);
        (fills, borders, pinFills) = (ToBrushes(config.FieldColors), ToBrushes(config.BorderColors), ToBrushes(config.AnswerColors));
        Solution = Holes();
        Colors = [.. fills.Select((_, i) => new PegVM(fills, borders, "Color", PickColorCommand) { Value = i })];
        New();
    }

    [RelayCommand, MemberNotNull(nameof(Rows))]
    private void New()
    {
        engine.New();
        (SelectedHole, Result) = (null, "");
        foreach (var (peg, color) in Solution.Zip(engine.Solution)) peg.Value = color;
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

        var (black, white) = engine.ProcessRow([.. row.Holes.Select(h => h.Value)]);
        for (int i = 0; i < black + white; i++) row.Pins[i].Value = i < black ? 2 : 1;

        if (engine.State is GameState.InProgress) Rows[^(engine.ActiveRow + 1)].IsCurrent = true;
        else Result = engine.State is GameState.Solved ? "Solved" : "Not solved";
    }

    private PegVM[] Holes(ICommand? command = null) => Pegs(fills, "Pick color", command);
    private PegVM[] Pegs(Brush[] fills, string name = "", ICommand? command = null) =>
        [.. Enumerable.Range(0, config.FieldCount).Select(_ => new PegVM(fills, borders, name, command))];
    private static Brush[] ToBrushes(string[] colors) => [.. colors.Select(c => (Brush)XamlBindingHelper.ConvertValue(typeof(Brush), c))];
}
