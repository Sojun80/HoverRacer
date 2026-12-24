#!/bin/bash
# One command for builds. Run from anywhere inside a clone of the repository.
#
#   tools/build.sh                 dev build: compile, quick start check, both zips in dist/
#   tools/build.sh --laps "3 4"    also robot laps on those maps (1 oval, 2 figure 8, 3 Skyway, 4 Riviera, 5 Icefall)
#   tools/build.sh --check-only    compile and quick start check, no zips
#   tools/build.sh --release       the next numbered build: tag build-N, zips to the shared folder, push
#
# Lap only the maps whose geometry changed. The build number shown in the game's
# bottom left is written into the exported copy here, never committed.
set -euo pipefail

REPO=$(cd "$(dirname "$0")/.." && pwd)
GODOT=${GODOT:-/opt/godot-editor/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
SHARED=${SHARED:-/mnt/project-files/racing-game}
WORK=${WORK:-/tmp/hrbuild}
release=0; laps=""; zips=1
while [ $# -gt 0 ]; do
  case "$1" in
    --release) release=1 ;;
    --laps) laps="$2"; shift ;;
    --check-only) zips=0 ;;
    *) echo "unknown option $1"; exit 2 ;;
  esac
  shift
done

cd "$REPO"
last=$(git tag -l 'build-*' | sed 's/^build-//' | sort -n | tail -1); last=${last:-0}
if [ $release = 1 ]; then
  if [ -n "$(git status --porcelain)" ]; then echo "Commit or stash your changes before a release."; exit 1; fi
  number=$((last + 1)); label="$number"
else
  label="$last+dev-$(git rev-parse --short HEAD)$( [ -n "$(git status --porcelain)" ] && echo '*' || true)"
fi
echo "== build $label"

# A clean copy of the working tree (tracked and new files, nothing ignored).
rm -rf "${WORK:?}"; mkdir -p "$WORK/HoverRacer"
git ls-files -co --exclude-standard -z | tar --null -T - -cf - | tar -xf - -C "$WORK/HoverRacer"
sed -i "s/public const string Number = \"[^\"]*\";/public const string Number = \"$label\";/" "$WORK/HoverRacer/src/BuildInfo.cs"
cd "$WORK/HoverRacer"
timeout 300 "$GODOT" --headless --path . --import >/dev/null 2>&1 || true
"$GODOT" --headless --path . --build-solutions --quit >/dev/null 2>&1 || true
dotnet build HoverRacer.sln >"$WORK/dotnet.log" 2>&1 || true
if ! grep -q "Build succeeded" "$WORK/dotnet.log"; then grep -E " error " "$WORK/dotnet.log" | head -20 || true; echo "== build FAILED"; exit 1; fi
echo "== compiled"

# Quick check: the game starts, runs 400 frames and quits with no errors.
out=$(timeout 180 "$GODOT" --headless --path . -- --check-frames 400 2>&1 || true)
if echo "$out" | grep -qE "ERROR|Exception|FATAL"; then echo "$out" | grep -E "ERROR|Exception|FATAL" | head -10; echo "== quick check FAILED"; exit 1; fi
echo "== quick check passed (starts, runs, quits cleanly)"

# Robot laps, only when asked: in a separate copy with the test tools added.
if [ -n "$laps" ]; then
  rm -rf "${WORK:?}/check"; cp -r "$WORK/HoverRacer" "$WORK/check"
  for f in "$REPO"/tools/test/*.cs.txt; do cp "$f" "$WORK/check/$(basename "${f%.txt}")"; done
  cp "$REPO"/tools/test/*.tscn "$WORK/check/"
  cd "$WORK/check"; dotnet build HoverRacer.sln >"$WORK/check.log" 2>&1 || true; grep -E " error " "$WORK/check.log" | head -5 || true
  "$GODOT" --headless --path . --build-solutions --quit >/dev/null 2>&1 || true
  for m in $laps; do
    echo "== laps, map $m"
    route=""; [ "$m" -ge 3 ] && route="route=mix"
    timeout 600 "$GODOT" --headless --path . res://T.tscn --fixed-fps 120 -- mode=$m $route laps=3 secs=250 >"$WORK/laps-$m.log" 2>&1 || true
    grep -E "^LAP|^RESULT|Exception" "$WORK/laps-$m.log" | head -8 || true
  done
  cd "$WORK/HoverRacer"
fi

[ $zips = 1 ] || exit 0
mkdir -p build; "$GODOT" --headless --path . --export-release "Windows Desktop" build/HoverRacer.exe >"$WORK/export.log" 2>&1 || true
[ -f build/HoverRacer.pck ] || { tail -20 "$WORK/export.log"; echo "== export FAILED"; exit 1; }
mkdir -p "$WORK/dist/HoverRacer-Windows"; cp -r build/* "$WORK/dist/HoverRacer-Windows/"
cp tuning/craft.cfg "$REPO/tools/release/README.txt" "$REPO/tools/release/RACE-ONLINE.txt" "$WORK/dist/HoverRacer-Windows/"
python3 tools/tuning-page/make.py "$WORK/dist/HoverRacer-Windows/tuning.html"
(cd "$WORK/dist" && zip -qr HoverRacer-Windows.zip HoverRacer-Windows)
(cd "$REPO" && git ls-files -co --exclude-standard -z | grep -zv '^tools/test/' | tar --null -T - -cf - --transform 's,^,HoverRacer/,' | (cd "$WORK/dist" && tar -xf - && zip -qr HoverRacer-source.zip HoverRacer && rm -rf "${WORK:?}/dist/HoverRacer"))
mkdir -p "$REPO/dist"; cp "$WORK/dist/"*.zip "$REPO/dist/"
echo "== zips in $REPO/dist (build $label)"

if [ $release = 1 ]; then
  cd "$REPO"
  git tag -a "build-$number" -m "Build $number, zip sent $(date -u '+%Y-%m-%d %H:%M UTC')"
  git push -q origin HEAD:main "build-$number"
  cp dist/HoverRacer-Windows.zip dist/HoverRacer-source.zip "$SHARED/"
  mkdir -p "$SHARED/builds"
  [ -e "$SHARED/builds/HoverRacer-build-$number.zip" ] || cp dist/HoverRacer-Windows.zip "$SHARED/builds/HoverRacer-build-$number.zip"   # numbered copy so two PCs can match; never overwritten
  # Keep the plain copy in the shared folder current for anyone reading files there.
  git ls-files -z | grep -zv '^tools/test/' | tar --null -T - -cf - | tar -xf - -C "$SHARED/HoverRacer"
  echo "== released build $number: tagged, pushed, zips in $SHARED"
fi
