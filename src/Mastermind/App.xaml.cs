namespace Mastermind;

public partial class App : Application
{
    private readonly IServiceProvider services = ConfigureServices();
    private Window? window;

    public App() => InitializeComponent();

    private static ServiceProvider ConfigureServices() => new ServiceCollection()
        // AppContext.BaseDirectory also works when running unpackaged, where Package.Current throws.
        .AddSingleton<IConfiguration>(_ => new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build())
        .AddSingleton<AppConfig>()
        .AddSingleton(Random.Shared)
        .AddSingleton<TacticEngine>()
        .AddSingleton<GameBoardVM>()
        .AddSingleton<ColorPickerVM>()
        .AddSingleton<MainVM>()
        .AddSingleton<MainWindow>()
        .BuildServiceProvider();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = services.GetRequiredService<MainWindow>();
        window.Activate();
    }
}
