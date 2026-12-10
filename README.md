# U-Bumper

A small tray app (menu bar on macOS) that keeps your Unity projects on the latest **patch** release of the editor they use.

Unity patch releases are full editor downloads, they aren't announced clearly, and moving a project to one brings up the "missing version" and "are you sure" dialogs. U-Bumper sits next to Unity Hub and:

- notifies you when a new patch is out for a Major.Minor line one of your projects uses (new minor releases get a notice only);
- installs the new patch for you, and optionally removes the old editor once no project needs it;
- lets you pick which projects to move, either **Quick** (rewrites `ProjectVersion.txt`) or **Full** (opens the editor headless so it upgrades the project, then closes);
- has **Remind me later** and **Skip this version**.

> **Status:** early development. The solution scaffold and an empty tray app exist; the features above are being built.

## Requirements

- Windows, macOS or Linux
- The Unity CLI (`unity`, version 1.3 or later), which ships with Unity Hub. U-Bumper drives it rather than reimplementing Hub behaviour.

## Building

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

## Solution layout

The solution lives in `UBumper/` (`UBumper/UBumper.slnx`), with one folder per layer:

| Folder | Projects |
|---|---|
| `Core` | `UBumper.Domain`, `UBumper.Abstractions`, `UBumper.Application` |
| `Infrastructure` | `UBumper.UnityCli` (drives the `unity` CLI), `UBumper.Persistence` (settings), `UBumper.Platform` (start at login) |
| `Presentation` | `UBumper.Desktop` (Avalonia tray app and composition root) |
| `Tests` | One test project per project under test (xUnit v3, Moq) |

## Licence

MIT. See [LICENSE](LICENSE).
