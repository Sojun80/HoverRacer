#!/bin/bash
# shoot.sh projectdir outdir mode spec...   one process per picture, Forward+ on software Vulkan, 4 at a time
P=$1; O=$2; M=$3; shift 3
G=${GODOT:-/opt/godot-editor/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
mkdir -p $O
export VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
for spec in "$@"; do
  ( timeout 300 xvfb-run -a -s "-screen 0 1600x900x24" $G --path $P --audio-driver Dummy --rendering-method forward_plus --resolution 1600x900 res://S.tscn -- $M $spec 2>&1 | grep -E "^SHOT" | cut -c1-90
    f=/tmp/frames_out/off_${spec//:/_}.png; [ -f $f ] && mv $f $O/ ) &
  while [ $(jobs -r | wc -l) -ge 4 ]; do sleep 1; done
done
wait
