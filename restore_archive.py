"""Verify and restore the original Desktop folder from Git LFS archive parts."""

import hashlib
import json
import tarfile
from pathlib import Path


ROOT = Path(__file__).resolve().parent
ARCHIVES = ROOT / "archives"
MANIFEST = json.loads((ARCHIVES / "manifest.json").read_text(encoding="utf-8"))
ARCHIVE = ROOT / MANIFEST["archive_name"]


def copy_and_hash(source, target, expected_sha256):
    digest = hashlib.sha256()
    with source.open("rb") as inp:
        while chunk := inp.read(8 * 1024 * 1024):
            digest.update(chunk)
            target.write(chunk)
    actual = digest.hexdigest()
    if actual != expected_sha256:
        raise ValueError(f"SHA-256 mismatch for {source.name}: {actual}")


complete = hashlib.sha256()
with ARCHIVE.open("wb") as output:
    for part in MANIFEST["parts"]:
        path = ARCHIVES / part["name"]
        if path.stat().st_size != part["size"]:
            raise ValueError(f"Size mismatch for {path.name}; run git lfs pull")
        digest = hashlib.sha256()
        with path.open("rb") as inp:
            while chunk := inp.read(8 * 1024 * 1024):
                digest.update(chunk)
                complete.update(chunk)
                output.write(chunk)
        if digest.hexdigest() != part["sha256"]:
            raise ValueError(f"SHA-256 mismatch for {path.name}")

if ARCHIVE.stat().st_size != MANIFEST["archive_size"] or complete.hexdigest() != MANIFEST["archive_sha256"]:
    raise ValueError("Complete archive verification failed")

with tarfile.open(ARCHIVE, "r:gz") as archive:
    archive.extractall(ROOT, filter="data")

print(f"Restored {MANIFEST['root_folder']} to {ROOT}")
