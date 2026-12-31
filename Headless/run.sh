#!/bin/bash
# Headless/run.sh <TestName> [args...]: builds the real game scripts against Stubs/ and runs Tests/<TestName>.cs.
# DEFS=PLAYER compiles as a player build would (no UNITY_EDITOR), to catch editor-only code in runtime files.
cd "$(dirname "$0")" || exit 2
# No build servers left behind: they outlive the build and keep any lock it ran under.
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
test=${1%.cs}; test=${test##*/}; shift
defs=UNITY_EDITOR; [ "$DEFS" = PLAYER ] && defs=PLAYER
if [ "$defs" = PLAYER ]; then project=Runtime/Runtime.csproj; else project=Runner/Runner.csproj; fi
log=$(dotnet build "$project" -c Release -p:UseSharedCompilation=false -p:Test="$test" -p:Defs="$defs" -p:IntermediateOutputPath="obj/$test/" -o "out/$test" 2>&1) || { echo "$log" | grep -E 'error' | sed 's/ \[.*//' | sort -u | head -60; exit 1; }
[ "$defs" = PLAYER ] && { echo "PASS player build compiles"; exit 0; }
exec timeout "${TIMEOUT:-300}" dotnet "out/$test/Runner.dll" "$@"
