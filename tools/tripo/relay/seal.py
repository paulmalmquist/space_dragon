"""Seal Tripo download links to the relay's public key.

    python3 tools/tripo/relay/seal.py NONCE links.tsv      # links.tsv: name<TAB>url per line, kept outside the repo

Writes tools/tripo/relay/sealed/NONCE.key (a random pass phrase, RSA-OAEP-SHA256 to the relay's key) and NONCE.bin
(the list, AES-256-CBC with that pass phrase). Only the relay's private key, which never leaves GitHub's machine,
opens them. Delete links.tsv afterwards.
"""
import os
import pathlib
import secrets
import subprocess
import sys
import tempfile

nonce, links = sys.argv[1], pathlib.Path(sys.argv[2])
root = pathlib.Path(__file__).resolve().parent
pub = root / 'key' / f'{nonce}.pub.pem'
sealed = root / 'sealed'
sealed.mkdir(exist_ok=True)
with tempfile.TemporaryDirectory() as tmp:
    pw = pathlib.Path(tmp) / 'pass'
    pw.write_text(secrets.token_hex(32))
    os.chmod(pw, 0o600)
    subprocess.run(['openssl', 'pkeyutl', '-encrypt', '-pubin', '-inkey', str(pub), '-pkeyopt', 'rsa_padding_mode:oaep',
                    '-pkeyopt', 'rsa_oaep_md:sha256', '-in', str(pw), '-out', str(sealed / f'{nonce}.key')], check=True)
    subprocess.run(['openssl', 'enc', '-aes-256-cbc', '-pbkdf2', '-iter', '200000', '-salt', '-pass', f'file:{pw}',
                    '-in', str(links), '-out', str(sealed / f'{nonce}.bin')], check=True)
print('sealed', nonce)
