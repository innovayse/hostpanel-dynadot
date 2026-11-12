#!/usr/bin/env sh
#
# Stages the plugin folder that is signed and zipped.
#
# Usage: scripts/package.sh <output-dir>
#
# The folder holds exactly the plugin assembly, plugin.json, CHANGELOG.md, assets/icon.svg (the icon plugin.json names)
# and screenshots/ (the images the marketplace shows, read from the package). Never copy the build output wholesale:
# that folder also holds Hostpanel.Sdk.dll, which the host already provides, and the host refuses a package that
# carries an assembly it provides.
#
# Run it after `dotnet build src/Innovayse.Hostpanel.Plugins.Dynadot -c Release`. It never signs: the signature is
# added by the release workflow, which is the only place the private key exists.
set -eu

if [ "$#" -ne 1 ]; then
  echo "usage: $0 <output-dir>" >&2
  exit 2
fi

out="$1"
project="src/Innovayse.Hostpanel.Plugins.Dynadot"
build="$project/bin/Release/net8.0"

if [ ! -f "$build/Innovayse.Hostpanel.Plugins.Dynadot.dll" ]; then
  echo "$build/Innovayse.Hostpanel.Plugins.Dynadot.dll is missing: build $project in Release first." >&2
  exit 1
fi

if [ -e "$build/Hostpanel.Sdk.dll" ]; then
  echo "Hostpanel.Sdk.dll must not be in the plugin output: the host provides it." >&2
  exit 1
fi

# The folder must be new: a stale file left from an earlier run would be signed along with the rest.
# The script never deletes anything, so an existing folder is a reason to stop, not to clean up.
if [ -e "$out" ]; then
  echo "$out already exists: remove it yourself or choose another folder." >&2
  exit 1
fi
mkdir -p -- "$out"
cp -- "$build/Innovayse.Hostpanel.Plugins.Dynadot.dll" "$out/"
cp -- "$project/plugin.json" "$out/"
cp -- CHANGELOG.md "$out/"
mkdir -p -- "$out/assets"
cp -- "$project/assets/icon.svg" "$out/assets/"
mkdir -p -- "$out/screenshots"
cp -- screenshots/*.webp "$out/screenshots/"

expected=$((4 + $(ls screenshots/*.webp | wc -l)))
count=$(find "$out" -type f | wc -l)
if [ "$count" -ne "$expected" ]; then
  echo "Expected the assembly, the manifest, the changelog, the icon and the screenshots only, found $count files." >&2
  exit 1
fi

echo "Staged $out:"
ls -1 "$out"
