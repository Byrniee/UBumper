# U-Bumper

A small tray app (menu bar on macOS) that keeps your Unity projects on the latest **patch** release of the editor they use.

Unity patch releases are full editor downloads, they aren't announced clearly, and moving a project to one brings up the "missing version" and "are you sure" dialogs. U-Bumper sits next to Unity Hub and:

- notifies you when a new patch is out for a Major.Minor line one of your projects uses (new minor releases get a notice only);
- installs the new patch for you, and optionally removes the old editor once no project needs it;
- lets you pick which projects to move, either **Quick** (rewrites `ProjectVersion.txt`) or **Full** (opens the editor headless so it upgrades the project, then closes);
- has **Remind me later** and **Skip this version**.

> **Status:** early development. The tray icon checks for updates in the background and shows a popup for each one; **Update** installs the patch and moves the projects you choose. The settings window and start at login come next, then packaging.

## The tray icon

U-Bumper checks a few seconds after it starts, then every **Check for updates every** interval (6 hours by default). **Check now** in the menu runs a check straight away; checks never overlap. The menu shows:

- a status line: checking, up to date (with the time of the last check), how many updates are waiting, Unity CLI not found or too old, or that the last check failed (with the reason underneath);
- one item per waiting update and per minor-release notice, which reopens its popup;
- **Check now**, **Settings…** (coming soon) and **Quit U-Bumper**;
- **How to install the Unity CLI…** when the CLI is missing or older than 1.3.

The icon gets an orange dot while updates are waiting.

Each update gets a small popup next to the tray: bottom-right on Windows and Linux (or the corner nearest the task bar or panel if it is elsewhere), top-right on macOS. It names the new version, its release line, the projects behind it and its release date, with **Update**, **Remind me later ▾** (1 hour, tonight, tomorrow), **Skip this version** and **Release notes** (Unity's "What's new" page). A new minor release gets a shorter popup with **Release notes** and **OK**, once. Only one popup is on screen at a time; the rest wait their turn. Closing a popup with ✕ hides it until the next check.

Only one copy of U-Bumper runs at a time: a second launch exits straight away (it holds `ubumper.lock` in the app-data folder).

## The Update window

**Update** in a popup opens the Update window. Only one is open at a time: choosing **Update** for another line while one is open brings the open window to the front. It has four steps:

1. **Install.** Installs the new patch beside your current editors, carrying the modules of the newest installed editor of the line over (`unity editors upgrade`). The bar shows the download percentage; the installers that follow report no progress, so it then shows which item is installing. Windows may ask for permission to install. **Cancel** stops the install. This step is skipped when the patch is installed already.
   - Some modules (Android SDK and NDK, OpenJDK, Visual Studio) ask you to accept their licence terms. U-Bumper never accepts them for you: if the CLI refuses to go on without them, the window shows what it said and installs with the terms accepted only when you choose **Accept and install**.
2. **Projects.** A checklist of the projects behind the new patch, all ticked, each with **Quick** or **Full** (your default upgrade mode to start with). A project open in Unity is shown but cannot be ticked. When a ticked project is set to Full, a note says that Unity's script updater may rewrite obsolete APIs in your scripts, and that committing first is wise.
3. **Upgrading.** The projects are moved one at a time, each with its status. A project that is open in Unity by then is skipped; one failure does not stop the rest. **Cancel** stops after the current project: a move that has started is always finished.
4. **Summary.** What was updated, skipped and failed (with the reasons), and whether each old editor was removed or, if not, why. **Done** closes the window and runs a new check so the tray catches up.

An old editor is removed only when **Remove the old editor once no project uses it** is on, and only when nothing needs it any more: never the new version, never the Unity CLI's default editor, never a version a running editor uses, and never a version any registered project still records in its own `ProjectVersion.txt` (Unity Hub's own list can be out of date after a Quick move). A project whose folder cannot be read counts with the version Unity Hub lists, so the editor is kept. If any of this cannot be checked, the editor is kept.

## How updates are worked out

- U-Bumper groups your registered projects by release line (Major.Minor, such as `6000.3`) and finds the newest **final** (`f`) patch of each line. Alpha and beta releases are never offered.
- If an editor of the line is installed, the target comes from `unity editors upgrade --all --dry-run`. If not, U-Bumper reads Unity's release list (`unity releases`) instead. The release list (about 1,500 releases, 15 CLI calls) is kept for 12 hours, so a line with no installed editor, and a new minor release, can be noticed up to 12 hours late.
- Before each check U-Bumper runs `unity --version`; if the CLI is missing or older than 1.3 it skips the check and says so in the menu.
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

| Environment variable | Effect |
|---|---|
| `UBUMPER_DATA_DIR` | A full path to use instead of the folder above, for settings, update state and the single-instance lock. Use it for manual testing so your real settings and skipped versions are never touched. A relative path is ignored. |

## Requirements

- Windows, macOS or Linux
- The Unity CLI (`unity`, version 1.3 or later), which ships with Unity Hub. U-Bumper drives it rather than reimplementing Hub behaviour.

U-Bumper looks for `unity` on the `PATH` first, then in the usual install locations: `%LOCALAPPDATA%\Unity\bin\unity.exe` on Windows, and `~/.local/bin`, `~/.unity/bin`, `/usr/local/bin`, `/opt/homebrew/bin` and `/usr/bin` on macOS and Linux (a tray app started at login does not get your shell's `PATH`).

## How it uses the Unity CLI

| To | U-Bumper runs |
|---|---|
| find patch upgrades | `unity editors upgrade --all --dry-run` |
| find the newest patch of a line with no installed editor, and new minor releases | `unity releases --limit 100 --offset <n>` (every page) |
| check the CLI is installed and recent enough | `unity --version` |
| list installed editors and registered projects | `unity editors --installed`, `unity projects --all --long` |
| get a release's changeset | `unity editors info <version>` |
| install a patch (modules carried over, old editor kept) | `unity editors upgrade <installed version> --yes --format ndjson`, with `--accept-eula` only after you accept the licence terms |
| install a patch of a line with no editor installed | `unity install <version> --yes --format ndjson` |
| see which projects are open | `unity editors running` |
| remove an editor no project uses | `unity uninstall <version> --yes` |
| move a project, **Full** | `unity run <project> --editor-version <version>` (batch mode; returns when the editor quits) |
| move a project, **Quick** | no command: U-Bumper rewrites `ProjectSettings/ProjectVersion.txt` itself |

Every command runs with `--json --no-banner --non-interactive --no-color --no-pager` (installs use `--format ndjson` instead of `--json`, so their progress can be read line by line) and with standard input closed, so it can never wait on a prompt. Why these commands were chosen, and how the CLI behaves on each platform, is in [docs/cli-notes.md](docs/cli-notes.md).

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

To try it without touching your real settings and update state, point it at a scratch folder first:

```powershell
$env:UBUMPER_DATA_DIR = "$env:TEMP\ubumper-test"; dotnet run --project UBumper/Presentation/UBumper.Desktop
```

## Solution layout

The solution lives in `UBumper/` (`UBumper/UBumper.slnx`), with one folder per layer:

| Folder | Projects |
|---|---|
| `Core` | `UBumper.Domain`, `UBumper.Abstractions`, `UBumper.Application` |
| `Infrastructure` | `UBumper.UnityCli` (drives the `unity` CLI), `UBumper.Persistence` (settings, update state and the single-instance lock), `UBumper.Scheduling` (background update checks), `UBumper.Platform` (opening web pages; start at login later) |
| `Presentation` | `UBumper.Desktop` (Avalonia tray app and composition root) |
| `Tests` | One test project per project under test (xUnit v3, Moq) |

## Licence

MIT. See [LICENSE](LICENSE).
