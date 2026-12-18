# Unity CLI fixtures

Real output of `unity <command> --json --no-banner --non-interactive --no-color --no-pager`, recorded with
Unity CLI 1.3.0 on Windows.

Before saving, every value that came from the recording machine was replaced with an obviously fake one
(project names such as `SampleGame`, paths under `C:\Users\dev\projects`, `example-org`, `sample-repo`,
all-zero ids, process id `12345`). Unity version numbers and changesets are kept, because they are public.
`projects.json` keeps four rows, one for each key shape the registry produced, with fake values.

| File | Command |
|---|---|
| `editors-upgrade-dry-run.json` | `unity editors upgrade --all --dry-run` |
| `editors-installed.json` | `unity editors --installed` |
| `editors-info.json` | `unity editors info 6000.3.30f1` |
| `editors-info-not-found.json` | `unity editors info 9999.9.9f9` (exit 11) |
| `editors-running.json` | `unity editors running` while a batch-mode editor ran |
| `editors-running-empty.json` | `unity editors running` with no editor open |
| `releases.json` | `unity releases --limit 5` |
| `projects.json` | `unity projects --all --long` |
| `version.json` | `unity --version` |
| `run-success.json` | `unity run <project> --editor-version 6000.7.0f1 --no-tail` |
| `projects-upgrade-success.json` | `unity projects upgrade <project> --to 6000.7.0f1 --yes --no-cloud` |
| `projects-upgrade-not-a-project.json` | `unity projects upgrade C:/nonexistent/proj ...` (exit 11) |
| `uninstall-not-installed.json` | `unity uninstall 1999.1.1f1 -y` (exit 11) |
| `uninstall-elevation-needs-terminal.json` | `unity uninstall 6000.7.0f1 --yes` from a non-elevated shell, editor under `C:\Program Files` (exit 2) |
| `editors-upgrade-ndjson.ndjson` | `unity editors upgrade 6000.3.27f2 --yes --format ndjson` (a real install of 6000.3.30f1 with the Web and Windows IL2CPP modules, December 2026; standard output only, one frame per line) |
| `error-invalid-args.json` | `unity editors --bogus-flag` (exit 2) |
| `open-wait-unsupported.json` | `unity open ... --wait` on Windows (exit 2) |
