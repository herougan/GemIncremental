#!/bin/bash
# Runs every test, JOBS at a time (all cores but one), then checks a player build compiles. Exit code is the number of failures.
cd "$(dirname "$0")" || exit 2
one() {
  if output=$(./run.sh "$1" 2>&1); then echo "ok    $1"; else echo "FAIL  $1"$'\n'"$(echo "$output" | grep -E 'FAIL|error|xception' | head -15)"; fi
}
export -f one
dotnet restore Runner/Runner.csproj > /dev/null
results=$(ls Tests/*.cs | xargs -n1 basename -s .cs | xargs -P "${JOBS:-$(( $(nproc) > 2 ? $(nproc) - 1 : 1 ))}" -I{} bash -c 'one {}' | tee >(cat >&2)) # not /dev/stderr: that opens the log a second time and writes over its start
failed=$(grep -c '^FAIL  ' <<< "$results")
DEFS=PLAYER ./run.sh PlayerBuild || { failed=$((failed+1)); echo "FAIL  player build"; }
exit "$failed"
