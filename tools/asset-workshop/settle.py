"""Keep the old picture when the new one looks the same, so the repository doesn't fill up with copies.

    python tools/asset-workshop/settle.py OLD NEW

Two machines never render exactly the same pixels. Any .jpg in NEW that nobody could tell from its namesake
in OLD is replaced by the old file. Everything else is left alone. Needs only Pillow.
"""
import pathlib
import sys


def same(old, new):
    """True when no patch of the picture, about a twentieth of its width, has visibly changed."""
    from PIL import Image, ImageChops
    a, b = (Image.open(p).convert("RGB") for p in (old, new))
    if a.size != b.size:
        return False
    patches = ImageChops.difference(a, b).resize((20, max(1, round(20 * a.height / a.width))), Image.BOX)
    return max(high for _, high in patches.getextrema()) <= 2


if __name__ == "__main__":
    before, after = (pathlib.Path(a).resolve() for a in sys.argv[1:3])
    kept = 0
    for picture in sorted(after.rglob("*.jpg")):
        earlier = before / picture.relative_to(after)
        if earlier.is_file() and same(earlier, picture):
            picture.write_bytes(earlier.read_bytes())
            kept += 1
    print(f"{after.name}: kept {kept} pictures that hadn't changed")
