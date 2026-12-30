#!/bin/bash
# Checks a track and drives it once: a short report, with the line in the track file for each problem.
#
#   tools/check-track.sh oval              a file in tracks/
#   tools/check-track.sh oval --picture    also a picture from above, in dist/tracks/
#   tools/check-track.sh oval --no-drive   its shape and walls only, a few seconds
#   tools/check-track.sh map 6             a map laid out in C# (numbers as in tools/build.sh --laps)
#
# On Windows, run it in Git Bash. The first run takes about a minute longer, to make a copy of the
# project with the test scenes in it ($WORK, by default /tmp/hrtrack). Later runs only copy what changed.
set -euo pipefail
REPO=$(cd "$(dirname "$0")/.." && pwd)
WORK=${WORK:-/tmp/hrtrack}
name=""; map=""; picture=0; drive=1
while [ $# -gt 0 ]; do
  case "$1" in
    map) map="${2:?which map?}"; shift ;;
    --picture) picture=1 ;;
    --no-drive) drive=0 ;;
    -*) echo "unknown option $1"; exit 2 ;;
    *) name=$(basename "$1" .track) ;;
  esac
  shift
done
[ -n "$name$map" ] || { echo "Which track? There is: $(cd "$REPO/tracks" && ls *.track | sed 's/\.track//' | tr '\n' ' ')"; exit 2; }
if [ "$name" = oval ]; then map=1; fi
if [ "$name" = redbark ]; then map=6; fi
if [ "$name" = rustfall ]; then map=7; fi
if [ "$name" = pipes ]; then map=9; fi
if [ -n "$map" ]; then what="mode=$map"; else what="mode=8 track=$name"; fi

if [ -z "${GODOT:-}" ]; then
  for g in /opt/godot-editor/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64 \
           /c/Godot/Godot_v4.8*_console.exe /c/Godot/*/Godot_v4.8*_console.exe "$(command -v godot4 || true)" "$(command -v godot || true)"; do
    if [ -n "$g" ] && [ -f "$g" ]; then GODOT="$g"; break; fi
  done
fi
[ -f "${GODOT:-}" ] || { echo "Godot not found. Set GODOT to the full path of Godot 4.8, .NET version."; exit 1; }
command -v dotnet >/dev/null || export PATH="/c/Program Files/dotnet:$PATH"

# The copy. Track files are only copied; anything else that changed means compiling again.
mkdir -p "$WORK/check"
fresh=0; [ -d "$WORK/check/.godot" ] || fresh=1
cd "$REPO"
stamp=$( { git rev-parse HEAD; git ls-files -co --exclude-standard src tools/test scenes project.godot HoverRacer.csproj | tr '\n' '\0' | xargs -0 cksum 2>/dev/null; } | cksum)
if [ "$stamp" != "$(cat "$WORK/stamp" 2>/dev/null || true)" ]; then
  rm -rf "$WORK/check/src"
  git ls-files -co --exclude-standard -z | grep -zv '^tools/' | tar --null -T - -cf - | tar -xf - -C "$WORK/check"
  for f in tools/test/*.cs.txt; do cp "$f" "$WORK/check/$(basename "${f%.txt}")"; done
  cp tools/test/*.tscn "$WORK/check/"
  cd "$WORK/check"
  [ $fresh = 0 ] || timeout 300 "$GODOT" --headless --path . --import >/dev/null 2>&1 || true
  dotnet build HoverRacer.sln >"$WORK/dotnet.log" 2>&1 || true
  grep -q "Build succeeded" "$WORK/dotnet.log" || { grep -E " error " "$WORK/dotnet.log" | sort -u | head -8; echo "It doesn't compile (log: $WORK/dotnet.log)."; exit 1; }
  echo "$stamp" >"$WORK/stamp"
fi
rm -rf "$WORK/check/tracks"; cp -r "$REPO/tracks" "$WORK/check/"; cp "$REPO/tuning/craft.cfg" "$WORK/check/tuning/"
cd "$WORK/check"

if [ $picture = 1 ]; then
  mkdir -p "$REPO/dist/tracks"; shot="$REPO/dist/tracks/${name:-map$map}.png"
  command -v cygpath >/dev/null && shot=$(cygpath -m "$shot")
  timeout 120 "$GODOT" --path . --position 9000,9000 --audio-driver Dummy res://CHECK.tscn -- $what "picture=$shot" >"$WORK/check.log" 2>&1 || true
else
  timeout 120 "$GODOT" --headless --path . res://CHECK.tscn --fixed-fps 120 -- $what >"$WORK/check.log" 2>&1 || true
fi
sed -n 's/\r$//; s/^CHECK \(.*\)/\1/p' "$WORK/check.log"
grep -E "Exception|SCRIPT ERROR" "$WORK/check.log" | head -3 || true
if grep -q "^CHECK-STOP" "$WORK/check.log"; then exit 1; fi
[ $drive = 1 ] || exit 0

# The robot, all at once: three laps by each route, and each jump from a standing start where a car is put back.
robot() { timeout 200 "$GODOT" --headless --path . res://T.tscn --fixed-fps 120 -- $what car=car_1 "${@:2}" >"$WORK/$1.log" 2>&1 || true; }
robot main route=main laps=3 secs=400 &
grep -q "^BRANCH" "$WORK/check.log" && robot alternate route=alt laps=3 secs=400 &
while read -r _ lip land runup end; do
  robot "jump-$lip" at=m$runup v=0 end=m${end%$'\r'} secs=40 maxresets=0 &
done < <(grep "^JUMP " "$WORK/check.log" || true)
wait
for r in main alternate; do
  if [ $r = alternate ] && ! grep -q "^BRANCH" "$WORK/check.log"; then continue; fi
  laps=$(sed -n 's/^LAP [0-9]* route [a-z]* \([0-9.]*\)s.*/\1/p' "$WORK/$r.log" | tr '\n' ' ')
  resets=$(sed -n 's/^RESULT.*top \([0-9]*\) km.h, resets \([0-9]*\).*/top speed \1 km\/h, put back \2 times/p' "$WORK/$r.log")
  echo "robot, $r route: ${laps:-no lap finished} s; $resets"
  grep "^  RESET" "$WORK/$r.log" | head -4 | sed 's/^  RESET/  put back:/; s/ at (.*//' || true
done
while read -r _ lip land runup end; do
  log="$WORK/jump-$lip.log"
  if grep -q "^END" "$log"; then echo "jump at $((lip * 2)) m from a standing start at $((runup * 2)) m: made it. $(grep "^  AIR" "$log" | grep -E "from m($((lip-3))|$((lip-2))|$((lip-1))|$lip|$((lip+1))|$((lip+2))) " | head -1 | sed 's/.*\( at [0-9]* km.h\).*/It left the lip\1./')"
  else echo "problem, jump at $((lip * 2)) m from a standing start at $((runup * 2)) m: NOT made. Move runup further back or make it easier."; fi
done < <(grep "^JUMP " "$WORK/check.log" || true)
