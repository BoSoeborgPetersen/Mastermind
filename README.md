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

## Install

To install the app without the Microsoft Store, open a terminal as administrator in this folder, and run:

```bash
powershell -ExecutionPolicy Bypass -File install.ps1
```

This builds the app, signs it with a certificate that it creates for you, and makes this computer trust that certificate. Uninstall the app like any other app. The certificate then stays in *Trusted People*, where `certlm.msc` can remove it.

## Test

The game itself is in `Mastermind.Core`, which doesn't depend on Windows, so its tests run on any platform:

```bash
dotnet test src/Mastermind.Tests
```

The number of rows, holes and colors can be changed in `src/Mastermind/appsettings.json`.

## Artwork

The pictures and icons are made by the scripts in `artwork`. To change one, edit its script and run it with [uv](https://docs.astral.sh/uv/), for example:

```bash
uv run artwork/cup.py
```
