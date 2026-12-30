#!/bin/bash
set -eu
cd "$(dirname "$0")"
for k in "$@";do
 for phase in forge audit;do
  bash run.sh "$phase" "$k" > "/tmp/$k.$phase" 2>&1 || { tail -14 "/tmp/$k.$phase";exit 1; }
 done
 grep validation "/tmp/$k.audit"
done
