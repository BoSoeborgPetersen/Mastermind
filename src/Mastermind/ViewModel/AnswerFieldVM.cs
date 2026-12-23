namespace Mastermind.ViewModel;

[DebuggerDisplay("Value = {Value}")]
public partial class AnswerFieldVM(AppConfig _appConfig) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Color))]
    [NotifyPropertyChangedFor(nameof(BorderColor))]
    public partial int Value { get; set; }

    public SolidColorBrush Color => new(_appConfig.AnswerColors[Value]);
    public SolidColorBrush BorderColor => new(_appConfig.BorderColors[Value]);
}
