#!/bin/bash
# One command for builds. Run from anywhere inside a clone of the repository.
# On Windows, run it in Git Bash (it comes with Git for Windows).
#
#   tools/build.sh                 dev build: compile, quick start check, both zips in dist/
#   tools/build.sh --check-only    compile and quick start check, no zips
#   tools/build.sh --laps "3 4"    also robot laps on those maps (1 oval, 2 figure 8, 3 Skyway, 4 Riviera, 5 Icefall, 6 Redbark)
#   tools/build.sh --check-only --test "RC mode=1 cars=8 laps=1 secs=60"
#                                  also run one scene from tools/test/ with those settings
#   tools/build.sh --release       the next numbered build: tag build-N, push (only one side does this: tools/WORKFLOW.md)
#
# Needs Godot 4.8 (.NET version) and the .NET 10 SDK. If Godot isn't found, set GODOT to its full path;
# on Windows use the file that ends in _console.exe, the other one prints nothing. Zips also need Godot's
# export templates (in the editor: Editor > Manage Export Templates).
#
# Lap only the maps whose geometry changed. The build number shown in the game's
# bottom left is written into the exported copy here, never committed.
set -euo pipefail

REPO=$(cd "$(dirname "$0")/.." && pwd)
SHARED=${SHARED:-/mnt/project-files/racing-game}   # the cloud side's folder for zips; skipped where it doesn't exist
WORK=${WORK:-/tmp/hrbuild}
release=0; laps=""; test=""; zips=1
while [ $# -gt 0 ]; do
  case "$1" in
    --release) release=1 ;;
    --laps) laps="$2"; shift ;;
    --test) test="$2"; shift ;;
    --check-only) zips=0 ;;
    *) echo "unknown option $1"; exit 2 ;;
  esac
  shift
done

if [ -z "${GODOT:-}" ]; then
  for g in /opt/godot-editor/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64 \
           /c/Godot/Godot_v4.8*_console.exe /c/Godot/*/Godot_v4.8*_console.exe \
           "$(command -v godot4 || true)" "$(command -v godot || true)"; do
    if [ -n "$g" ] && [ -f "$g" ]; then GODOT="$g"; break; fi
  done
fi
if [ -z "${GODOT:-}" ] || [ ! -f "$GODOT" ]; then echo "Godot not found. Set GODOT to the full path of Godot 4.8, .NET version (see README.md)."; exit 1; fi
command -v dotnet >/dev/null || { echo "The .NET 10 SDK isn't installed (see README.md)."; exit 1; }
version=$("$GODOT" --version 2>/dev/null | tail -1 || true)
case "$version" in
  4.8*mono*) ;;
  "") echo "$GODOT printed nothing. On Windows, point GODOT at the file that ends in _console.exe."; exit 1 ;;
  *) echo "This is Godot $version, and the project needs 4.8, .NET version."; exit 1 ;;
esac

# On Windows "python3" can be a stub that only opens the Store, so try it before counting on it.
PYTHON=""
for p in python3 python; do if "$p" -c "" >/dev/null 2>&1; then PYTHON=$p; break; fi; done

zipdir() {   # zipdir NAME.zip FOLDER, in the current folder
  if command -v zip >/dev/null; then zip -qr "$1" "$2"
  elif [ -n "$PYTHON" ]; then "$PYTHON" -c 'import shutil,sys; shutil.make_archive(sys.argv[1][:-4], "zip", ".", sys.argv[2])' "$1" "$2"
  else "${SYSTEMROOT:-/c/Windows}/System32/tar.exe" -a -cf "$1" "$2"   # Windows' own tar writes zips
  fi
}

cd "$REPO"
remotes=""
if [ $release = 1 ]; then
  if [ -n "$(git status --porcelain)" ]; then echo "Commit or stash your changes before a release."; exit 1; fi
  # main has to hold everything both sides merged, and the number has to be new on both.
  for r in $(git remote | grep -xE 'origin|github'); do
    if git fetch -q --tags "$r" main; then
      git merge-base --is-ancestor FETCH_HEAD HEAD || { echo "$r has work on main that isn't here. Merge it first: git pull $r main"; exit 1; }
      remotes="$remotes $r"
    else echo "== WARNING: can't reach $r, so this build won't be on it"; fi
  done
  [ -n "$remotes" ] || { echo "Can't reach any remote."; exit 1; }
fi
# The last build's number: from the list, or from the tags if they are ahead of it.
last=$( { sed -n 's/^\([0-9][0-9]*\) .*/\1/p' tools/release/BUILDS.txt; git tag -l 'build-*' | sed 's/^build-//'; } | sort -n | tail -1)
if [ $release = 1 ]; then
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
if ! grep -q "Build succeeded" "$WORK/dotnet.log"; then grep -E " error " "$WORK/dotnet.log" | head -20 || true; echo "== build FAILED (log: $WORK/dotnet.log)"; exit 1; fi
echo "== compiled"

# Quick check: the game starts, runs 400 frames and quits with no errors.
status=0; out=$(timeout 180 "$GODOT" --headless --path . -- --check-frames 400 2>&1) || status=$?
if echo "$out" | grep -qE "ERROR|Exception|FATAL"; then echo "$out" | grep -E "ERROR|Exception|FATAL" | head -10; echo "== quick check FAILED"; exit 1; fi
if [ $status != 0 ]; then echo "$out" | tail -5; echo "== quick check FAILED: $([ $status = 124 ] && echo "still running after 3 minutes" || echo "the game quit with code $status")"; exit 1; fi
echo "== quick check passed (starts, runs, quits cleanly)"

# Robot laps and test scenes, only when asked: in a separate copy with the test tools added.
if [ -n "$laps$test" ]; then
  rm -rf "${WORK:?}/check"; cp -r "$WORK/HoverRacer" "$WORK/check"
  for f in "$REPO"/tools/test/*.cs.txt; do cp "$f" "$WORK/check/$(basename "${f%.txt}")"; done
  cp "$REPO"/tools/test/*.tscn "$WORK/check/"
  cd "$WORK/check"; dotnet build HoverRacer.sln >"$WORK/check.log" 2>&1 || true; grep -E " error " "$WORK/check.log" | head -5 || true
  "$GODOT" --headless --path . --build-solutions --quit >/dev/null 2>&1 || true
  for m in $laps; do
    echo "== laps, map $m"
    route=""; [ "$m" -ge 3 ] && route="route=mix"
    timeout 600 "$GODOT" --headless --path . res://T.tscn --fixed-fps 120 -- mode=$m $route laps=3 secs=250 car=car_1 >"$WORK/laps-$m.log" 2>&1 || true
    grep -E "^LAP|^RESULT|Exception" "$WORK/laps-$m.log" | head -8 || true
  done
  if [ -n "$test" ]; then
    echo "== test $test"
    read -r scene args <<<"$test"
    timeout 600 "$GODOT" --headless --path . "res://${scene%.tscn}.tscn" --fixed-fps 120 -- $args >"$WORK/test.log" 2>&1 || echo "== the test stopped with code $?"
    tail -40 "$WORK/test.log"; echo "== whole log: $WORK/test.log"
  fi
  cd "$WORK/HoverRacer"
fi

[ $zips = 1 ] || exit 0
mkdir -p build; "$GODOT" --headless --path . --export-release "Windows Desktop" build/HoverRacer.exe >"$WORK/export.log" 2>&1 || true
[ -f build/HoverRacer.pck ] || { tail -20 "$WORK/export.log"; echo "== export FAILED (are Godot's 4.8 .NET export templates installed?)"; exit 1; }
mkdir -p "$WORK/dist/HoverRacer-Windows"; cp -r build/* "$WORK/dist/HoverRacer-Windows/"
cp tuning/craft.cfg "$REPO/tools/release/README.txt" "$REPO/tools/release/RACE-ONLINE.txt" "$REPO/tools/release/LICENSES.txt" "$WORK/dist/HoverRacer-Windows/"
if [ -n "$PYTHON" ]; then "$PYTHON" tools/tuning-page/make.py "$WORK/dist/HoverRacer-Windows/tuning.html"
elif [ $release = 1 ]; then echo "== a release needs Python 3 for tuning.html"; exit 1
else echo "== no Python 3 here, so the zip goes without tuning.html"; fi
(cd "$WORK/dist" && zipdir HoverRacer-Windows.zip HoverRacer-Windows)
(cd "$REPO" && git ls-files -co --exclude-standard -z | grep -zv '^tools/test/' | tar --null -T - -cf - --transform 's,^,HoverRacer/,' | (cd "$WORK/dist" && tar -xf - && zipdir HoverRacer-source.zip HoverRacer && rm -rf "${WORK:?}/dist/HoverRacer"))
mkdir -p "$REPO/dist"; cp "$WORK/dist/"*.zip "$REPO/dist/"
echo "== zips in $REPO/dist (build $label)"

if [ $release = 1 ]; then
  cd "$REPO"
  now=$(date -u '+%Y-%m-%d %H:%M UTC')
  echo "$number - $now" >> tools/release/BUILDS.txt
  git commit -q -m "Build $number" tools/release/BUILDS.txt
  git tag -a "build-$number" -m "Build $number, zip sent $now"
  for r in $remotes; do
    if git push -q "$r" HEAD:main; then echo "== pushed to $r"
    elif [ "$r" = github ]; then echo "== WARNING: couldn't push to github, so its main is behind until a session that can push sends this commit: $(git rev-parse --short HEAD)"; continue
    else echo "== couldn't push to $r, so the zips stay in $REPO/dist"; exit 1; fi
    git push -q "$r" "build-$number" || echo "== WARNING: $r didn't take the tag build-$number. The build is still in tools/release/BUILDS.txt"
  done
  if [ -d "$SHARED" ]; then
    cp dist/HoverRacer-Windows.zip dist/HoverRacer-source.zip "$SHARED/"
    mkdir -p "$SHARED/builds"
    [ -e "$SHARED/builds/HoverRacer-build-$number.zip" ] || cp dist/HoverRacer-Windows.zip "$SHARED/builds/HoverRacer-build-$number.zip"   # numbered copy so two PCs can match; never overwritten
    # Keep the plain copy in the shared folder current for anyone reading files there.
    mkdir -p "$SHARED/HoverRacer"
    git ls-files -z | grep -zv '^tools/test/' | tar --null -T - -cf - | tar -xf - -C "$SHARED/HoverRacer"
    echo "== released build $number: tagged, pushed, zips in $SHARED"
  else
    echo "== released build $number: tagged, pushed, zips in $REPO/dist"
  fi
fi
