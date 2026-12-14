#!/bin/sh
# Installs U-Bumper for the current user: the app in ~/.local/share/ubumper, a link in ~/.local/bin,
# and a menu entry with its icon. Run it from the folder you extracted. Remove with: ./install.sh --uninstall
set -eu

here=$(cd "$(dirname "$0")" && pwd)
data="${XDG_DATA_HOME:-$HOME/.local/share}"
app="$data/ubumper"
bin="$HOME/.local/bin"
entry="$data/applications/ubumper.desktop"
icon="$data/icons/hicolor/512x512/apps/ubumper.png"

if [ "${1:-}" = "--uninstall" ]; then
  rm -rf "$app" "$bin/ubumper" "$entry" "$icon"
  echo "U-Bumper removed. Your settings in ${XDG_CONFIG_HOME:-$HOME/.config}/ubumper were kept."
  exit 0
fi

mkdir -p "$app" "$bin" "$(dirname "$entry")" "$(dirname "$icon")"
cp "$here/UBumper" "$app/UBumper"
chmod +x "$app/UBumper"
ln -sf "$app/UBumper" "$bin/ubumper"
cp "$here/ubumper.png" "$icon"
sed "s|__EXEC__|$app/UBumper|" "$here/ubumper.desktop.in" > "$entry"
echo "U-Bumper installed in $app. Start it from your app menu or run: ubumper"
