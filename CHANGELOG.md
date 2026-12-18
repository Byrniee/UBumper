# Changelog

All notable changes to U-Bumper are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.2.0] - 2026-12-18

### Added

- U-Bumper keeps a log, one file a day in the `logs` folder of its data folder, kept for 14 days. It records what
  U-Bumper did and anything that failed, including crashes.

### Fixed

- Old editors were never removed on Windows: editors the Hub installs under `Program Files` need administrator rights
  to delete, and the Unity CLI refuses to ask for them in a non-interactive run. U-Bumper now asks Windows (a UAC
  prompt) and runs the uninstall as administrator. If you decline, or on macOS and Linux, the summary says the editor
  needs administrator rights and keeps it ([#4](https://github.com/Byrniee/UBumper/issues/4)).
- A run with `UBUMPER_DATA_DIR` set (a manual test) removed the installed copy's start-at-login entry, because the
  test folder's default settings have start at login off. While the override is set, U-Bumper no longer syncs the
  entry at startup, and the start-at-login box in Settings is disabled with a note saying why.

## [1.1.0] - 2026-12-14

### Added

- U-Bumper tells you when a newer version of itself is on GitHub: an entry under **News** with the release notes and a
  **Download** button, a tray menu item and a notification shown once. A setting, on by default, turns it off
  ([#3](https://github.com/Byrniee/UBumper/issues/3)).
- **Remind me later** in the U-Bumper window can hide an update **Until a project is opened**: the patch, and any
  newer one of its line, stays hidden until a registered project on that line is opened, and comes back at the next
  check ([#1](https://github.com/Byrniee/UBumper/issues/1)).

## [1.0.0] - 2026-12-14

### Added

- Cross-platform tray app scaffold (Avalonia, .NET 10).
- Unity CLI adapter: reads installed editors, registered projects, available patch upgrades, release details and
  running editors; reads and writes `ProjectVersion.txt`; upgrades a project headless with `unity run`.
- Update check: for each Major.Minor line a registered project uses, finds the newest final (`f`) patch and the
  projects behind it, leaving out skipped and snoozed versions. Lines with no installed editor are looked up in
  Unity's release list. Projects on alpha, beta or experimental editors are listed but not tracked.
- Minor-release notices: announces, once per line, a final minor release newer than every minor in use.
- Snooze (1 hour, tonight at 20:00, tomorrow at 09:00) and Skip this version.
- Settings: check interval (1 hour to 7 days, default 6 hours), remove old editors (default on), default upgrade
  mode (default Quick), start at login (default off) and minor-release notices (default on).
- Settings and update state are kept as JSON in the per-user app-data folder, written atomically; an unreadable
  file is kept as `.bak` and the defaults are used.
- Background checks: a few seconds after start, then every check interval (re-read after each check), plus
  **Check now**; checks never overlap. Each check first makes sure the Unity CLI is installed and is 1.3 or later.
- Unity's release list is kept for 12 hours instead of being read (about 15 CLI calls) on every check.
- Tray menu: status line (checking, up to date, N updates available, Unity CLI not found or too old, last check
  failed), one item per waiting update and minor-release notice, Open U-Bumper, Check now, Settings… and Quit.
  The icon gets a dot while updates are waiting; clicking it opens the U-Bumper window.
- Notification next to the tray: "Unity X is available" and how many projects use its line, with Open and
  Remind me later (until tomorrow). Minor-release notices get their own notification and are recorded once shown.
  One notification at a time; the rest queue.
- U-Bumper window (light, native style): a sidebar of waiting updates (one per release line) and minor-release
  news, Settings, the check status and Check now. An update's page lists the projects behind it in a table, each
  with its current version, Quick or Full and a pin; the button installs the patch if needed (download progress,
  Cancel, Retry, and asking before accepting any module licence terms) and then moves the ticked projects one at
  a time with per-project status and Cancel between projects, then summarises what was updated, skipped and
  failed. Remind me later (1 hour, tonight, tomorrow) and Skip this version are on the page.
- Pinned projects: a pinned project is not offered patches until it is unpinned, from its update's page or
  Settings. Pins are kept in `update-state.json`.
- Appearance settings: System, Light or Dark theme, and one of eight accent colours (all keep white text at 5:1
  or better). Changes preview live and are put back on Cancel.
- Removing old editors can be turned off for a single run with a box that names the versions being replaced.
- Removing the old editors (when the setting is on): each replaced version separately, only when no registered project's own `ProjectVersion.txt`
  still uses it, and never the new version, the default editor or a version a running editor uses. The summary
  says why an editor was kept.
- Installs stream the Unity CLI's NDJSON progress (`--format ndjson`).
- Settings window, one at a time, from the tray menu: check interval (every 1, 3, 6 or 12 hours, every day or
  every 7 days; an interval saved outside these is kept on offer), minor-release notices, default upgrade mode,
  remove old editors and start at login, saved together with Save or thrown away with Cancel. Validation and
  operating-system errors show in the window, which stays open.
- A new check interval applies as soon as it is saved: the next check moves to one new interval after the last.
- Skipped and snoozed versions are listed in Settings with **Restore**, which offers the version again at once and
  starts a check.
- About section: U-Bumper and Unity CLI versions, the CLI's status, links to the repository and README, and the
  data folder with Open data folder.
- Start at login: a `Run` registry value (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) on Windows, a
  LaunchAgent (`~/Library/LaunchAgents/com.byrniee.ubumper.plist`) on macOS, and
  `$XDG_CONFIG_HOME/autostart/ubumper.desktop` on Linux. Saving changes the entry first and saves nothing if the
  operating system refuses. At every start the entry is synced with the setting, replacing or removing one that
  points at a different or missing executable.
- Only one copy runs at a time (a lock file in the app-data folder).
- `UBUMPER_DATA_DIR` overrides the app-data folder, for manual testing.
- Release packages: self-contained single-file builds for Windows (zip), macOS Apple silicon and Intel (an
  ad-hoc-signed `U-Bumper.app` with no Dock icon, zipped) and Linux (tar.gz with an `install.sh` that adds a menu
  entry). Built by `packaging/publish.sh`; a `v*` tag runs the Release workflow, which tests, packs every platform
  and publishes a GitHub release with the changelog section as notes.
- App icon for the executable, the windows, the macOS bundle and the Linux menu entry.

[1.2.0]: https://github.com/Byrniee/UBumper/releases/tag/v1.2.0
[1.1.0]: https://github.com/Byrniee/UBumper/releases/tag/v1.1.0
[1.0.0]: https://github.com/Byrniee/UBumper/releases/tag/v1.0.0
