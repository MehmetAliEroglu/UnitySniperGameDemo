#!/bin/bash
set -eu
cd "$(dirname "$0")"
for k in Rifleman Sniper Elite EliteSniper MasterSniper Heavy Scout Commander Operations; do bash run.sh compare "$k" row;done
bash run.sh compare Rifleman legacy
bash run.sh compare Sniper climate
for k in Rifleman Sniper;do
 d=$(mktemp -d)
 bash run.sh compare "$k" reel "$d"
 ffmpeg -y -loglevel error -framerate 12 -i "$d/%04d.png" -vf 'hqdn3d=5:4:6:5,scale=576:720' -c:v libx264 -pix_fmt yuv420p -movflags +faststart "Previews/$k.mp4"
done
