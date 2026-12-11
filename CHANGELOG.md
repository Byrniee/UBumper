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

[1.0.0]: https://github.com/Byrniee/UBumper/commits/main
