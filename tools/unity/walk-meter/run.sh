#!/bin/bash
# The whole walking meter, the shots and the hands, in about two minutes: the groups don't depend on each other, so they run side by side.
#   tools/unity/walk-meter/run.sh
# `dotnet test tools/unity/walk-meter` runs the same tests one after another.
set -u
cd "$(dirname "$0")" || exit 1
dotnet build -c Release --nologo -v q -clp:ErrorsOnly || exit 1
logs="$(mktemp -d)"; groups="whole snaps1 snaps2 snaps3 rates1 rates2 rates3 old shots1 shots2 shots3 shade touch1 touch2 touch3 touch4 rest"
filter() { if [ "$1" = rest ]; then printf "%s" "$groups" | sed 's/ rest$//' | tr ' ' '\n' | sed 's/^/TestCategory!=/' | paste -sd '&'; else printf 'TestCategory=%s' "$1"; fi; }
export -f filter; export groups logs
printf '%s\n' $groups | xargs -P "$(nproc)" -I{} bash -c 'dotnet test --no-build --nologo -c Release --filter "$(filter {})" --logger "console;verbosity=normal" > "$logs/{}.txt" 2>&1; echo $? > "$logs/{}.code"'
failed=0
for group in $groups; do
  grep -hE '^ +(Passed|Failed) |Error Message|Expected|But was|^ *(whole|new|old|all|feet|turns|steps|changes|shoulders|touch|arms|gaits|pivots).* (at|corner) ' "$logs/$group.txt" | awk '!seen[$0]++'
  # A group that ran nothing is a mistake, not a pass.
  if [ "$(cat "$logs/$group.code")" != 0 ] || ! grep -q '^ *Passed ' "$logs/$group.txt"; then failed=1; echo "FAILED: $group"; tail -40 "$logs/$group.txt"; fi
done
exit $failed
