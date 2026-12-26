#:property TargetFramework=net11.0-windows
#:property UseWPF=true
#:property UseWindowsForms=true
#:property PublishAot=false

// Plays Mastermind through its real window: finds the buttons with UI Automation, clicks them with the
// mouse, and reads the pegs from the screen. Plays one game to a win and one to a loss with the mouse,
// and one to a win with the keyboard, without repeated colors and empty holes.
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
using System.Windows.Forms;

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
    Check(Colors().Count == 7, "there are 7 colors");

    Click(ActiveRow()[2]);
    Click(Colors()[5]);
    WaitFor("the clicked hole to be filled", () => ReadPeg(ActiveRow()[2]) == 5);
    Check(ActiveRow()[2].Current.Name == "Hole 3: crimson", "a screen reader can tell what is in the hole");
    Click(Colors()[6]);
    WaitFor("the next hole to be filled", () => ReadPeg(ActiveRow()[3]) == 6);
    Thread.Sleep(300);
    Save("2-picking");

    Win(firstRow);
    Lose(firstRow);

    Click(Find("Colors can repeat").First());
    Click(Find("Holes can be empty").First());
    WaitFor("the other rules to start a new game, where an empty row can't be confirmed",
        () => ActiveRowY() == firstRow && FindCheckButton() is [var check] && !check.Current.IsEnabled);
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
            string answer = otherRules ? PlayWithKeyboard(guess) : Play(guess);
            Console.WriteLine($"  Row {row}: {string.Join(' ', guess.Select(c => (Peg)c))} -> {answer}");
            if (answer == solved) break;
            candidates.RemoveAll(c => Score(c, guess) != answer);
            Check(candidates.Count > 0, "the answers are consistent");
            guess = candidates[0];
        }
        WaitFor("the game to be won", () => Status().StartsWith("Solved in "));
        Thread.Sleep(1200);
        Save(otherRules ? "5-solved-with-other-rules" : "3-solved");
        CheckGameOver();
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
        WaitFor("the game to be lost", () => Status().StartsWith("Not solved"));
        Thread.Sleep(1200);
        Save("4-not-solved");
        CheckGameOver();
        Check(SolutionPegs().Any(p => p != 0), "the solution is revealed");
    }

    void StartNewGame(double firstRow)
    {
        Click(Find("New game").Single());
        WaitFor("the new game to start", () => ActiveRow().Count == fieldCount && ActiveRowY() == firstRow && Status() == $"Guess 1 of {rowCount}");
        Thread.Sleep(300);
        Check(ActiveRow().All(b => ReadPeg(b) == 0), "the first row is empty in a new game");
    }

    // Fills and confirms the active row, and returns its answer pins: 2 = black, 1 = white, 0 = none.
    string Play(int[] colors) => PlayRow(colors, () =>
    {
        // The next hole is selected after each color.
        foreach (int color in colors) Click(Colors()[color]);
        WaitForPegs(colors);
        Click(FindCheckButton().Single());
        SetCursorPos(0, 0); // So that no tooltip covers the pegs.
    });

    string PlayWithKeyboard(int[] colors) => PlayRow(colors, () =>
    {
        Press(Keys.D1);
        Press(Keys.Back);
        foreach (int color in colors) Press(Keys.D0 + color);
        WaitForPegs(colors);
        Press(Keys.Enter);
    });

    string PlayRow(int[] colors, Action play)
    {
        List<AutomationElement> row = ActiveRow();
        double y = ActiveRowY();
        var check = FindCheckButton().Single().Current.BoundingRectangle; // The pins appear in the same place.
        play();
        WaitFor("the row to be confirmed", () => ActiveRow().Count == 0 || ActiveRowY() < y);
        Thread.Sleep(300);
        if (Status().StartsWith("Solved in "))
        {
            Thread.Sleep(900);
            Save("confetti");
            Thread.Sleep(5000); // It falls in front of the pins and the solution.
        }
        return ReadAnswer(check.X + check.Width / 2, check.Y + check.Height / 2, row[0].Current.BoundingRectangle.Width / 60, fieldCount);
    }

    void WaitForPegs(int[] colors) => WaitFor("the row to be filled", () => ActiveRow().Select(ReadPeg).SequenceEqual(colors));

    void CheckGameOver()
    {
        Check(ActiveRow().Count == 0, "no holes can be picked after the game");
        Check(FindCheckButton().Count == 0, "no row can be confirmed after the game");
        Check(Find("Play again").Count > 0, "the game can be played again");
    }

    List<AutomationElement> Find(string name) => FindBy(AutomationElement.NameProperty, name);
    List<AutomationElement> FindId(string id) => FindBy(AutomationElement.AutomationIdProperty, id);

    // Elements that aren't shown aren't found.
    List<AutomationElement> FindBy(AutomationProperty property, string value) =>
        [.. window.FindAll(TreeScope.Descendants, new PropertyCondition(property, value)).Cast<AutomationElement>()
            .Where(e => !e.Current.BoundingRectangle.IsEmpty)
            .OrderBy(e => e.Current.BoundingRectangle.Y).ThenBy(e => e.Current.BoundingRectangle.X)];

    List<AutomationElement> FindCheckButton() => Find("Check the guess");
    // Only sorted from left to right, because the one below the mouse is bigger, so it starts higher.
    List<AutomationElement> Colors() => [.. FindId("Color").OrderBy(e => e.Current.BoundingRectangle.X)];
    List<AutomationElement> ActiveRow() => [.. FindId("Hole").Where(e => e.Current.IsEnabled).OrderBy(e => e.Current.BoundingRectangle.X)];
    double ActiveRowY() => ActiveRow().FirstOrDefault()?.Current.BoundingRectangle.Y ?? 0;
    string Status() => FindId("Status").Single().Current.Name;
    List<int> SolutionPegs() => [.. FindId("Hole").Take(fieldCount).Select(e => ReadPegOn(Color.FromArgb(38, 23, 13), e))];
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

static int ReadPeg(AutomationElement hole) => ReadPegOn(Color.FromArgb(86, 58, 37), hole);

// A hole button is 60 units wide, with a 44 unit peg around a 20 unit hole. The pixel between the edges of those shows the peg, or the board.
static int ReadPegOn(Color board, AutomationElement hole)
{
    var r = hole.Current.BoundingRectangle;
    return (int)ReadColor(r.X + r.Width / 2, r.Y + r.Height / 2 + r.Width / 60 * 14, board);
}

// The answer pins are in two rows, 25 units apart, and fill one column at a time. They are 20 units wide, around an 8 unit hole.
static string ReadAnswer(double centerX, double centerY, double unit, int count) =>
    string.Concat(Enumerable.Range(0, count).Select(i => ReadColor(
        centerX + (i / 2 - ((count + 1) / 2 - 1) / 2.0) * 25 * unit, centerY + ((i % 2 - 0.5) * 25 + 6.5) * unit, Color.FromArgb(70, 42, 24)) switch
    {
        Peg.Empty => 0,
        Peg.White => 1,
        Peg.Black => 2,
        var peg => throw new InvalidOperationException($"answer pin {i + 1} is {peg}"),
    }));

static Peg ReadColor(double x, double y, Color board)
{
    using Bitmap pixel = new(1, 1);
    using (Graphics g = Graphics.FromImage(pixel)) g.CopyFromScreen((int)Math.Round(x), (int)Math.Round(y), 0, 0, pixel.Size);
    Color c = pixel.GetPixel(0, 0);
    // Same order as FieldColors in appsettings.json. Pegs are a bit darker at the bottom.
    Color[] pegs = [board, Color.FromArgb(206, 206, 206), Color.Black, Color.FromArgb(28, 112, 28), Color.FromArgb(54, 86, 184), Color.FromArgb(180, 16, 49), Color.FromArgb(211, 178, 0)];
    return (Peg)Enumerable.Range(0, pegs.Length).MinBy(i => Math.Pow(c.R - pegs[i].R, 2) + Math.Pow(c.G - pegs[i].G, 2) + Math.Pow(c.B - pegs[i].B, 2));
}

static void Press(Keys key)
{
    keybd_event((byte)key, 0, 0, 0);
    Thread.Sleep(30);
    keybd_event((byte)key, 0, KeyUp, 0);
    Thread.Sleep(30);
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
    Rectangle screen = Screen.PrimaryScreen!.Bounds;
    using Bitmap bitmap = new(screen.Width, screen.Height);
    using (Graphics g = Graphics.FromImage(bitmap)) g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
    bitmap.Save(Path.Combine(args[1], name + ".png"));
}

[DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(nint context);
[DllImport("user32.dll")] static extern bool SetForegroundWindow(nint window);
[DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, int data, nint extraInfo);
[DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, nint extraInfo);

enum Peg { Empty, White, Black, Green, Blue, Red, Yellow }

partial class Program { const uint LeftDown = 2, LeftUp = 4, KeyUp = 2; }
