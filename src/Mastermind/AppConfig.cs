using System.Text.Json;

namespace Mastermind;

public record AppConfig(int FieldCount, int RowCount, string[] FieldColors, string[] BorderColors, string[] AnswerColors)
{
    public static AppConfig Load() =>
        JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))!;
}
