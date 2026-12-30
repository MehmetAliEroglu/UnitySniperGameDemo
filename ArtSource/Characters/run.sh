#!/bin/bash
set -e
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1 OMP_NUM_THREADS=2 OPENBLAS_NUM_THREADS=1
blender -b -t 2 --factory-startup --python-exit-code 1 -P "$1.py" -- "${@:2}"
