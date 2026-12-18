# Developing U-Bumper

## Building and testing

Requires the .NET 10 SDK.

```powershell
dotnet build UBumper/UBumper.slnx
```

```powershell
dotnet test --solution UBumper/UBumper.slnx
```

```powershell
dotnet run --project UBumper/Presentation/UBumper.Desktop
```

To try it without touching your real settings, update state or start-at-login entry, point it at a scratch folder first (start at login is left alone and disabled in Settings while the override is set):

```powershell
$env:UBUMPER_DATA_DIR = "$env:TEMP\ubumper-test"; dotnet run --project UBumper/Presentation/UBumper.Desktop
```

U-Bumper offers a newer release only when GitHub's latest one is above the running version. To see that without publishing anything, build as an older version:

```powershell
$env:UBUMPER_DATA_DIR = "$env:TEMP\ubumper-test"; dotnet run --project UBumper/Presentation/UBumper.Desktop -p:Version=0.9.0
```

## Packaging a release

`packaging/publish.sh <rid> [version]` publishes one self-contained, single-file build and packs it into `dist/`. `<rid>` is `win-x64`, `osx-arm64`, `osx-x64` or `linux-x64`; the version defaults to the one in `UBumper/Directory.Build.props`. macOS packages must be built on a Mac (the app bundle is signed ad hoc, which Apple silicon requires), and Linux packages on Linux so the executable bit survives. On Windows, run it from Git Bash.

To release, date the version's section in `CHANGELOG.md`, then push a tag:

```powershell
git tag v1.0.0; git push origin v1.0.0
```

The [Release workflow](../.github/workflows/release.yml) builds and tests, packs all four platforms, and publishes a GitHub release with the packages and that changelog section as its notes. A tag with a hyphen, such as `v1.1.0-beta.1`, makes a pre-release.

## Solution layout

The solution lives in `UBumper/` (`UBumper/UBumper.slnx`), with one folder per layer:

| Folder | Projects |
|---|---|
| `Core` | `UBumper.Domain`, `UBumper.Abstractions`, `UBumper.Application` |
| `Infrastructure` | `UBumper.UnityCli` (drives the `unity` CLI), `UBumper.Persistence` (settings, update state and the single-instance lock), `UBumper.Scheduling` (background update checks), `UBumper.Platform` (opening web pages and folders, start at login), `UBumper.GitHub` (reads U-Bumper's latest release) |
| `Presentation` | `UBumper.Desktop` (Avalonia tray app and composition root) |
| `Tests` | One test project per project under test (xUnit v3, Moq) |

## Coding style

Clean Architecture with dependencies pointing inwards only; explicit types (no `var`); XML docs on every public member; one type per file; StyleCop with warnings as errors. Tests are named `<Method>_<Outcome>_When<Condition>` with `// Arrange`, `// Act`, `// Assert`. Run the tests before opening a pull request.
