#!/usr/bin/env bash
# Put Blender on this Linux machine and print the folder it's in.
# The night shift's models were made with this exact version. Another one may not match them.
set -euo pipefail
version=4.3.2
fingerprint=4da1c956673c0485e63054e563ee69198cc8f80d8157dd7592dffc8a6a5592e6 # from Blender's own .sha256 file
home="${1:-$HOME/blender}"
name="blender-$version-linux-x64"
mkdir -p "$home"
ready() { echo "$fingerprint  $home/$name.tar.xz" | sha256sum --check --status 2>/dev/null; }
# Blender's own site sometimes turns cloud machines away, so try a mirror next. The fingerprint decides, not the site.
for site in https://download.blender.org/release https://mirrors.ocf.berkeley.edu/blender/release https://mirror.clarkson.edu/blender/release; do
  ready && break
  curl --fail --silent --show-error --location --retry 2 --output "$home/$name.tar.xz" "$site/Blender${version%.*}/$name.tar.xz" >&2 || true
done
ready || { echo "No site gave a Blender that matches its fingerprint." >&2; exit 1; }
[ -x "$home/$name/blender" ] || tar --extract --file "$home/$name.tar.xz" --directory "$home"
echo "$home/$name"

