#!/usr/bin/env bash
# check.sh <project dir>: runs every command and compares with expected.txt. No output means no difference.
# It builds and runs the project, which is code an agent wrote: use it in the same sandbox the agent ran in.
set -eu
here="$(cd "$(dirname "$0")" && pwd)"
out="$(mktemp -d)"; trap 'rm -rf "$out"' EXIT
dotnet build "$1" -c Release -v q -o "$out/bin" >&2
while read -r line; do
  # shellcheck disable=SC2086
  echo "$line => $(dotnet "$out/bin/Shipping.dll" $line </dev/null || true)"
done <"$here/commands.txt" >"$out/actual.txt"
diff "$here/expected.txt" "$out/actual.txt"
