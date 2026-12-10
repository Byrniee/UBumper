# U-Bumper

A small tray app (menu bar on macOS) that keeps your Unity projects on the latest **patch** release of the editor they use.

Unity patch releases are full editor downloads, they aren't announced clearly, and moving a project to one brings up the "missing version" and "are you sure" dialogs. U-Bumper sits next to Unity Hub and:

- notifies you when a new patch is out for a Major.Minor line one of your projects uses (new minor releases get a notice only);
- installs the new patch for you, and optionally removes the old editor once no project needs it;
- lets you pick which projects to move, either **Quick** (rewrites `ProjectVersion.txt`) or **Full** (opens the editor headless so it upgrades the project, then closes);
- has **Remind me later** and **Skip this version**.

> **Status:** early development. The tray app is still empty. Underneath it, the Unity CLI adapter is in place: it reads editors, releases and projects, installs and removes editors, upgrades projects, and rewrites `ProjectVersion.txt`. The features above are being built on it.

## Requirements

- Windows, macOS or Linux
- The Unity CLI (`unity`, version 1.3 or later), which ships with Unity Hub. U-Bumper drives it rather than reimplementing Hub behaviour.

U-Bumper looks for `unity` on the `PATH` first, then in the usual install locations: `%LOCALAPPDATA%\Unity\bin\unity.exe` on Windows, and `~/.local/bin`, `~/.unity/bin`, `/usr/local/bin`, `/opt/homebrew/bin` and `/usr/bin` on macOS and Linux (a tray app started at login does not get your shell's `PATH`).

## How it uses the Unity CLI

| To | U-Bumper runs |
|---|---|
| find patch upgrades | `unity editors upgrade --all --dry-run` |
| list installed editors and registered projects | `unity editors --installed`, `unity projects --all --long` |
| get a release's changeset | `unity editors info <version>` |
| install a patch (modules carried over, old editor kept) | `unity editors upgrade <installed version> --yes` |
| remove an editor no project uses | `unity uninstall <version> --yes` |
| move a project, **Full** | `unity run <project> --editor-version <version>` (batch mode; returns when the editor quits) |
| move a project, **Quick** | no command: U-Bumper rewrites `ProjectSettings/ProjectVersion.txt` itself |

Every command runs with `--json --no-banner --non-interactive --no-color --no-pager` and with standard input closed, so it can never wait on a prompt. Why these commands were chosen, and how the CLI behaves on each platform, is in [docs/cli-notes.md](docs/cli-notes.md).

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
