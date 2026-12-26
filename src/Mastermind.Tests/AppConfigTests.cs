using System.Text.Json;
using Mastermind.Config;

namespace Mastermind.Tests;

[TestClass]
public class AppConfigTests
{
    private const string Valid = """{ "FieldCount": 4, "RowCount": 10, "FieldColors": ["Red"], "BorderColors": ["Black"], "AnswerColors": ["White"] }""";

    [TestMethod]
    public void ValidSettings_AreRead() => Assert.AreEqual(10, AppConfig.Parse(Valid).RowCount);

    [TestMethod]
    [DataRow("\"RowCount\": 10,", "", DisplayName = "Missing")]
    [DataRow("RowCount", "RowCuont", DisplayName = "Misspelled")]
    [DataRow("[\"Red\"]", "null", DisplayName = "Null")]
    public void WrongSettings_AreRejected(string oldText, string newText) =>
        Assert.ThrowsExactly<JsonException>(() => AppConfig.Parse(Valid.Replace(oldText, newText)));
}
