#!/usr/bin/env bash
# Builds the mod and stages a drop-in folder in dist/ for manual install or Workshop upload.
set -euo pipefail
cd "$(dirname "$0")"

dotnet build -c Release --nologo -v q
version=$(grep -oP '(?<=<ModVersion>)[^<]+' manifest.xml)
out="dist/babelfish"

rm -rf dist
mkdir -p "$out"
cp bin/Release/netstandard2.1/BabelFish.dll "$out/"
cp manifest.xml "$out/"
cp README.txt "$out/"
cp preview.png "$out/"

(cd dist && zip -qr "babelfish-${version}.zip" babelfish && sha256sum "babelfish-${version}.zip" > "babelfish-${version}.zip.sha256")

echo "staged $out (v${version})"
ls -l dist
