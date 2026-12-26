using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mastermind.Config;
using Mastermind.Engine;

namespace Mastermind.ViewModel;

public partial class GameVM : ObservableObject
{
    private readonly AppConfig config;
    private readonly TacticEngine engine;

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
        Solution = Holes();
        Colors = [.. config.FieldColors.Select((_, i) => new PegVM(config.FieldColors, config.BorderColors, "Color", PickColorCommand) { Value = i })];
        New();
    }

    [RelayCommand, MemberNotNull(nameof(Rows))]
    private void New()
    {
        engine.New();
        (SelectedHole, Result) = (null, "");
        foreach (var (peg, color) in Solution.Zip(engine.Solution)) peg.Value = color;
        Rows = [.. Enumerable.Range(1, config.RowCount).Reverse().Select(i => new RowVM(i, Holes(SelectHoleCommand), Pegs(config.AnswerColors), ConfirmCommand))];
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

    private PegVM[] Holes(ICommand? command = null) => Pegs(config.FieldColors, "Pick color", command);
    private PegVM[] Pegs(string[] fills, string name = "", ICommand? command = null) =>
        [.. Enumerable.Range(0, config.FieldCount).Select(_ => new PegVM(fills, config.BorderColors, name, command))];
}
