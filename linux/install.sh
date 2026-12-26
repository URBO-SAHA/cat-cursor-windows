#!/bin/sh
# Installs Cat Cursor for you alone, without administrator rights.  ./install.sh --remove takes it away again.
set -eu
data="${XDG_DATA_HOME:-$HOME/.local/share}"
app="$data/cat-cursor"
bin="$HOME/.local/bin/cat-cursor"
entry="$data/applications/cat-cursor.desktop"
icon="$data/icons/hicolor/256x256/apps/cat-cursor.png"
start="${XDG_CONFIG_HOME:-$HOME/.config}/autostart/cat-cursor.desktop"
files="cat-cursor libSkiaSharp.so libHarfBuzzSharp.so"

[ -x "$app/cat-cursor" ] && "$app/cat-cursor" --quit 2>/dev/null && sleep 1

if [ "${1:-}" = "--remove" ]; then
  for f in $files; do rm -f "$app/$f"; done
  rmdir "$app" 2>/dev/null || true
  rm -f "$bin" "$entry" "$icon" "$start"
  echo "Cat Cursor is removed. Your own characters are still in ${XDG_CONFIG_HOME:-$HOME/.config}/Cat Cursor"
  exit 0
fi

cd "$(dirname "$0")"
mkdir -p "$app" "$(dirname "$bin")" "$(dirname "$entry")" "$(dirname "$icon")"
for f in $files; do cp "$f" "$app/$f.new"; mv "$app/$f.new" "$app/$f"; done
chmod +x "$app/cat-cursor"
cp cat-cursor.png "$icon"
ln -sf "$app/cat-cursor" "$bin"
cat > "$entry" <<END
[Desktop Entry]
Type=Application
Name=Cat Cursor
Comment=A little cat that runs after your mouse
Exec="$app/cat-cursor"
Icon=$icon
Categories=Utility;Amusement;
StartupWMClass=cat-cursor
Actions=toggle;yarn;quit;

[Desktop Action toggle]
Name=Turn the cat on or off
Exec="$app/cat-cursor" --toggle

[Desktop Action yarn]
Name=Throw a ball of yarn
Exec="$app/cat-cursor" --yarn

[Desktop Action quit]
Name=Quit
Exec="$app/cat-cursor" --quit
END
echo "Done. Open Cat Cursor from your applications menu, or run: $app/cat-cursor"
if [ "${XDG_SESSION_TYPE:-}" = "wayland" ]; then
  echo "Note: this session uses Wayland, where the cat can't follow your mouse. Choose an X11 or Xorg session when you sign in."
fi
