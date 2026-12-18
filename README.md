# U-Bumper

Keep your Unity projects on the latest patch release, without the hassle.

Unity patch releases are full editor downloads. They aren't announced clearly, and moving a project to one brings up the "missing version" and "are you sure" dialogs. U-Bumper sits in your tray (the menu bar on macOS), tells you when a patch is out for an editor your projects use, and installs it and moves your projects to it in one go.

![The U-Bumper window, offering Unity 6000.3.30f1 to four projects](docs/images/main-light.png)

## Features

- **Patch notifications.** U-Bumper checks in the background (every 6 hours by default) and tells you when a new patch is out for a Major.Minor line one of your projects uses. New minor releases get a one-off heads-up.
- **One-click updates.** It installs the patch with the same modules as your current editor, then moves the projects you tick to it.
- **Quick or Full, per project.** Quick rewrites `ProjectVersion.txt`, so Unity finishes the upgrade the next time you open the project. Full opens the project in the new editor without a window, so it is upgraded now.
- **Tidy editors.** U-Bumper can remove an old editor once no project uses it. It never removes one that's still needed. On Windows, editors the Hub installed under `Program Files` need administrator rights to remove, so Windows asks you to allow it. On macOS and Linux, if an editor needs administrator rights, U-Bumper keeps it and gives you the command to run in a terminal.
- **Stays current.** U-Bumper tells you when a newer version of itself is out, and shows what changed.
- **Your call.** You can remind yourself later, skip a version, or pin a project to keep it where it is. Projects open in Unity are never touched.
- **Light or dark,** with a choice of accent colour.

<p>
  <img src="docs/images/notification.png" alt="The notification: Unity 6000.3.30f1 is available, 4 of your projects use 6000.3" width="380">
</p>

| Dark theme | Settings |
|---|---|
| ![The U-Bumper window in the dark theme](docs/images/main-dark.png) | ![Settings: theme, accent colour, checking and updating](docs/images/settings.png) |

## Requirements

- Windows 10 or 11, macOS 12 or later, or Linux (x64)
- [Unity Hub](https://unity.com/download) and the **Unity CLI** (`unity`) 1.3 or later. If U-Bumper can't find the CLI, its tray menu links to the install instructions.

## Install

Download the package for your system from [Releases](https://github.com/Byrniee/UBumper/releases/latest). It's a single self-contained app, so you don't need .NET. The builds aren't code-signed yet, so your system will warn you the first time you open U-Bumper.

- **Windows:** extract `UBumper.exe` somewhere it can stay (for example `%LOCALAPPDATA%\Programs\UBumper`) and run it. If SmartScreen appears, choose **More info** › **Run anyway**.
- **macOS:** use the `osx-arm64` package for Apple silicon or `osx-x64` for Intel. Unzip it and move **U-Bumper.app** to Applications. The first time you open it, go to **System Settings › Privacy & Security** and choose **Open Anyway**. If macOS says the app is damaged, run `xattr -dr com.apple.quarantine "/Applications/U-Bumper.app"` once.
- **Linux:** extract the archive and run `./install.sh`. It adds U-Bumper to your app menu and adds a `ubumper` command; `./install.sh --uninstall` removes it. U-Bumper needs a desktop with a system tray. On GNOME, that means the AppIndicator extension.

To have U-Bumper start when you log in, turn on **Start U-Bumper when I log in** in Settings.

## Updating U-Bumper

U-Bumper tells you when a new version is out; you can turn that off in Settings. Download the new release and replace the old app with it, in the same place. Your settings, skipped versions and pinned projects are kept.

## Bug reports and ideas

Please [open an issue](https://github.com/Byrniee/UBumper/issues/new/choose). For a bug, include:

- your OS;
- the U-Bumper and Unity CLI versions (both are under **Settings › About**);
- what you did, what you expected and what happened.

Please check the [existing issues](https://github.com/Byrniee/UBumper/issues) first.

## More

- [How it works](docs/how-it-works.md): every screen and setting, the rules for removing editors, and the Unity CLI commands U-Bumper runs.
- [Developing U-Bumper](docs/development.md): building, testing, packaging and the solution layout.
- [Changelog](CHANGELOG.md)

U-Bumper is not affiliated with or endorsed by Unity Technologies.

## Licence

MIT. See [LICENSE](LICENSE).
