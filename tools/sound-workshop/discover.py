"""List free, openly licensed recordings that could replace the Dogfight's code-made sounds.

Runs on GitHub's machines (the channel's own machine can't reach these sites). Writes one JSON
file of candidates with each file's page, direct link, license and length. Choosing and
downloading happen later, from sources.json, so a person can see what was picked and why.

Only sources that need no account, sign-up or payment are searched: Wikimedia Commons,
OpenGameArt and Kenney. Freesound is skipped because downloads need an account.

    python3 tools/sound-workshop/discover.py out/discovered.json
"""
import html
import json
import re
import sys
import time
import urllib.parse
import urllib.request

AGENT = "SpaceDragonSoundWorkshop/1.0 (game sound research; GitHub Actions)"
# Licenses that allow use and editing in a game with no payment. CC-BY needs a credit line.
# Share-alike and non-commercial licenses are left out on purpose.
OPEN = re.compile(r"^(cc0|cc-zero|public domain|pd|pdm|cc[- ]by[- ](1|2|2\.5|3|4)(\.0)?)$", re.I)

COMMONS_QUERIES = [
    "jet engine", "jet aircraft", "fighter jet", "military jet flyby", "afterburner", "airplane flyover",
    "jet flyby", "turbine whine", "aircraft cockpit", "cockpit warning", "wind strong", "wind gust",
    "wind howling", "storm wind", "whoosh", "air rush", "wind noise", "glider flight", "helicopter",
    "rocket launch", "airshow", "sonic boom",
]
OGA_PAGES = [
    "https://opengameart.org/content/wind-whoosh-loop", "https://opengameart.org/content/wind-loop",
    "https://opengameart.org/content/jet-engine-takeoff", "https://opengameart.org/content/fighter-engine-flyby",
    "https://opengameart.org/content/rocket-engine", "https://opengameart.org/content/space-flight-sound-effects",
    "https://opengameart.org/content/engine-sound", "https://opengameart.org/content/wind",
    "https://opengameart.org/content/airplane-prop-loop", "https://opengameart.org/content/60-cc0-sci-fi-sfx",
    "https://opengameart.org/content/sci-fi-sound-effects-library", "https://opengameart.org/content/whooshes",
    "https://opengameart.org/content/swishes-sound-pack", "https://opengameart.org/content/spaceship-engine-sound",
]
OGA_SEARCHES = ["wind", "jet", "engine loop", "whoosh", "thruster", "chime", "alarm", "flyby"]
KENNEY_PAGES = [
    "https://kenney.nl/assets/sci-fi-sounds", "https://kenney.nl/assets/interface-sounds",
    "https://kenney.nl/assets/impact-sounds", "https://kenney.nl/assets/digital-audio",
    "https://kenney.nl/assets/ui-audio",
]


def get(url, tries=4):
    for attempt in range(tries):
        try:
            request = urllib.request.Request(url, headers={"User-Agent": AGENT})
            with urllib.request.urlopen(request, timeout=40) as response:
                return response.read().decode("utf-8", "replace")
        except Exception as error:  # noqa: BLE001 - report and carry on
            if attempt == tries - 1:
                return "ERROR " + repr(error)
            # Commons asks unnamed clients to slow down; wait it out rather than give up.
            time.sleep((25 if "429" in repr(error) else 3) * (attempt + 1))


def strip(text):
    return html.unescape(re.sub(r"<[^>]+>", " ", text or "")).strip()


def commons():
    found = {}
    for query in COMMONS_QUERIES:
        params = {
            "action": "query", "format": "json", "generator": "search", "gsrnamespace": "6",
            "gsrsearch": "filetype:audio " + query, "gsrlimit": "40", "prop": "imageinfo",
            "iiprop": "url|size|mime|extmetadata|metadata",
        }
        text = get("https://commons.wikimedia.org/w/api.php?" + urllib.parse.urlencode(params))
        try:
            pages = json.loads(text).get("query", {}).get("pages", {})
        except ValueError:
            print("commons", query, text[:200]); continue
        for page in pages.values():
            info = (page.get("imageinfo") or [{}])[0]
            meta = info.get("extmetadata", {})
            license_name = strip(meta.get("LicenseShortName", {}).get("value"))
            length = None
            for item in info.get("metadata") or []:
                if item.get("name") == "length":
                    length = item.get("value")
            found[page["title"]] = {
                "source": "Wikimedia Commons", "query": query, "title": page["title"],
                "page": info.get("descriptionurl"), "url": info.get("url"), "bytes": info.get("size"),
                "mime": info.get("mime"), "seconds": length, "license": license_name,
                "license_url": strip(meta.get("LicenseUrl", {}).get("value")),
                "author": strip(meta.get("Artist", {}).get("value"))[:200],
                "description": strip(meta.get("ImageDescription", {}).get("value"))[:300],
                "open": bool(OPEN.match(license_name.replace("Public domain", "public domain"))),
            }
        time.sleep(5)
    return list(found.values())


def opengameart():
    pages = list(OGA_PAGES)
    for query in OGA_SEARCHES:
        text = get("https://opengameart.org/art-search-advanced?" + urllib.parse.urlencode(
            {"keys": query, "field_art_type_tid[]": "13", "sort_by": "count", "sort_order": "DESC", "items_per_page": "48"}))
        for link in re.findall(r'href="(/content/[a-z0-9\-]+)"', text):
            url = "https://opengameart.org" + link
            if url not in pages:
                pages.append(url)
        time.sleep(1)
    found = []
    for url in pages[:140]:
        text = get(url)
        title = strip((re.search(r"<title>(.*?)</title>", text, re.S) or [None, ""])[1])
        block = re.search(r'field-name-field-art-licenses(.*?)</div>\s*</div>\s*</div>', text, re.S)
        licenses = sorted(set(re.findall(r"(CC0|CC-BY(?:-SA)? [0-9.]+|GPL [0-9.]+|LGPL [0-9.]+|OGA-BY [0-9.]+)", strip(block.group(1)) if block else "")))
        author = strip((re.search(r'field-name-author-submitter.*?<a[^>]*>(.*?)</a>', text, re.S) or [None, ""])[1])
        files = sorted(set(re.findall(r'href="(https://opengameart\.org/sites/default/files/[^"]+)"', text)))
        files = [f for f in files if re.search(r"\.(ogg|wav|flac|mp3|zip)$", f, re.I)]
        found.append({"source": "OpenGameArt", "page": url, "title": title, "licenses": licenses,
                      "author": author, "files": files,
                      "open": bool(licenses) and all(l == "CC0" or l.startswith("CC-BY ") or l.startswith("OGA-BY") for l in licenses)})
        time.sleep(.7)
    return found


def kenney():
    found = []
    for url in KENNEY_PAGES:
        text = get(url)
        # The download link may sit in single or double quotes, or inside a data attribute.
        zips = sorted(set(re.findall(r"[\"']([^\"' ]+\.zip)[\"']", text)))
        license_text = "CC0" if re.search(r"Creative Commons CC0|CC0", text) else "unknown"
        found.append({"source": "Kenney", "page": url, "files": [urllib.parse.urljoin(url, z) for z in zips],
                      "license": license_text, "open": license_text == "CC0"})
    return found


def main(path):
    import os
    os.makedirs(os.path.dirname(path), exist_ok=True)
    # DISCOVER may narrow a run: "commons: <words>" lines search only those words on Commons.
    marker = os.path.join(os.path.dirname(os.path.abspath(__file__)), "DISCOVER")
    lines = [l.strip() for l in open(marker, encoding="utf-8")] if os.path.exists(marker) else []
    asked = [l.split(":", 1)[1].strip() for l in lines if l.startswith("commons:")]
    # "set: <name>" sends a run to assets/source/audio/open-<name>/ and lets "oga:", "oga-page:" and
    # "kenney:" lines choose OpenGameArt searches, pages and Kenney packs for that set (SD-186 combat set).
    chosen = [l.split(":", 1)[1].strip() for l in lines if l.startswith("set:")]
    if chosen:
        COMMONS_QUERIES[:] = asked
        OGA_SEARCHES[:] = [l.split(":", 1)[1].strip() for l in lines if l.startswith("oga:")]
        OGA_PAGES[:] = [l.split(":", 1)[1].strip() for l in lines if l.startswith("oga-page:")]
        KENNEY_PAGES[:] = [l.split(":", 1)[1].strip() for l in lines if l.startswith("kenney:")]
        path = path.replace("open-flight", "open-" + chosen[0])
        os.makedirs(os.path.dirname(path), exist_ok=True)
        result = {"made": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "set": chosen[0], "commons": commons(),
                  "opengameart": opengameart(), "kenney": kenney()}
    elif asked:
        COMMONS_QUERIES[:] = asked
        result = {"made": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "commons": commons(), "opengameart": [], "kenney": []}
        path = path.replace(".json", "-commons.json")
    else:
        result = {"made": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "commons": commons(),
                  "opengameart": opengameart(), "kenney": kenney()}
    with open(path, "w", encoding="utf-8") as handle:
        json.dump(result, handle, indent=1, ensure_ascii=False)
    print("commons", len(result["commons"]), "open", sum(c["open"] for c in result["commons"]))
    print("opengameart", len(result["opengameart"]), "open", sum(c["open"] for c in result["opengameart"]))
    print("kenney", [k["files"] for k in result["kenney"]])


if __name__ == "__main__":
    main(sys.argv[1])
