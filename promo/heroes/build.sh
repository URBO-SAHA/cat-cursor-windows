#!/bin/zsh
# Makes the superhero film: build.sh <out folder> [scenes] writes heroes.mp4 (1080x1920, 60 fps).
set -e; cd "$(dirname "$0")"; mkdir -p $1; out=$(cd $1 && pwd)
[[ -x $out/heroes && $out/heroes -nt main.swift ]] || swiftc -O -o $out/heroes main.swift $(ls ../../Sources/*.swift | grep -v main.swift)
python3 sound.py $out & sound=$!
scene() { $out/heroes $1 | ffmpeg -v error -y -f rawvideo -pix_fmt bgra -s 1080x1920 -r 60 -i - -vf "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p" -color_primaries bt709 -color_trc bt709 -colorspace bt709 -c:v libx264 -preset fast -crf 17 $out/s$1.mp4; }
todo=(${@:2}); (( $#todo )) || todo=(7 1 2 3 0 4 5 6)
for group in "${todo[1,3]}" "${todo[4,6]}" "${todo[7,8]}"; do pids=(); for s in ${=group}; do scene $s & pids+=($!); done; for p in $pids; do wait $p; done; done
wait $sound; for i in 0 1 2 3 4 5 6 7; do echo "file s$i.mp4"; done > $out/list.txt
ffmpeg -v error -y -f concat -safe 0 -i $out/list.txt -i $out/heroes.wav -c:v copy -c:a aac -b:a 256k -shortest -movflags +faststart $out/heroes.mp4
