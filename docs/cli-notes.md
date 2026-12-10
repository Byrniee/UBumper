# Unity CLI notes

Findings from the M2 spikes, recorded with Unity CLI 1.3.0 on Windows 11 (December 2026). They decide how
`UBumper.UnityCli` drives the `unity` CLI. Where something was not tested on macOS or Linux, it says so.

## Calling convention

- Every command gets `--json --no-banner --non-interactive --no-color --no-pager`, and the runner also sets
  `UNITY_NON_INTERACTIVE=1`, `UNITY_NO_PAGER=1` and `UNITY_NO_BANNER=1`. Standard input is redirected and closed
  at once, so a prompt that slipped through reads end-of-input and fails instead of hanging. Every run has a
  timeout and is killed with its whole process tree when the timeout or a cancellation hits.
- The global flags go before a `--` separator when there is one, so they are never forwarded to the editor.
- **Parse standard output only.** Under `--json` standard output is always one complete envelope, on failure too:
  `{ "success", "command", "data", "errors": [{ "code", "message" }], "warnings": [] }`. Standard error carries
  only human diagnostics and must not be merged into the JSON.
- The envelope may also carry `notifications` (for example `CLI_UPDATE_AVAILABLE`, or
  `OPEN_UPGRADE_WITH_PROJECTS_UPGRADE` with a suggested command and `requiresUserApproval: true`). U-Bumper does
  not read them yet; surfacing `CLI_UPDATE_AVAILABLE` in the tray would be a cheap follow-up.
- Listings put their rows in `data.items` with `total`, `nextPage` and `partial` beside them. `editors running`
  also has the older `instances` key; U-Bumper reads `items`. `editors upgrade --dry-run` is the exception: its
  `data` is a bare array.
- `editors running` reports `editorVersion` from the project's `ProjectVersion.txt`, not from the editor binary.
  While a project is being upgraded it still shows the old version.

## Spike (c): exit codes and `success`

Run directly, with standard output redirected to a file and nothing truncating it:

| Command | Exit | `success` | `errors[0].code` |
|---|---|---|---|
| any successful listing or lookup | 0 | true | |
| `editors info 9999.9.9f9` / `editors info notaversion` | 11 | false | `RELEASE_NOT_FOUND` |
| `uninstall 1999.1.1f1 -y` | 11 | false | `EDITOR_NOT_INSTALLED` |
| `projects upgrade C:/nonexistent/proj --to … --yes --no-cloud` | 11 | false | `NOT_A_PROJECT` |
| `editors bogus-sub` / `editors --bogus-flag` | 2 | false | `INVALID_COMMAND_ARGS` |
| `editors upgrade 1999.1.1f1 --dry-run` | 2 | false | `COMMAND_FAILED` |
| `open … --wait` / `projects upgrade … --wait` on Windows | 2 | false | `OPEN_WAIT_UNSUPPORTED_ON_WINDOWS` |
| `open <6000.3 project> --editor-version 6000.7.0f1 …` | 2 | false | `PROJECT_UPGRADE_REQUIRED` |
| `run … -- -quit` | 6 | false | `COMMAND_FAILED` (`-quit` is reserved by `run`) |

In every case the exit code and `success` agreed: 0 with `success: true`, non-zero with `success: false`, and a
full envelope on standard output. The CLI's own table (`unity skill show --path references/exit-codes.md`) lists
the stable codes: 2 bad arguments, 6 command failed, 7 network unreachable, 9 install lock held, 11 not found,
14 timeout, 141 standard output closed by the reader.

The earlier exit 255 with `success: true` did not reproduce: closing the pipe early in bash
(`unity projects --all --json | head -c 20`) still exited 0, because the whole envelope fits in the pipe buffer.
It is most likely PowerShell's `Select-Object -First` stopping the pipeline and killing the process.

How `UnityCliClient` decides:

1. Standard output parses as an envelope with `success: false` → failure. The kind comes from the exit code
   (2 → `InvalidRequest`, 7 → `NetworkUnavailable`, 9 → `Busy`, 11 → `NotFound`, 14 → `Timeout`, else `Failed`,
   except that an error code ending in `_NOT_FOUND` or `_NOT_INSTALLED` is `NotFound`), and the CLI's error code
   and message are kept.
2. `success: true` → success, even with a non-zero exit code (logged as a warning), because the envelope is
   complete.
3. No envelope and a non-zero exit → failure with standard error as the message. No envelope and exit 0 →
   `InvalidOutput`.

## Spike (a): full upgrade

Tested only on throwaway projects created with
`unity projects create UbSpikeX --output-dir <scratch> --editor-version <v> --bare --no-cloud` (the CLI opens the
editor once to create it: 85 s for 6000.3.27f2, 113 s for 2022.3.21f1), copied so both commands started from the
same imported state, and removed from the Hub registry afterwards.

### Candidates

| Command | Result on Windows |
|---|---|
| `unity open <p> --editor-version <v> --accept-upgrades --batchmode --args "-quit" --wait` | Refused, exit 2, `OPEN_WAIT_UNSUPPORTED_ON_WINDOWS`. The CLI's docs: `--wait` is macOS and Linux only. |
| the same without `--wait`, 6000.3.27f2 → 6000.7.0f1 | Refused, exit 2, `PROJECT_UPGRADE_REQUIRED`: `open` never moves a project onto 6.7 or later, `--accept-upgrades` included, because that move needs the Unity Cloud link choice. |
| `unity projects upgrade <p> --to <v> --yes --wait --no-cloud` | Refused, exit 2, `OPEN_WAIT_UNSUPPORTED_ON_WINDOWS`. |
| the same without `--wait`, 6000.3.27f2 → 6000.7.0f1 | Exit 0 after 2 s with `data: { fromVersion, toVersion, cloud: { outcome: "notLinked" } }`, then launches a **windowed** editor. `ProjectVersion.txt` changed at about 110 s; the editor stayed open on the project's scene until it was closed with `unity close <p> --force`. Not headless and does not exit on its own. |
| `unity run <p> --editor-version 6000.7.0f1 --no-tail --timeout 1200` | **Exit 0 after 95 s**, `data: { projectPath }`. Batch mode, no window, no dialog; the editor upgraded the project (`6000.7.0f1 (ea2b73bb28cf)` in `ProjectVersion.txt`), quit on its own (`Exiting batchmode successfully now!`) and the CLI returned only then. `run` adds `-batchmode -quit` itself and rejects a forwarded `-quit`. |

The move U-Bumper actually makes is a patch move inside one line, so both headless commands were also run on two
identical 2022.3.21f1 projects, moving them to 2022.3.62f2 (both installed):

| Command | Result |
|---|---|
| `unity run <p> --editor-version 2022.3.62f2 --no-tail --timeout 1800` | **Exit 0 after 98 s.** Headless, no dialog, quit on its own; `ProjectVersion.txt` became `2022.3.62f2 (7670c08855a9)`. |
| `unity open <p> --editor-version 2022.3.62f2 --accept-upgrades --batchmode --args "-quit"` | Exit 0 after 2 s with `data: { editorVersion, editorPath, launchedPid }`, then the editor ran on in the background. It upgraded the project and quit on its own after about 2 minutes (polled every 5 s), but the CLI had already returned, so the editor's own exit code and any import failure are lost. Waiting would mean polling the process id. |

`unity open --batchmode` does work for patch moves, but on Windows it is fire-and-forget, and it refuses any
move onto 6.7 or later.

### Decision

`IProjectUpgrader` uses **`unity run <project> --editor-version <target> --timeout <seconds> --no-tail`**:

- it is the only candidate that is headless, shows no dialog, exits on its own and blocks until the editor has
  quit, on Windows as well as macOS and Linux;
- it gives a real exit code and envelope for the whole editor run, so a failed import is reported;
- `--timeout` makes the CLI kill the editor itself; U-Bumper's own timeout is one minute longer, as a backstop.

Points for M5:

- The project must not be open in another editor; check `IProjectRegistry.GetRunningEditorsAsync` first.
- `run` does not ask the Unity Cloud question that `projects upgrade` asks for 6.7+ targets. That only matters
  across a minor boundary, which U-Bumper does not move projects over (minor releases get a notice only).
- `run` lets Unity's API updater rewrite obsolete script APIs without asking, as batch mode always does. The UI
  should say so before a Full move and suggest committing first.
- `--no-tail` keeps the editor log off the console. The log goes to Unity's default location; pass `--log-file`
  if the UI ever needs to show it.

## Spike (b): install progress

No editor was installed or removed. What could be checked without one:

- `unity editors upgrade <v> --dry-run --format ndjson` prints one `{"type":"row", "editor", "architecture",
  "target", "status"}` line per editor, then a `{"type":"result", …}` frame. No progress frames, since nothing
  downloads.
- `unity install 6000.3.30f1 --dry-run --format ndjson` prints only the result frame:
  `data: { alreadyInstalled, editor: { version, architecture, downloadSize, checksum }, modules, totalDownloadSize }`.
  `--json` gives the same `data`. This is enough to show the download size (4.2 GB here) before asking.
- The CLI's reference (`unity skill show --path references/editors-install.md`) documents **NDJSON progress
  frames for `unity install` and `unity install-modules`**: each has a `phase` of `download` or `install`, a `pct`
  that stays at 50 for the whole install phase (the Windows installer reports no progress) and jumps to 100 at
  the end, a `msg` that can name several items downloading at once, and `parentItemUid` to group modules under
  their editor. The terminal `result` frame carries an `items` array (`uid`, `name`, `kind`, `status`). Exit 9
  with `INSTALL_LOCK_BUSY` means the Hub or another CLI holds the install lock.
- The docs do not say whether `unity editors upgrade` (the command that carries modules over) emits the same
  progress frames, and `--help` offers no progress option.

**Not verified:** the exact progress frame fields and whether `editors upgrade` streams them can only be settled
by a real install. Until then `IEditorInstaller.InstallLatestPatchAsync` runs `editors upgrade <v> --yes` under
`--json` and reports only the outcome. For progress in M5 there are two options, to decide after one real
install with `--format ndjson`:

1. keep `editors upgrade` if it streams progress frames; or
2. read the installed editor's `moduleNames`, then run `unity install <target> -m <modules…> --yes --format ndjson`,
   whose progress frames are documented.

Either way the runner will need a streaming mode that reads standard output line by line.

Also open for M5: modules with a licence (Android SDK and others) may need `--accept-eula`, which is the user's
decision. Under `--non-interactive` the install would fail on them rather than wait.

## Other findings

- `unity projects --all --long --json` returns many more fields than U-Bumper reads (cloud ids, organisation,
  repository, VCS paths, `sourceFingerprint`). Only `title`, `path`, `version`, `architecture`, `changeset`,
  `lastModified` and `isFavorite` are mapped. `changeset` can be an empty string, and the `projectName` field can
  be a stray `"\r"`.
- `unity releases` pages with `--limit` and `--offset`; `data.nextPage` is the next offset.
- `editors info <v>` works for any release, installed or not, and returns the changeset that
  `ProjectVersion.txt` needs for a Quick move.
- `EditorVersion` rejects China-build versions such as `2022.3.62f1c1`. Projects on them are skipped for now.
- The macOS and Linux install locations in `UnityExecutableLocator` (`~/.local/bin`, `~/.unity/bin`,
  `/usr/local/bin`, `/opt/homebrew/bin`, `/usr/bin`) are educated guesses, not checked on a Mac or Linux machine.
