#!/usr/bin/env python3
"""Fetch the bundled fonts (Inter and Vazirmatn) and cut small subsets.

Both apps (Android and Windows) run this script with the same pinned versions,
so they bundle the same font files and text looks the same on both.

Needs: fonttools (pip install fonttools==4.69.1). Uses only the Python standard library.
"""

import argparse
import hashlib
import io
import os
import sys
import urllib.request
import zipfile

INTER_URL = "https://github.com/rsms/inter/releases/download/v4.1/Inter-4.1.zip"
INTER_SHA256 = "9883fdd4a49d4fb66bd8177ba6625ef9a64aa45899767dde3d36aa425756b11e"
VAZIR_URL = "https://github.com/rastikerdar/vazirmatn/releases/download/v33.003/vazirmatn-v33.003.zip"
VAZIR_SHA256 = "0a9afd41967e6f57096a56a181a23f81a2b999b62f1f2a4e4b26736580854fdb"

# Latin letters, digits, punctuation, and the marks used on the screen.
LATIN = "U+0020-007E,U+00A0-00FF,U+2010-2027"
# Latin set plus the Arabic/Persian block and ZWNJ/ZWNJ joiners.
PERSIAN = LATIN + ",U+0600-06FF,U+200C-200F"

WEIGHTS = [
    ("Regular", "regular"),
    ("Medium", "medium"),
    ("SemiBold", "semibold"),
    ("Bold", "bold"),
    ("ExtraBold", "extrabold"),
]


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def download(url: str, expected: str, cache_dir: str) -> bytes:
    os.makedirs(cache_dir, exist_ok=True)
    path = os.path.join(cache_dir, url.rsplit("/", 1)[-1])
    if os.path.exists(path):
        with open(path, "rb") as f:
            data = f.read()
        if expected.startswith("PLACEHOLDER") or sha256(data) == expected:
            return data
    print("Downloading", url)
    with urllib.request.urlopen(url, timeout=120) as r:
        data = r.read()
    actual = sha256(data)
    if not expected.startswith("PLACEHOLDER") and actual != expected:
        raise SystemExit(f"Checksum mismatch for {url}: got {actual}")
    with open(path, "wb") as f:
        f.write(data)
    return data


def subset(zip_data: bytes, member: str, unicodes: str, out_file: str) -> None:
    from fontTools import subset as ft_subset
    from fontTools.ttLib import TTFont

    with zipfile.ZipFile(io.BytesIO(zip_data)) as z:
        font_bytes = z.read(member)
    font = TTFont(io.BytesIO(font_bytes))
    options = ft_subset.Options()
    options.name_IDs = ["*"]
    options.name_legacy = True
    options.name_languages = ["*"]
    options.layout_features = ["*"]
    subsetter = ft_subset.Subsetter(options=options)
    subsetter.populate(unicodes=ft_subset.parse_unicodes(unicodes))
    subsetter.subset(font)
    font.save(out_file)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True, help="folder for the .ttf files")
    parser.add_argument("--cache", default=os.path.join(os.environ.get("TMPDIR", "/tmp"), "fchat-fonts"))
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    inter = download(INTER_URL, INTER_SHA256, args.cache)
    vazir = download(VAZIR_URL, VAZIR_SHA256, args.cache)

    for weight, lower in WEIGHTS:
        subset(inter, f"extras/ttf/Inter-{weight}.ttf", LATIN, os.path.join(args.out, f"inter_{lower}.ttf"))
        subset(vazir, f"fonts/ttf/Vazirmatn-{weight}.ttf", PERSIAN, os.path.join(args.out, f"vazirmatn_{lower}.ttf"))
        print("Wrote", f"inter_{lower}.ttf", f"vazirmatn_{lower}.ttf")
    return 0


if __name__ == "__main__":
    sys.exit(main())
