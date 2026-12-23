namespace Mastermind.Config;

public class AppConfig(IConfiguration _configuration)
{
    public int FieldCount { get; } = _configuration.GetValue<int>(nameof(FieldCount));
    public int RowCount { get; } = _configuration.GetValue<int>(nameof(RowCount));
    public int ColorCount => FieldColors.Count;
    public List<Color> FieldColors { get; } = GetColors(_configuration, nameof(FieldColors));
    public List<Color> BorderColors { get; } = GetColors(_configuration, nameof(BorderColors));
    public List<Color> AnswerColors { get; } = GetColors(_configuration, nameof(AnswerColors));

    private static List<Color> GetColors(IConfiguration configuration, string key) =>
        [.. configuration.GetRequiredSection(key).Get<List<string>>()!.Select(s => s.ToColor())];
}
