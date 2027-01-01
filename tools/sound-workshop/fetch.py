"""Download the recordings chosen in sources.json, exactly as their sites serve them.

Runs on GitHub's machines. Each file is saved under its id with its SHA-256, so the edited game
cues can always be traced back to an untouched original. A zip (Kenney's packs) is opened and
only the members named in "members" are kept; its full member list goes in the receipt so the
next pass can pick from it.

    python3 tools/sound-workshop/fetch.py tools/sound-workshop/sources.json <raw folder>
"""
import hashlib
import io
import subprocess
import json
import os
import sys
import time
import urllib.request
import zipfile

AGENT = "SpaceDragonSoundWorkshop/1.0 (game sound research; GitHub Actions)"
ALLOWED = {"CC0", "Public domain", "CC BY 3.0", "CC BY 4.0", "CC BY 2.0", "CC BY 2.5", "CC BY 1.0"}


def download(url):
    for attempt in range(3):
        try:
            request = urllib.request.Request(url, headers={"User-Agent": AGENT})
            with urllib.request.urlopen(request, timeout=120) as response:
                return response.read()
        except Exception:  # noqa: BLE001
            if attempt == 2:
                raise
            time.sleep(3 + 4 * attempt)


LISTEN = (".wav", ".flac", ".aif", ".aiff")


def listen_copy(folder, name):
    """A plain Ogg Vorbis copy (quality 8) beside an original that Git keeps in LFS, so a machine
    that can't reach LFS can still hear and cut it. The original stays untouched for the record."""
    if os.path.splitext(name)[1].lower() not in LISTEN:
        return None
    os.makedirs(os.path.join(folder, "listen"), exist_ok=True)
    target = os.path.join("listen", os.path.splitext(name)[0] + ".ogg")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", os.path.join(folder, name), "-c:a", "libvorbis", "-q:a", "8",
                    os.path.join(folder, target)], check=True)
    return target


def main(sources_path, folder, listen=False):
    os.makedirs(folder, exist_ok=True)
    sources = json.load(open(sources_path, encoding="utf-8"))["sources"]
    receipt = []
    for source in sources:
        if source["license"] not in ALLOWED:
            raise SystemExit(f"{source['id']}: license {source['license']} is not on the allowed list")
        entry = {key: source.get(key) for key in ("id", "url", "page", "license", "author", "source")}
        try:
            data = download(source["url"])
        except Exception as error:  # noqa: BLE001
            entry["error"] = repr(error); receipt.append(entry); print("FAILED", source["id"], error); continue
        entry["download_sha256"] = hashlib.sha256(data).hexdigest(); entry["download_bytes"] = len(data)
        if source["url"].lower().endswith(".zip"):
            archive = zipfile.ZipFile(io.BytesIO(data))
            entry["members_available"] = [n for n in archive.namelist() if not n.endswith("/")]
            entry["kept"] = []
            members = source.get("members", [])
            if members == "*":
                # Every sound in the pack, smallest first, up to 40 MB, so a pack's contents can be auditioned.
                sounds = sorted((info for info in archive.infolist()
                                 if os.path.splitext(info.filename)[1].lower() in (".ogg", ".wav", ".mp3", ".flac")
                                 and "__MACOSX" not in info.filename), key=lambda info: info.file_size)
                members, budget = [], 40 << 20
                for info in sounds:
                    if info.file_size <= budget:
                        members.append(info.filename); budget -= info.file_size
            for member in members:
                blob = archive.read(member)
                name = source["id"] + "--" + os.path.basename(member).replace(" ", "_")
                open(os.path.join(folder, name), "wb").write(blob)
                kept = {"member": member, "file": name, "sha256": hashlib.sha256(blob).hexdigest(), "bytes": len(blob)}
                copy = listen_copy(folder, name) if listen else None
                if copy:
                    kept["listen"] = copy
                entry["kept"].append(kept)
        else:
            extension = os.path.splitext(source["url"].split("?")[0])[1].lower()
            name = source["id"] + extension
            open(os.path.join(folder, name), "wb").write(data)
            entry["file"] = name
            if listen:
                entry["listen"] = listen_copy(folder, name)
        # Keep the page as the site served it today, so its license can be read later without trusting a scraper.
        if source.get("page"):
            try:
                os.makedirs(os.path.join(folder, "pages"), exist_ok=True)
                page = download(source["page"])
                open(os.path.join(folder, "pages", source["id"] + ".html"), "wb").write(page)
                entry["page_sha256"] = hashlib.sha256(page).hexdigest()
            except Exception as error:  # noqa: BLE001
                entry["page_error"] = repr(error)
        receipt.append(entry); print("ok", source["id"], entry["download_bytes"])
        time.sleep(1)
    json.dump({"made": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "files": receipt},
              open(os.path.join(folder, "fetch-receipt.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], "--listen-copies" in sys.argv[3:])
