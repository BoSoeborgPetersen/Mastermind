# Mastermind

The Mastermind board game as a WinUI 3 desktop app (.NET 11, Windows App SDK 2).

## Build and run

Requires Windows 10 1809 (build 17763) or later and the .NET 11 SDK, or Visual Studio 2026 with the WinUI workload.

- **Visual Studio:** open `src/Mastermind.slnx`, and run the `Mastermind (Package)` profile.
- **Command line (unpackaged):**

  ```bash
  dotnet run --project src/Mastermind -p:Platform=x64 -p:WindowsPackageType=None --launch-profile "Mastermind (Unpackaged)"
  ```

  `WindowsPackageType=None` is needed, because the project is packaged as MSIX by default. The matching Windows App Runtime must be installed.

The game logic tests run on any platform:

```bash
dotnet test src/Mastermind.Tests
```

The number of rows, fields and colors can be changed in `src/Mastermind/appsettings.json`.
