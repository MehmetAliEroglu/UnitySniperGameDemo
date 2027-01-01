#!/bin/bash
set -e
cd "$(dirname "$0")"
export OPENBLAS_NUM_THREADS=1 OMP_NUM_THREADS=2
for id in "$@"; do
 for task in build verify render; do
  log="/tmp/$id.$task"
  args=(forge.py -- "$task" "$id")
  if [[ $task == verify ]]; then args=(verify.py -- "$id"); fi
  if [[ $task == render ]]; then args+=(Side Right Perspective FPS Detail Wireframe); fi
  blender -b -t 2 --factory-startup --python-exit-code 1 -P "${args[@]}" > "$log" 2>&1 || { tail -18 "$log"; exit 1; }
 done
done
