#!/usr/bin/env bash
# The engine sounds: make the loops of the makes in src/audio/EngineBrand.cs, measure them, or render a clip of all cars.
#   tools/sound/engines.sh make               write audio/sfx/engine_*.wav again
#   tools/sound/engines.sh measure            pitch, low end, throb, hiss and loudness of every car
#   tools/sound/engines.sh demo=FILE.wav      all cars, make by make from small to big, with the order in FILE.txt
#   tools/sound/engines.sh cars               check that the game plays each car's own engine
# How the loops are made is in tools/test/Engines.cs.txt. Needs Godot and .NET as tools/build.sh does, no Python.
set -euo pipefail
export PATH="$HOME/.dotnet:$PATH"
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
: "${GODOT:?Set GODOT to the Godot 4.8 .NET _console.exe}"
work="${WORK:-/tmp/hrtrack}/check"
full() { if command -v cygpath >/dev/null; then cygpath -m "$1"; else realpath -m "$1"; fi; }
args=()
for a in "$@"; do
  case "$a" in
    make) args+=("make=$(full "$REPO/audio/sfx")") ;;
    demo=*) args+=("demo=$(full "${a#demo=}")") ;;
    *) args+=("$a") ;;
  esac
done
"$REPO/tools/check-track.sh" oval --no-drive | grep -E "error|compile" || true   # refreshes the working copy with the test scenes
mkdir -p "$work/audio"; cp -r "$REPO/audio/sfx" "$work/audio/"
cd "$work"; "$GODOT" --headless --path . --import >/dev/null 2>&1 || true
"$GODOT" --headless --path . res://ENGINES.tscn --fixed-fps 120 -- "${args[@]}" 2>&1 | grep --line-buffered -E "^(ENG|CAR|SEAM|CLIPS|seams|made|---|[0-9]+[:.])|ERROR|Exception|error|^ +at " || true
if [ "${1:-}" = make ]; then
  # Uncompressed, like every other loop. Godot fills in the rest of the file.
  for w in "$REPO"/audio/sfx/engine_*.wav; do
    [ -f "$w.import" ] || printf '[remap]\n\nimporter="wav"\ntype="AudioStreamWAV"\n\n[deps]\n\nsource_file="res://audio/sfx/%s"\n\n[params]\n\nforce/8_bit=false\nforce/mono=false\nforce/max_rate=false\nforce/max_rate_hz=44100\nedit/trim=false\nedit/normalize=false\nedit/loop_mode=0\nedit/loop_begin=0\nedit/loop_end=-1\ncompress/mode=0\n' "$(basename "$w")" >"$w.import"
  done
  cd "$REPO"; "$GODOT" --headless --path . --import >/dev/null 2>&1 || true
fi
