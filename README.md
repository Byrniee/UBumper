# U-Bumper

A small tray app (menu bar on macOS) that keeps your Unity projects on the latest **patch** release of the editor they use.

Unity patch releases are full editor downloads, they aren't announced clearly, and moving a project to one brings up the "missing version" and "are you sure" dialogs. U-Bumper sits next to Unity Hub and:

- notifies you when a new patch is out for a Major.Minor line one of your projects uses (new minor releases get a notice only);
- installs the new patch for you, and optionally removes the old editor once no project needs it;
- lets you pick which projects to move, either **Quick** (rewrites `ProjectVersion.txt`) or **Full** (opens the editor headless so it upgrades the project, then closes);
- has **Remind me later** and **Skip this version**.

> **Status:** early development. The tray app is still empty. Underneath it, the Unity CLI adapter, the update check (with snooze, skip and minor-release notices) and the settings store are in place. The tray menu, notifications and install flow are being built on them.

## How updates are worked out

- U-Bumper groups your registered projects by release line (Major.Minor, such as `6000.3`) and finds the newest **final** (`f`) patch of each line. Alpha and beta releases are never offered.
- If an editor of the line is installed, the target comes from `unity editors upgrade --all --dry-run`. If not, U-Bumper reads Unity's release list (`unity releases`) instead.
- Projects on an alpha, beta or experimental editor are not tracked: they get no patch offer and do not count towards minor-release notices.
- **Skip this version** hides that patch for good; a newer patch of the same line is still offered. **Remind me later** hides it for 1 hour, until 20:00 tonight (or 1 hour if it is already past 20:00) or until 09:00 tomorrow, in local time.
- **Minor-release notices** (on by default): when a final minor release comes out that is newer than every minor you use within a major (say `6000.7` while your newest project is on `6000.4`), U-Bumper tells you once. It does not offer to move projects across minors.

## Settings

| Setting | Default |
|---|---|
| Check for updates every | 6 hours (1 hour to 7 days) |
| Remove the old editor once no project uses it | on |
| Default upgrade mode | Quick |
| Start at login | off |
| Notify about new minor releases | on |

Settings (`preferences.json`) and skipped, snoozed and announced versions (`update-state.json`) are kept in `%APPDATA%\UBumper` on Windows, `~/Library/Application Support/UBumper` on macOS and `$XDG_CONFIG_HOME/ubumper` (or `~/.config/ubumper`) on Linux. If a file cannot be read, U-Bumper renames it to `.bak` and starts from the defaults.

## Requirements

- Windows, macOS or Linux
- The Unity CLI (`unity`, version 1.3 or later), which ships with Unity Hub. U-Bumper drives it rather than reimplementing Hub behaviour.

U-Bumper looks for `unity` on the `PATH` first, then in the usual install locations: `%LOCALAPPDATA%\Unity\bin\unity.exe` on Windows, and `~/.local/bin`, `~/.unity/bin`, `/usr/local/bin`, `/opt/homebrew/bin` and `/usr/bin` on macOS and Linux (a tray app started at login does not get your shell's `PATH`).

## How it uses the Unity CLI

| To | U-Bumper runs |
|---|---|
| find patch upgrades | `unity editors upgrade --all --dry-run` |
| find the newest patch of a line with no installed editor, and new minor releases | `unity releases --limit 100 --offset <n>` (every page) |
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
| `Infrastructure` | `UBumper.UnityCli` (drives the `unity` CLI), `UBumper.Persistence` (settings and update state, as JSON), `UBumper.Platform` (start at login) |
| `Presentation` | `UBumper.Desktop` (Avalonia tray app and composition root) |
| `Tests` | One test project per project under test (xUnit v3, Moq) |

## Licence

MIT. See [LICENSE](LICENSE).
