#:property TargetFramework=net11.0-windows
#:property UseWPF=true
#:property UseWindowsForms=true
#:property PublishAot=false

// Plays Mastermind through its real window: finds the buttons with UI Automation, clicks them with the
// mouse, and reads the pegs from the screen. Plays one game to a win, one to a loss, and one to a win
// without repeated colors and empty holes.
//
// The board size is read from the appsettings.json next to Mastermind.exe.
//
// Usage: dotnet run src/PlayGame/PlayGame.cs -- <path to Mastermind.exe, or <package family name>!App if it is installed> <screenshot folder>
// Don't use the mouse while it runs.

using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Automation;

SetProcessDpiAwarenessContext(-4); // Per monitor, so that UI Automation, mouse and screenshots use the same pixels.
Directory.CreateDirectory(args[1]);

using Process app = StartApp(args[0]);
try
{
    WaitFor("the window to open", () => { app.Refresh(); return app.MainWindowHandle != 0; }, seconds: 60);
    using JsonDocument settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(app.MainModule!.FileName)!, "appsettings.json")));
    int fieldCount = settings.RootElement.GetProperty("FieldCount").GetInt32();
    int rowCount = settings.RootElement.GetProperty("RowCount").GetInt32();
    string solved = new('2', fieldCount);
    Console.WriteLine($"Playing with {fieldCount} fields and {rowCount} rows.");

    AutomationElement window = AutomationElement.FromHandle(app.MainWindowHandle);
    Check(app.MainWindowTitle == "Mastermind", $"the window title is '{app.MainWindowTitle}'");
    WaitFor("the board to appear", () => ActiveRow().Count == fieldCount);
    SetForegroundWindow(app.MainWindowHandle);
    Thread.Sleep(1000);
    Save("1-start");

    double firstRow = ActiveRowY();
    Check(!PickerIsOpen(), "the color picker is closed at the start");

    Click(ActiveRow()[0]);
    WaitFor("the color picker to open", PickerIsOpen);
    Check(Find("Color").Count == 7, "the color picker shows 7 colors");
    Thread.Sleep(300);
    Save("2-color-picker");
    Click(Find("New game").Single());
    WaitFor("restarting to close the color picker", () => !PickerIsOpen());

    Click(ActiveRow()[0]);
    WaitFor("the color picker to open again", PickerIsOpen);
    Click(Find("Confirm row").Single());
    WaitFor("confirming to close the color picker", () => !PickerIsOpen());

    Win(firstRow);
    Lose(firstRow);

    Click(Find("Colors can repeat").First());
    Click(Find("Holes can be empty").First());
    WaitFor("the other rules to start a new game, where an empty row can't be confirmed",
        () => ActiveRowY() == firstRow && Find("Confirm row") is [var confirm] && !confirm.Current.IsEnabled);
    Win(firstRow, otherRules: true);

    app.Refresh();
    Check(!app.HasExited, "the app is still running");
    Console.WriteLine("Played all games without problems.");
    return 0;

    void Win(double firstRow, bool otherRules = false)
    {
        StartNewGame(firstRow);
        // Always guess the first code that fits all answers so far. With 4 fields this needs at most 9 guesses, and with 6 rarely more than 10.
        List<int[]> candidates = [[]];
        for (int i = 0; i < fieldCount; i++) candidates = [.. from code in candidates from color in Enumerable.Range(0, 7) select (int[])[.. code, color]];
        int[] guess = [.. Enumerable.Range(0, fieldCount).Select(i => Math.Max(0, i - fieldCount / 2 + 1))];
        if (otherRules)
        {
            candidates.RemoveAll(c => c.Contains(0) || c.Distinct().Count() < fieldCount);
            guess = candidates[0];
        }
        for (int row = 1; ; row++)
        {
            Check(row <= rowCount, $"the code is solved within {rowCount} rows");
            string answer = Play(guess);
            Console.WriteLine($"  Row {row}: {string.Join(' ', guess.Select(c => (Peg)c))} -> {answer}");
            if (answer == solved) break;
            candidates.RemoveAll(c => Score(c, guess) != answer);
            Check(candidates.Count > 0, "the answers are consistent");
            guess = candidates[0];
        }
        WaitFor("'Solved' to appear", () => Find("Solved").Count == 1);
        Thread.Sleep(300);
        Save(otherRules ? "5-solved-with-other-rules" : "3-solved");
        CheckGameOver();
        Check(Find("Not solved").Count == 0, "'Not solved' is not shown");
        Check(SolutionPegs().SequenceEqual(guess), "the revealed solution is the winning guess");
    }

    void Lose(double firstRow)
    {
        StartNewGame(firstRow);
        // A code can consist of only empty holes, so start over in the rare case that this solves it.
        for (int row = 1; row <= rowCount; row++)
        {
            if (Play(new int[fieldCount]) != solved) continue;
            StartNewGame(firstRow);
            row = 0;
        }
        WaitFor("'Not solved' to appear", () => Find("Not solved").Count == 1);
        Thread.Sleep(300);
        Save("4-not-solved");
        CheckGameOver();
        Check(Find("Solved").Count == 0, "'Solved' is not shown");
        Check(SolutionPegs().Any(p => p != 0), "the solution is revealed");
    }

    void StartNewGame(double firstRow)
    {
        Click(Find("New game").Single());
        WaitFor("the new game to start", () => ActiveRow().Count == fieldCount && ActiveRowY() == firstRow
            && Find("Solved").Count == 0 && Find("Not solved").Count == 0);
        Thread.Sleep(300);
        Check(ActiveRow().All(b => ReadPeg(b) == 0), "the first row is empty in a new game");
    }

    // Fills and confirms the active row, and returns its answer pins: 2 = black, 1 = white, 0 = none.
    string Play(int[] colors)
    {
        List<AutomationElement> row = ActiveRow();
        for (int i = 0; i < colors.Length; i++)
        {
            if (colors[i] == 0) continue;
            Click(row[i]);
            WaitFor("the color picker to open", PickerIsOpen);
            Click(Find("Color")[^(7 - colors[i])]); // Counted from the end, because the empty hole isn't always there.
            WaitFor("the color picker to close", () => !PickerIsOpen());
            WaitFor($"hole {i + 1} to become {(Peg)colors[i]}", () => ReadPeg(row[i]) == colors[i]);
        }

        double y = ActiveRowY();
        Click(Find("Confirm row").Single());
        WaitFor("the row to be confirmed", () => ActiveRow().Count == 0 || ActiveRowY() < y);
        Thread.Sleep(300);
        return ReadAnswer(row[0], fieldCount);
    }

    void CheckGameOver()
    {
        Check(ActiveRow().Count == 0, "no holes can be picked after the game");
        Check(Find("Confirm row").Count == 0, "no row can be confirmed after the game");
    }

    // Elements that aren't shown aren't found.
    List<AutomationElement> Find(string name) =>
        [.. window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name)).Cast<AutomationElement>()
            .Where(e => !e.Current.BoundingRectangle.IsEmpty)
            .OrderBy(e => e.Current.BoundingRectangle.Y).ThenBy(e => e.Current.BoundingRectangle.X)];

    List<AutomationElement> ActiveRow() => [.. Find("Pick color").Where(e => e.Current.IsEnabled)];
    double ActiveRowY() => ActiveRow().FirstOrDefault()?.Current.BoundingRectangle.Y ?? 0;
    bool PickerIsOpen() => Find("Color").Count > 0;
    List<int> SolutionPegs() => [.. Find("Pick color").Take(fieldCount).Select(ReadPeg)];
}
catch (Exception e)
{
    Save("failed");
    app.Refresh();
    Console.Error.WriteLine($"FAILED: {(app.HasExited ? "the app exited. " : "")}{e.Message}");
    return 1;
}
finally
{
    if (!app.HasExited) app.Kill();
}

static Process StartApp(string app)
{
    if (!app.EndsWith("!App")) return Process.Start(new ProcessStartInfo(Path.GetFullPath(app)) { WorkingDirectory = Path.GetTempPath() })!;

    Process.Start("explorer.exe", $@"shell:AppsFolder\{app}").Dispose(); // Like the Start menu does.
    Process[] started = [];
    WaitFor("the app to start", () => (started = Process.GetProcessesByName("Mastermind")) is not [], seconds: 60);
    return started[0];
}

static string Score(int[] a, int[] b)
{
    int black = a.Zip(b).Count(p => p.First == p.Second);
    int total = Enumerable.Range(0, 7).Sum(c => Math.Min(a.Count(x => x == c), b.Count(x => x == c)));
    return new string('2', black) + new string('1', total - black) + new string('0', a.Length - total);
}

// A hole button is 60 units wide, with a 40 unit peg around a 20 unit hole. The pixel between the edges of those shows the peg.
static int ReadPeg(AutomationElement hole)
{
    var r = hole.Current.BoundingRectangle;
    return (int)ReadColor(r.X + r.Width / 2, r.Y + r.Height / 2 + r.Width / 60 * 14);
}

// The answer pins are 30 units apart, ending 4 units left of the holes. They are 20 units wide, around a 10 unit hole.
static string ReadAnswer(AutomationElement firstHole, int count)
{
    var r = firstHole.Current.BoundingRectangle;
    double unit = r.Width / 60;
    return string.Concat(Enumerable.Range(0, count).Select(i => ReadColor(r.X + (30 * (i - count) + 11) * unit, r.Y + r.Height / 2 + 7 * unit) switch
    {
        Peg.Empty => 0,
        Peg.White => 1,
        Peg.Black => 2,
        var peg => throw new InvalidOperationException($"answer pin {i + 1} is {peg}"),
    }));
}

static Peg ReadColor(double x, double y)
{
    using Bitmap pixel = new(1, 1);
    using (Graphics g = Graphics.FromImage(pixel)) g.CopyFromScreen((int)Math.Round(x), (int)Math.Round(y), 0, 0, pixel.Size);
    Color c = pixel.GetPixel(0, 0);
    // Same order as FieldColors in appsettings.json. An empty hole shows the board (sienna).
    Color[] pegs = [Color.Sienna, Color.White, Color.Black, Color.Green, Color.Blue, Color.Red, Color.Yellow];
    return (Peg)Enumerable.Range(0, pegs.Length).MinBy(i => Math.Pow(c.R - pegs[i].R, 2) + Math.Pow(c.G - pegs[i].G, 2) + Math.Pow(c.B - pegs[i].B, 2));
}

static void Click(AutomationElement element)
{
    var r = element.Current.BoundingRectangle;
    SetCursorPos((int)(r.X + r.Width / 2), (int)(r.Y + r.Height / 2));
    Thread.Sleep(50);
    mouse_event(LeftDown, 0, 0, 0, 0);
    Thread.Sleep(50);
    mouse_event(LeftUp, 0, 0, 0, 0);
}

static void WaitFor(string what, Func<bool> condition, int seconds = 10)
{
    Stopwatch time = Stopwatch.StartNew();
    while (!condition())
    {
        if (time.Elapsed.TotalSeconds > seconds) throw new TimeoutException($"timed out waiting for {what}");
        Thread.Sleep(100);
    }
}

static void Check(bool ok, string what)
{
    if (!ok) throw new InvalidOperationException($"expected: {what}");
    Console.WriteLine($"ok: {what}");
}

void Save(string name)
{
    Rectangle screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
    using Bitmap bitmap = new(screen.Width, screen.Height);
    using (Graphics g = Graphics.FromImage(bitmap)) g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
    bitmap.Save(Path.Combine(args[1], name + ".png"));
}

[DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(nint context);
[DllImport("user32.dll")] static extern bool SetForegroundWindow(nint window);
[DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, int data, nint extraInfo);

enum Peg { Empty, White, Black, Green, Blue, Red, Yellow }

partial class Program { const uint LeftDown = 2, LeftUp = 4; }
