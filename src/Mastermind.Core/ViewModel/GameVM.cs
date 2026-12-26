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
    private readonly PegVM[] colors;

    [ObservableProperty]
    public partial RowVM[] Rows { get; private set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(InProgress))]
    public partial string Result { get; private set; } = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsPicking))]
    private partial PegVM? SelectedHole { get; set; }

    [ObservableProperty]
    public partial bool ColorsCanRepeat { get; set; } = true;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Colors))]
    public partial bool HolesCanBeEmpty { get; set; } = true;

    public PegVM[] Solution { get; }
    public PegVM[] Colors => HolesCanBeEmpty ? colors : colors[1..];
    /// <summary>Colors have to repeat if there are more holes than colors.</summary>
    public bool CanChooseRepeats => config.FieldCount < config.FieldColors.Length;
    public bool InProgress => Result is "";
    public bool IsPicking => SelectedHole is not null;

    public GameVM(AppConfig config, Random random)
    {
        this.config = config;
        engine = new(config.FieldCount, config.RowCount, config.FieldColors.Length, random);
        Solution = Holes();
        colors = [.. config.FieldColors.Select((_, i) => new PegVM(config.FieldColors, config.BorderColors, "Color", PickColorCommand) { Value = i })];
        New();
    }

    [RelayCommand, MemberNotNull(nameof(Rows))]
    private void New()
    {
        engine.New(ColorsCanRepeat, HolesCanBeEmpty);
        (SelectedHole, Result) = (null, "");
        foreach (var (peg, color) in Solution.Zip(engine.Solution)) peg.Value = color;
        Rows = [.. Enumerable.Range(1, config.RowCount).Reverse().Select(i => new RowVM(i, Holes(SelectHoleCommand), Pegs(config.AnswerColors), ConfirmCommand))];
        RefreshActiveRow();
    }

    partial void OnColorsCanRepeatChanged(bool value) => New();
    partial void OnHolesCanBeEmptyChanged(bool value) => New();

    [RelayCommand]
    private void SelectHole(PegVM hole) => SelectedHole = hole;

    [RelayCommand]
    private void PickColor(PegVM color)
    {
        if (SelectedHole is null) return;
        SelectedHole.Value = color.Value;
        SelectedHole = null;
        RefreshActiveRow();
    }

    [RelayCommand]
    private void Confirm(RowVM row)
    {
        if (!row.CanConfirm) return;
        (SelectedHole, row.IsCurrent, row.CanConfirm) = (null, false, false);

        var (black, white) = engine.ProcessRow([.. row.Holes.Select(h => h.Value)]);
        for (int i = 0; i < black + white; i++) row.Pins[i].Value = i < black ? 2 : 1;

        if (engine.State is GameState.InProgress) RefreshActiveRow();
        else Result = engine.State is GameState.Solved ? "Solved" : "Not solved";
    }

    private void RefreshActiveRow()
    {
        RowVM row = Rows[^(engine.ActiveRow + 1)];
        (row.IsCurrent, row.CanConfirm) = (true, HolesCanBeEmpty || row.Holes.All(h => h.Value != 0));
    }

    private PegVM[] Holes(ICommand? command = null) => Pegs(config.FieldColors, "Pick color", command);
    private PegVM[] Pegs(string[] fills, string name = "", ICommand? command = null) =>
        [.. Enumerable.Range(0, config.FieldCount).Select(_ => new PegVM(fills, config.BorderColors, name, command))];
}
