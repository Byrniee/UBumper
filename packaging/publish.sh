#!/usr/bin/env bash
# Publishes U-Bumper for one platform and packs it for a GitHub release.
#
#   packaging/publish.sh <rid> [version]
#
# <rid> is win-x64, osx-arm64, osx-x64 or linux-x64. [version] defaults to the one in Directory.Build.props.
# Writes dist/UBumper-<version>-<rid>.zip (Windows, macOS) or .tar.gz (Linux). Run it from anywhere.
# On macOS the app bundle is signed ad hoc, which Apple silicon needs; it is not notarised.
set -euo pipefail

rid="${1:?usage: publish.sh <win-x64|osx-arm64|osx-x64|linux-x64> [version]}"
root="$(cd "$(dirname "$0")/.." && pwd)"
version="${2:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$root/UBumper/Directory.Build.props" | head -n 1)}"
version="${version#v}"
project="$root/UBumper/Presentation/UBumper.Desktop/UBumper.Desktop.csproj"
work="$root/dist/work/$rid"
name="UBumper-$version-$rid"

rm -rf "$work"
mkdir -p "$work" "$root/dist"

dotnet publish "$project" -c Release -r "$rid" -p:Version="$version" -o "$work/publish" --nologo

case "$rid" in
  win-*)
    stage="$work/$name"
    mkdir -p "$stage"
    cp "$work/publish/UBumper.exe" "$stage/"
    cp "$root/LICENSE" "$stage/LICENSE.txt"
    rm -f "$root/dist/$name.zip"
    if command -v zip > /dev/null; then
      (cd "$work" && zip -qr "$root/dist/$name.zip" "$name")
    else
      # Git Bash on Windows has no zip; PowerShell does.
      powershell -NoProfile -Command "Compress-Archive -Path '$(cygpath -w "$stage")' -DestinationPath '$(cygpath -w "$root/dist/$name.zip")'"
    fi
    ;;
  osx-*)
    bundle="$work/U-Bumper.app"
    mkdir -p "$bundle/Contents/MacOS" "$bundle/Contents/Resources"
    cp "$work/publish/UBumper" "$bundle/Contents/MacOS/UBumper"
    chmod +x "$bundle/Contents/MacOS/UBumper"
    cp "$root/packaging/macos/UBumper.icns" "$bundle/Contents/Resources/UBumper.icns"
    sed "s/__VERSION__/$version/g" "$root/packaging/macos/Info.plist" > "$bundle/Contents/Info.plist"
    if command -v codesign > /dev/null; then
      codesign --force --deep --sign - "$bundle"
    else
      echo "warning: codesign not found; the bundle is unsigned and will not open on Apple silicon" >&2
    fi
    rm -f "$root/dist/$name.zip"
    if command -v ditto > /dev/null; then
      ditto -c -k --keepParent "$bundle" "$root/dist/$name.zip"
    else
      (cd "$work" && zip -qry "$root/dist/$name.zip" "U-Bumper.app")
    fi
    ;;
  linux-*)
    stage="$work/$name"
    mkdir -p "$stage"
    cp "$work/publish/UBumper" "$stage/UBumper"
    chmod +x "$stage/UBumper"
    cp "$root/packaging/linux/ubumper.png" "$stage/"
    cp "$root/packaging/linux/ubumper.desktop" "$stage/ubumper.desktop.in"
    cp "$root/packaging/linux/install.sh" "$stage/install.sh"
    chmod +x "$stage/install.sh"
    cp "$root/LICENSE" "$stage/"
    # Packed on Linux so the executable bit survives (Windows file systems drop it).
    tar --owner=0 --group=0 --numeric-owner -C "$work" -czf "$root/dist/$name.tar.gz" "$name"
    ;;
  *)
    echo "unknown runtime identifier: $rid" >&2
    exit 1
    ;;
esac

echo "Packed $(ls "$root/dist/$name".*)"
