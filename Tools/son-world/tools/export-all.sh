#!/bin/sh
# Exports every vista into out/<Folder> (then copied into the Unity project). Run from the son-world folder with the
# page server up (node <pixelcore>/scripts/serve.mjs --port $PX_PORT --detach).
set -e
export PX_PORT=${PX_PORT:-8126}
one() { echo "== $2"; node tools/export.mjs "$1" --out "out/$2" --name "$2" --preview "out/$2/preview.png" ${3:+--extra "$3"}; }
for a in "$@"; do
  case "$a" in
    hoa) one hoa Biome_Hoa ;;
    thuy) one thuy Biome_Thuy ;;
    moc) one moc Biome_Moc ;;
    tho) one tho Biome_Tho ;;
    kim) one kim Biome_Kim ;;
    hoaR) one hoa Biome_Hoa_Restored restored=1 ;;
    thuyR) one thuy Biome_Thuy_Restored restored=1 ;;
    mocR) one moc Biome_Moc_Restored restored=1 ;;
    thoR) one tho Biome_Tho_Restored restored=1 ;;
    kimR) one kim Biome_Kim_Restored restored=1 ;;
    hub) for s in 0 1 2 3 4 5; do one hub Hub_Stage$s "stage=$s"; done ;;
    hub[0-5]) s=${a#hub}; one hub Hub_Stage$s "stage=$s" ;;
  esac
done
