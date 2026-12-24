#!/usr/bin/env bash
# Put Blender on this Linux machine and print the folder it's in.
# The night shift's models were made with this exact version. Another one may not match them.
set -euo pipefail
version=4.3.2
fingerprint=4da1c956673c0485e63054e563ee69198cc8f80d8157dd7592dffc8a6a5592e6 # from Blender's own .sha256 file
home="${1:-$HOME/blender}"
name="blender-$version-linux-x64"
mkdir -p "$home"
if ! echo "$fingerprint  $home/$name.tar.xz" | sha256sum --check --status 2>/dev/null; then
  curl --fail --silent --show-error --location --retry 3 --output "$home/$name.tar.xz" \
    "https://download.blender.org/release/Blender${version%.*}/$name.tar.xz"
  echo "$fingerprint  $home/$name.tar.xz" | sha256sum --check --quiet
fi
[ -x "$home/$name/blender" ] || tar --extract --file "$home/$name.tar.xz" --directory "$home"
echo "$home/$name"
