#!/bin/bash
# Checks our scripts against the C# source Unity publishes for this version, for the Editor and for a player build.
# The first run fetches about 150 MB into ~/.cache (UNITY_SOURCE=folder for elsewhere). Those sources are Unity's, for
# reference only: they stay out of this repository. Add "nulls" to list every ?. and ?? on a Unity object as well.
cd "$(dirname "$0")" || exit 2
from=${UNITY_SOURCE:-$HOME/.cache/gemtd-unity}
get() { # folder, repository, branch or tag, patterns...
  [ -d "$from/$1/.git" ] && return
  echo "fetching $2 $3"; mkdir -p "$from"
  git -c advice.detachedHead=false clone -q --depth 1 --filter=blob:none --no-checkout -b "$3" "https://github.com/Unity-Technologies/$2.git" "$from/$1" || exit 2
  git -C "$from/$1" sparse-checkout set --no-cone "${@:4}" && GIT_LFS_SKIP_SMUDGE=1 git -C "$from/$1" -c advice.detachedHead=false checkout -q || exit 2
}
get engine UnityCsReference 6000.5 '/Runtime/**/*.cs' '/Modules/**/*.cs' '/Editor/Mono/**/*.cs'
get graphics Graphics 6000.5/staging '/Packages/com.unity.render-pipelines.core/Runtime/**/*.cs' '/Packages/com.unity.render-pipelines.universal/Runtime/**/*.cs' '/Packages/com.unity.render-pipelines.universal-config/**/*.cs'
get input InputSystem 1.20.0 '/Packages/com.unity.inputsystem/InputSystem/**/*.cs'
log=$(dotnet build -c Release -o ../out/AgainstUnity -p:IntermediateOutputPath=obj/ 2>&1) || { echo "$log" | grep error | sort -u | head; exit 1; }
bad=0
for kind in editor player; do echo "as in the $kind:"; dotnet ../out/AgainstUnity/AgainstUnity.dll ../.. "$from" $kind "$@" || bad=1; done
exit $bad
