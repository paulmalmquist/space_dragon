#!/usr/bin/env bash
# Runs on GitHub's machine (see .github/workflows/tripo-relay.yml). Never prints a link.
set -euo pipefail
set +x
nonce=$(python3 -c "import json;print(json.load(open('tools/tripo/relay/request.json'))['nonce'])")
[[ "$nonce" =~ ^[A-Za-z0-9-]{8,64}$ ]] || { echo "bad nonce"; exit 1; }
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$work/key.pem" 2>/dev/null
mkdir -p tools/tripo/relay/key
openssl pkey -in "$work/key.pem" -pubout -out "tools/tripo/relay/key/$nonce.pub.pem"
git config user.name "tripo-relay"; git config user.email "tripo-relay@users.noreply.github.com"
git add "tools/tripo/relay/key/$nonce.pub.pem"; git commit -q -m "Tripo relay: public key for $nonce [skip ci]"
git push -q origin HEAD:claude/tripo-inbox
echo "Public key pushed for $nonce; waiting for sealed links."
for i in $(seq 1 240); do
  sleep 15
  git pull -q --rebase origin claude/tripo-inbox || true
  [[ -f "tools/tripo/relay/sealed/$nonce.key" && -f "tools/tripo/relay/sealed/$nonce.bin" ]] && break
done
[[ -f "tools/tripo/relay/sealed/$nonce.key" ]] || { echo "No sealed links arrived."; exit 1; }
openssl pkeyutl -decrypt -inkey "$work/key.pem" -pkeyopt rsa_padding_mode:oaep -pkeyopt rsa_oaep_md:sha256 \
  -in "tools/tripo/relay/sealed/$nonce.key" -out "$work/pass"
openssl enc -d -aes-256-cbc -pbkdf2 -iter 200000 -pass "file:$work/pass" -in "tools/tripo/relay/sealed/$nonce.bin" -out "$work/list.tsv"
out="tools/tripo/relay/inbox/$nonce"; mkdir -p "$out"
ok=0; bad=0
while IFS=$'\t' read -r name url; do
  [[ "$name" =~ ^[a-z0-9-]{1,64}$ ]] || { echo "skipped a bad name"; bad=$((bad+1)); continue; }
  echo "::add-mask::$url"
  # Only Tripo's own download host.
  [[ "$url" == https://tripo-data.rg1.data.tripo3d.com/* ]] || { echo "$name: not a Tripo download"; bad=$((bad+1)); continue; }
  if curl --fail --silent --location --retry 3 --max-time 600 --output "$out/$name.tripo" "$url" && \
     [[ "$(head -c 4 "$out/$name.tripo")" == "glTF" ]]; then
    echo "$name: $(stat -c %s "$out/$name.tripo") bytes"; ok=$((ok+1))
  else
    echo "$name: download failed"; rm -f "$out/$name.tripo"; bad=$((bad+1))
  fi
done < "$work/list.tsv"
git rm -q "tools/tripo/relay/sealed/$nonce.key" "tools/tripo/relay/sealed/$nonce.bin"
git add "$out" || true
git commit -q -m "Tripo relay: $ok models for $nonce ($bad failed) [skip ci]"
for t in 1 2 3 4; do git push -q origin HEAD:claude/tripo-inbox && break; git pull -q --rebase origin claude/tripo-inbox; done
echo "Done: $ok fetched, $bad failed."
