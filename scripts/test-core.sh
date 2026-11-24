#!/bin/sh
set -eu

project_dir=$(CDPATH= cd "$(dirname "$0")/.." && pwd)
compiler=${MCS:-mcs}
runtime=${MONO:-mono}

for tool in "$compiler" "$runtime"; do
    if ! command -v "$tool" >/dev/null 2>&1; then
        printf 'Required executable is missing: %s\n' "$tool" >&2
        exit 1
    fi
done

temp_dir=$(mktemp -d "${TMPDIR:-/tmp}/fishing-core-tests.XXXXXX")
trap 'rm -rf "$temp_dir"' 0
trap 'exit 1' HUP INT TERM

"$compiler" -out:"$temp_dir/FishingCoreSmoke.exe" \
    "$project_dir/Assets/Fishing/Runtime/FishingCore.cs" \
    "$project_dir/Assets/Fishing/Runtime/AtomicSaveFile.cs" \
    "$project_dir/tests/FishingCoreSmoke.cs"
"$runtime" "$temp_dir/FishingCoreSmoke.exe"
