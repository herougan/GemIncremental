#!/bin/bash
# Runs every test, then checks a player build compiles. Exit code is the number of failures.
cd "$(dirname "$0")" || exit 2
failed=0
for file in Tests/*.cs; do
  name=$(basename "$file" .cs)
  if output=$(./run.sh "$name" 2>&1); then echo "ok    $name"; else failed=$((failed+1)); echo "FAIL  $name"; echo "$output" | grep -E 'FAIL|error|xception' | head -15; fi
done
DEFS=PLAYER ./run.sh PlayerBuild || { failed=$((failed+1)); echo "FAIL  player build"; }
exit $failed
