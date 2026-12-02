#!/usr/bin/env bash
# Publishes dist/babelfish to the Steam Workshop for Probably Stolen (app 4348910) via steamcmd.
#
#   STEAM_LOGIN=<steam account name> ./workshop/publish.sh
#
# Optional:
#   VISIBILITY=0|1|2|3   workshop visibility for this run (default 2 = private)
#   CHANGENOTE="..."     changenote stored on the item
#
# The item id is written to workshop/publishedfileid after the first successful upload and reused,
# so later runs update the same item instead of creating a new one.
set -euo pipefail
cd "$(dirname "$0")/.."

mod_dir="$(pwd)/dist/babelfish"
preview="$mod_dir/preview.png"
vdf="$(pwd)/dist/workshop_build.vdf"
log="dist/workshop_publish.log"
id_file="workshop/publishedfileid"

[ -d "$mod_dir" ] || { echo "run ./build.sh first" >&2; exit 1; }
[ -f "$preview" ] || { echo "no preview.png in $mod_dir" >&2; exit 1; }
: "${STEAM_LOGIN:?set STEAM_LOGIN to your Steam account name}"

publishedfileid="0"
[ -f "$id_file" ] && publishedfileid=$(tr -d '[:space:]' < "$id_file")

version=$(grep -oP '(?<=<ModVersion>)[^<]+' manifest.xml)
title="${TITLE:-Babel Fish - Translator}"
changenote="${CHANGENOTE:-Babel Fish ${version}}"
description=$(cat workshop/description.txt)

# Never change an existing item's visibility by accident: reuse whatever the item has now.
if [ -n "${VISIBILITY:-}" ]; then
	visibility="$VISIBILITY"
elif [ "$publishedfileid" != "0" ]; then
	visibility=$(curl -s -X POST "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/" \
		-d "itemcount=1&publishedfileids[0]=$publishedfileid" \
		| grep -oE '"visibility":[0-9]+' | head -1 | grep -oE '[0-9]+$')
	visibility="${visibility:-0}"
else
	visibility=2
fi

cat > "$vdf" <<EOF
"workshopitem"
{
	"appid"		"4348910"
	"publishedfileid"		"$publishedfileid"
	"contentfolder"		"$mod_dir"
	"previewfile"		"$preview"
	"visibility"		"$visibility"
	"title"		"$title"
	"description"		"$description"
	"changenote"		"$changenote"
}
EOF

echo "publishing $mod_dir"
echo "  item:   ${publishedfileid}  (0 = create a new workshop item)"
echo "  visible: ${visibility}"
echo

if [ "${DRY_RUN:-0}" = "1" ]; then
	echo "DRY_RUN: wrote $vdf, not calling steamcmd"
	exit 0
fi

# steamcmd asks for the password and Steam Guard code on the terminal; output is also logged.
steamcmd +login "$STEAM_LOGIN" +workshop_build_item "$vdf" +quit 2>&1 | tee "$log"

if [ "$publishedfileid" = "0" ]; then
	newid=$(grep -oE '(Published file id|PublishFileID)[^0-9]*[0-9]+' "$log" | tail -1 | grep -oE '[0-9]+$' || true)
	if [ -n "${newid:-}" ]; then
		echo "$newid" > "$id_file"
		echo
		echo "item id saved to $id_file: $newid"
		echo "page: https://steamcommunity.com/sharedfiles/filedetails/?id=$newid"
	fi
fi

echo
echo "check the item page, then make it public with VISIBILITY=0 ./workshop/publish.sh (or the web page)"
