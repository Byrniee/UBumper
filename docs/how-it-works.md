# How U-Bumper works

The details behind the [README](../README.md): what each part of the app does, the rules it follows, and the Unity CLI commands it runs.

## The tray icon

U-Bumper checks a few seconds after it starts, then at the **Check for updates** interval (6 hours by default). **Check now** in the menu runs a check straight away; checks never overlap. The menu shows:

- a status line: checking, up to date (with the time of the last check), how many updates are waiting, Unity CLI not found or too old, or that the last check failed (with the reason underneath);
- one item per waiting update and per minor-release notice, which opens the U-Bumper window at it;
- **U-Bumper 1.1.0 is available** when there is a newer U-Bumper, which opens the window at its release notes;
- **Open U-Bumper**, **Check now**, **Settings…** and **Quit U-Bumper**;
- **How to install the Unity CLI…** when the CLI is missing or older than 1.3.

The icon gets an orange dot while updates are waiting. Clicking the icon opens the U-Bumper window.

Each update gets a small notification next to the tray: bottom-right on Windows and Linux (or the corner nearest the task bar or panel if it is elsewhere), top-right on macOS. It says only which version is out and how many of your projects use its line ("Unity 6000.3.30f1 is available", "4 of your projects use 6000.3"), with **Open** (the U-Bumper window at that update) and **Remind me later** (until 09:00 tomorrow). A new minor release gets a shorter notification with **Release notes** and **Got it**, once. Only one notification is on screen at a time; the rest wait their turn. Closing one with ✕ hides it until the next check.

Only one copy of U-Bumper runs at a time: a second launch exits straight away (it holds `ubumper.lock` in the app-data folder).

## The U-Bumper window

The window has a sidebar on the left and the selected item on the right. Only one is open at a time; opening it again brings it to the front.

- **Updates** lists one entry per release line with a waiting patch, such as `6000.3 → 30f1`, with the number of projects behind it.
- **News** lists a newer U-Bumper, if there is one, and minor-release notices. A notice has **Release notes** and **Got it**, which hides it for good.
- At the bottom: **Settings**, the status of the last check and **Check now**.
- With nothing waiting, it says you're up to date.

An update's page shows the new version, its release date, **Release notes** and whether the patch is installed yet. Below that is a table of the projects behind it, all ticked, one row each with the version it is on now, **Quick** or **Full** (your default upgrade mode to start with) and a pin. Projects on different patches of the line are listed together, each with its own version: with two projects on `6000.3.25f1`, two on `6000.3.27f2` and `6000.3.30f1` out, there is one entry with four rows.

- A project open in Unity is shown but cannot be ticked.
- When a ticked project is set to Full, a note says that Unity's script updater may rewrite obsolete APIs in your scripts, and that committing first is wise.
- **Pin** keeps a project where it is: it is not offered this patch or later ones of the line until you unpin it. Pinned projects are listed under the table (and in Settings) with **Unpin**. A line whose projects are all pinned is not offered.
- When **Remove old editors** is on in Settings, a box under the table names the versions the ticked projects move off, such as "Remove Unity 6000.3.25f1 and 6000.3.27f2 once no project uses them". Untick it to keep them this time.
- **Remind me later ▾** (in 1 hour, tonight, tomorrow, until a project is opened, or skip this version) hides the update.

The main button reads **Install and update 4 projects** (or **Update 4 projects** when the patch is installed already). It then:

1. **Installs** the new patch beside your current editors, carrying the modules of the newest installed editor of the line over (`unity editors upgrade`). The bar shows the download percentage; the installers that follow report no progress, so it then shows which item is installing. Windows may ask for permission to install. **Cancel** stops the install; if it fails, **Retry** or **Back to projects**.
   - Some modules (Android SDK and NDK, OpenJDK, Visual Studio) ask you to accept their licence terms. U-Bumper never accepts them for you: if the CLI refuses to go on without them, the page shows what it said and installs with the terms accepted only when you choose **Accept and install**.
2. **Moves the projects** one at a time, each with its status. A project that is open in Unity by then is skipped; one failure does not stop the rest. **Cancel** stops after the current project: a move that has started is always finished.
3. **Sums up** what was updated, skipped and failed (with the reasons), and whether each old editor was removed or, if not, why. **Done** clears the entry and runs a new check.

Each old version is checked on its own. It is removed only when **Remove the old editor once no project uses it** is on (and the box was left ticked), and only when nothing needs it any more: never the new version, never the Unity CLI's default editor, never a version a running editor uses, and never a version any registered project still records in its own `ProjectVersion.txt` (Unity Hub's own list can be out of date after a Quick move). A project whose folder cannot be read counts with the version Unity Hub lists, so the editor is kept. If any of this cannot be checked, the editor is kept.

## New versions of U-Bumper

At each check, and on **Check now**, U-Bumper also asks GitHub for its latest release (`https://api.github.com/repos/Byrniee/UBumper/releases/latest`). This does not depend on the Unity CLI. The request identifies itself only as `U-Bumper` and sends nothing about you or your projects. Beta releases are ignored.

When the release is newer than the copy you are running:

- **News** lists it, with the release notes and a **Download** button that opens the release page. U-Bumper never downloads or installs anything itself;
- the tray menu shows **U-Bumper 1.1.0 is available**;
- a notification appears once for that release, with **Open** (the window at the release notes) and ✕.

The entry and menu item stay until you are up to date. The notes are those of the latest release only, shown as plain text. If GitHub cannot be reached, nothing changes and no error is shown. Turn all of this off with **Tell me when a new version of U-Bumper comes out** in Settings.

## How updates are worked out

- U-Bumper groups your registered projects by release line (Major.Minor, such as `6000.3`) and finds the newest **final** (`f`) patch of each line. Alpha and beta releases are never offered.
- If an editor of the line is installed, the target comes from `unity editors upgrade --all --dry-run`. If not, U-Bumper reads Unity's release list (`unity releases`) instead. The release list (about 1,500 releases, 15 CLI calls) is kept for 12 hours, so a line with no installed editor, and a new minor release, can be noticed up to 12 hours late.
- Before each check U-Bumper runs `unity --version`; if the CLI is missing or older than 1.3 it skips the check and says so in the menu.
- Projects on an alpha, beta or experimental editor are not tracked: they get no patch offer and do not count towards minor-release notices.
- **Skip this version** hides that patch for good; a newer patch of the same line is still offered. **Remind me later** hides it for 1 hour, until 20:00 tonight (or 1 hour if it is already past 20:00) or until 09:00 tomorrow, in local time. The notification's **Remind me later** is always until tomorrow.
- **Until a project is opened** (in the window only) hides the update, and any newer patch of its line, until you open a registered project on that line. It comes back at the next check after that, so within one check interval, or straight away with **Check now**. U-Bumper judges this by the project's last-modified time (`unity projects`), which is the project folder's: Unity changes it when it opens and closes a project. So a project already open when you snooze counts when you close it, and anything else that adds or removes a file at the top of the project folder, such as a version control checkout, counts too.
- Pinned projects are left out of the check: they get no offer and do not count towards the number of projects behind a patch.
- **Minor-release notices** (on by default): when a final minor release comes out that is newer than every minor you use within a major (say `6000.7` while your newest project is on `6000.4`), U-Bumper tells you once. It does not offer to move projects across minors.

## Settings

**Settings…** in the tray menu opens the Settings window (one at a time; choosing it again brings the open one to the front). **Save** applies every change together and closes the window; **Cancel** (or closing the window) throws the changes away. If something cannot be saved, the reason appears above the buttons and the window stays open.

| Setting | Default | Choices |
|---|---|---|
| Theme | System | System (follows the operating system), Light or Dark |
| Accent colour | Teal | Teal, Blue, Indigo, Purple, Pink, Orange, Green or Graphite |
| Check for updates | every 6 hours | every hour, 3 hours, 6 hours, 12 hours, day or 7 days |
| Tell me when a new minor release comes out | on | on or off |
| Tell me when a new version of U-Bumper comes out | on | on or off |
| Default upgrade mode | Quick | Quick or Full |
| Remove the old editor once no project uses it | on | on or off |
| Start U-Bumper when I log in | off | on or off |

A new check interval applies as soon as you save: the next check is moved to one new interval after the last check, or runs straight away if that time has passed. You do not need to restart U-Bumper.

The theme and accent colour change straight away while you choose, so you can see them; **Cancel** puts the saved ones back. Every accent keeps white text on it readable (at least 5:1 contrast). An accent colour set by hand in `preferences.json` (`#` and six hex digits) is offered as **Custom**.

**Skipped and snoozed** lists every skipped version and every snooze still running, with when it ends or which project it is waiting for. **Restore** offers that version again at once (it does not wait for Save) and starts a check, so its popup comes back if it still applies. If a check is already running, the restored version shows up from the next one. **Pinned projects** lists the pinned projects with **Unpin**, which also takes effect at once and starts a check.

**About** shows U-Bumper's version, the Unity CLI's version and whether it is usable, links to this repository and README, and the data folder with an **Open data folder** button.

### Start at login

Turning **Start U-Bumper when I log in** on adds an entry that starts this copy of U-Bumper; turning it off removes it:

| OS | Entry |
|---|---|
| Windows | A `UBumper` value in `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` holding the quoted path of `UBumper.exe`. It shows up under Startup apps in Settings and Task Manager. |
| macOS | A LaunchAgent, `~/Library/LaunchAgents/com.byrniee.ubumper.plist`, with `RunAtLoad`. It takes effect from your next login. |
| Linux | An autostart file, `$XDG_CONFIG_HOME/autostart/ubumper.desktop` (or `~/.config/autostart/ubumper.desktop`), for desktops that follow the XDG autostart spec. |

If the operating system refuses the change, Settings shows why and saves nothing, so the setting always matches the entry. Each time U-Bumper starts it checks the entry against the setting: an entry that points at a different or missing copy (after you move or reinstall U-Bumper) is replaced, one you removed by hand comes back while the setting is on, and one left behind while the setting is off is removed. Start at login needs the U-Bumper app itself; it is refused when U-Bumper runs through `dotnet UBumper.dll`. On Windows, if you turn U-Bumper off under Startup apps, Windows keeps the entry but skips it; turn it back on there.

Settings (`preferences.json`) and skipped, snoozed and announced versions (of Unity and U-Bumper) and pinned projects (`update-state.json`) are kept in `%APPDATA%\UBumper` on Windows, `~/Library/Application Support/UBumper` on macOS and `$XDG_CONFIG_HOME/ubumper` (or `~/.config/ubumper`) on Linux. If a file cannot be read, U-Bumper renames it to `.bak` and starts from the defaults.

U-Bumper writes a log to the `logs` folder inside that folder (**Open data folder** in Settings gets you there): one file a day, such as `ubumper-20261218.log`, kept for 14 days, with a new file started if a day's log reaches 10 MB. It records Information and above: startup, background checks, installs, project moves, removed editors and anything that failed, including crashes. Attach it when you report a problem.

| Environment variable | Effect |
|---|---|
| `UBUMPER_DATA_DIR` | A full path to use instead of the folder above, for settings, update state, logs and the single-instance lock. Use it for manual testing so your real settings and skipped versions are never touched. While it is set, U-Bumper also leaves the start-at-login entry (Run key, LaunchAgent or autostart file) alone: it does not sync it at startup, and the Settings box for it is disabled. A relative path is ignored. |

## Finding the Unity CLI

U-Bumper drives the Unity CLI (`unity`, version 1.3 or later) rather than reimplementing Hub behaviour. U-Bumper looks for `unity` on the `PATH` first, then in the usual install locations: `%LOCALAPPDATA%\Unity\bin\unity.exe` on Windows, and `~/.local/bin`, `~/.unity/bin`, `/usr/local/bin`, `/opt/homebrew/bin` and `/usr/bin` on macOS and Linux (a tray app started at login does not get your shell's `PATH`).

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
| remove an editor no project uses | `unity uninstall <version> --yes`; on Windows, run again as administrator (a UAC prompt) when the CLI reports `UNINSTALL_ELEVATION_NEEDS_TERMINAL` |
| move a project, **Full** | `unity run <project> --editor-version <version>` (batch mode; returns when the editor quits) |
| move a project, **Quick** | no command: U-Bumper rewrites `ProjectSettings/ProjectVersion.txt` itself |

Every command runs with `--json --no-banner --non-interactive --no-color --no-pager` (installs use `--format ndjson` instead of `--json`, so their progress can be read line by line) and with standard input closed, so it can never wait on a prompt. Why these commands were chosen, and how the CLI behaves on each platform, is in [cli-notes.md](cli-notes.md).
