# Changelog

All notable changes to U-Bumper are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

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
  failed), one item per waiting update and minor-release notice, Check now, Settings (coming soon) and Quit. The
  icon gets a dot while updates are waiting.
- Update popup next to the tray: the new version, its line, the projects behind it and the release date, with
  Update, Remind me later, Skip this version and Release notes. Minor-release notices get
  their own popup and are recorded once shown. One popup at a time; the rest queue.
- Update window, one at a time: installs the patch with download progress and Cancel (skipped when it is
  installed already), asks before accepting any module licence terms, lists the projects behind the patch with
  Quick or Full each (projects open in Unity cannot be ticked; a note before Full moves), moves them one at a time
  with per-project status and Cancel between projects, then summarises what was updated, skipped and failed.
- Removing the old editor (when the setting is on): only when no registered project's own `ProjectVersion.txt`
  still uses it, and never the new version, the default editor or a version a running editor uses. The summary
  says why an editor was kept.
- Installs stream the Unity CLI's NDJSON progress (`--format ndjson`).
- Only one copy runs at a time (a lock file in the app-data folder).
- `UBUMPER_DATA_DIR` overrides the app-data folder, for manual testing.

[1.0.0]: https://github.com/Byrniee/UBumper/commits/main
