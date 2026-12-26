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
    public partial GameState State { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsPicking))]
    private partial PegVM? SelectedHole { get; set; }

    [ObservableProperty]
    public partial bool ColorsCanRepeat { get; set; } = true;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Colors))]
    public partial bool HolesCanBeEmpty { get; set; } = true;

    /// <summary>Empty until the game is over.</summary>
    public PegVM[] Solution { get; }
    public PegVM[] Colors => HolesCanBeEmpty ? colors : colors[1..];
    /// <summary>Colors have to repeat if there are more holes than colors.</summary>
    public bool CanChooseRepeats => config.FieldCount < config.FieldColors.Length;
    public bool InProgress => State is GameState.InProgress;
    public bool IsPicking => SelectedHole is not null;

    private RowVM ActiveRow => Rows[^(engine.ActiveRow + 1)];

    public GameVM(AppConfig config, Random random)
    {
        this.config = config;
        engine = new(config.FieldCount, config.RowCount, config.FieldColors.Length, random);
        Solution = Pegs(config.FieldColors, "Code");
        colors = [.. config.FieldColors.Select((_, i) => new PegVM(config.FieldColors, "", PickColorCommand) { Value = i })];
        New();
    }

    [RelayCommand, MemberNotNull(nameof(Rows))]
    private void New()
    {
        engine.New(ColorsCanRepeat, HolesCanBeEmpty);
        State = engine.State;
        foreach (PegVM peg in Solution) peg.Value = 0;
        Rows = [.. Enumerable.Range(1, config.RowCount).Reverse().Select(i =>
            new RowVM(i, Pegs(config.FieldColors, "Hole", SelectHoleCommand), Pegs(config.AnswerColors, "Pin"), ConfirmCommand))];
        StartRow();
    }

    partial void OnColorsCanRepeatChanged(bool value) => New();
    partial void OnHolesCanBeEmptyChanged(bool value) => New();

    partial void OnSelectedHoleChanged(PegVM? oldValue, PegVM? newValue)
    {
        oldValue?.IsSelected = false;
        newValue?.IsSelected = true;
    }

    [RelayCommand]
    private void SelectHole(PegVM hole) => SelectedHole = hole;

    /// <summary>Fills the selected hole, and selects the next one, or else the first empty one.</summary>
    [RelayCommand]
    private void PickColor(PegVM color)
    {
        if (SelectedHole is null) return;
        SelectedHole.Value = color.Value;
        PegVM[] holes = ActiveRow.Holes;
        SelectedHole = holes.ElementAtOrDefault(holes.IndexOf(SelectedHole) + 1) ?? holes.FirstOrDefault(h => !h.IsFilled);
        RefreshCanConfirm();
    }

    /// <summary>Selects the hole that is this many steps to the right, or to the left if negative.</summary>
    [RelayCommand]
    private void MoveSelection(int steps)
    {
        if (!InProgress) return;
        PegVM[] holes = ActiveRow.Holes;
        int current = SelectedHole is null ? steps < 0 ? 0 : -1 : holes.IndexOf(SelectedHole);
        SelectedHole = holes[(current + steps + holes.Length) % holes.Length];
    }

    /// <summary>Empties the selected hole, or the one before it if that is already empty, like when erasing text.</summary>
    [RelayCommand]
    private void Erase()
    {
        if (!InProgress) return;
        if (SelectedHole is not { IsFilled: true } && SelectedHole != ActiveRow.Holes[0]) MoveSelection(-1);
        SelectedHole!.Value = 0;
        RefreshCanConfirm();
    }

    /// <summary>Confirms the active row.</summary>
    [RelayCommand]
    private void Confirm()
    {
        if (!InProgress || !ActiveRow.CanConfirm) return;
        RowVM row = ActiveRow;
        (SelectedHole, row.IsCurrent, row.CanConfirm) = (null, false, false);

        var (black, white) = engine.ProcessRow([.. row.Holes.Select(h => h.Value)]);
        row.ShowAnswer(black, white);

        if (engine.State is GameState.InProgress) StartRow();
        else EndGame(row.Number);
    }

    private void StartRow()
    {
        ActiveRow.IsCurrent = true;
        SelectedHole = ActiveRow.Holes[0];
        Status = $"Guess {ActiveRow.Number} of {config.RowCount}";
        RefreshCanConfirm();
    }

    private void EndGame(int guesses)
    {
        foreach (var (peg, color) in Solution.Zip(engine.Solution)) peg.Value = color;
        Status = engine.State is GameState.Failed ? "Not solved. This was the code."
            : guesses == 1 ? "Solved in 1 guess!" : $"Solved in {guesses} guesses!";
        State = engine.State;
    }

    private void RefreshCanConfirm() => ActiveRow.CanConfirm = HolesCanBeEmpty || ActiveRow.Holes.All(h => h.IsFilled);

    private PegVM[] Pegs(string[] colors, string name, ICommand? command = null) =>
        [.. Enumerable.Range(1, config.FieldCount).Select(i => new PegVM(colors, $"{name} {i}: ", command))];
}
