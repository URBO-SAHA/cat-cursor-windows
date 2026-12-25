#!/bin/zsh
# Turns each part of desk.html into a transparent picture: layers.sh <out folder>
cd "$(dirname "$0")"; out=$1; mkdir -p $out
C="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
shot() { "$C" --headless=new --disable-features=MacAppCodeSignClone --user-data-dir=$out/.chrome-$1 --hide-scrollbars --default-background-color=00000000 --force-device-scale-factor=2.5 --window-size=$2,$3 --screenshot=$out/$1.png "file://$PWD/desk.html?l=$1" >/dev/null 2>&1; rm -rf $out/.chrome-$1 }
shot bg 1900 1117 & shot frame 620 830 & shot page 620 2300 & shot sheet 660 420 & wait
shot player 520 520 & shot note 520 78 & shot mail 520 420 & shot file 520 130 & shot trash 520 70 & wait
