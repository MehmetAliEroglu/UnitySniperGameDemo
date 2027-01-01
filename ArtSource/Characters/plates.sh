#!/bin/bash
# Contact sheets from matching Cycles exposures. No concept art or generated backgrounds.
set -eu
cd "$(dirname "$0")/Previews"
export XDG_CACHE_HOME=/tmp MAGICK_THREAD_LIMIT=1
plate(){
 local dest=$1 cols=$2 size=$3;shift 3
 local args=()
 while (( $# ));do args+=(-label "$1" "$2.png");shift 2;done
 montage -font DejaVu-Sans -pointsize 23 -fill '#dfd4b5' -background '#101b23' "${args[@]}" -tile "${cols}x" -geometry "$size+5+10" -quality 91 "$dest.jpg"
}
plate Division 3 370x700 "Rifleman" Row_Rifleman "Elite" Row_Elite "Heavy" Row_Heavy "Scout" Row_Scout "Commander" Row_Commander "Special Operations" Row_Operations "Standard Sniper" Row_Sniper "Elite Sniper" Row_EliteSniper "Master Sniper" Row_MasterSniper
plate Patrol 2 490x936 "Rifleman" Row_Rifleman "Standard Sniper" Row_Sniper
plate Vanguard 2 490x936 "Elite" Row_Elite "Elite Sniper" Row_EliteSniper
plate Marksmen 3 490x936 "Standard" Row_Sniper "Elite" Row_EliteSniper "Master" Row_MasterSniper
plate Biomes 4 394x754 "Orman" Climate_Woodland "Kum" Climate_Desert "Kar" Climate_Arctic "Liman" Climate_Urban "Gece" Climate_Night "Sonbahar" Climate_Autumn "Dağ" Climate_Mountain "Kanyon" Climate_Canyon
plate Evolution 2 924x840 "Quaternius  /  2019" Legacy "Kuzgun  /  Rifleman" Rifleman_T
plate Hood 3 632x703 "Standard" Sniper_Face "Elite" EliteSniper_Face "Master" MasterSniper_Face
plate Fibres 3 710x649 "Standard" Sniper_Gear "Elite" EliteSniper_Gear "Master" MasterSniper_Gear
plate Levels 4 350x680 "50 696" MasterSniper_Detail0 "22 977" MasterSniper_Detail1 "9 102" MasterSniper_Detail2 "2 453" MasterSniper_Detail3
plate Cast 9 416x796 "Rifleman" Row_Rifleman "Elite" Row_Elite "Heavy" Row_Heavy "Scout" Row_Scout "Commander" Row_Commander "Special Operations" Row_Operations "Sniper" Row_Sniper "Elite Sniper" Row_EliteSniper "Master Sniper" Row_MasterSniper
