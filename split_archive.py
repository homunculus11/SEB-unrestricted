"""Split the Desktop snapshot into Git LFS parts and write its manifest."""

import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parent
ARCHIVES = ROOT / "archives"
ARCHIVE = ARCHIVES / "SEB-Unrestricted-Desktop.tar.gz"
PART_SIZE = 1024 * 1024 * 1024
BUFFER_SIZE = 8 * 1024 * 1024


def main():
    if not ARCHIVE.is_file():
        raise FileNotFoundError(ARCHIVE)

    complete = hashlib.sha256()
    parts = []
    with ARCHIVE.open("rb") as source:
        index = 1
        while True:
            first = source.read(BUFFER_SIZE)
            if not first:
                break

            path = ARCHIVES / f"SEB-Unrestricted-Desktop.tar.gz.part{index:03d}"
            digest = hashlib.sha256()
            size = 0
            with path.open("wb") as target:
                chunk = first
                while chunk and size < PART_SIZE:
                    target.write(chunk)
                    digest.update(chunk)
                    complete.update(chunk)
                    size += len(chunk)
                    if size < PART_SIZE:
                        chunk = source.read(min(BUFFER_SIZE, PART_SIZE - size))

            parts.append({"name": path.name, "size": size, "sha256": digest.hexdigest()})
            index += 1

    manifest = {
        "archive_name": ARCHIVE.name,
        "root_folder": "SEB-Unrestricted-Desktop",
        "archive_size": ARCHIVE.stat().st_size,
        "archive_sha256": complete.hexdigest(),
        "parts": parts,
    }
    (ARCHIVES / "manifest.json").write_text(
        json.dumps(manifest, indent=2) + "\n", encoding="utf-8"
    )
    print(f"Created {len(parts)} parts ({manifest['archive_size']} bytes)")


if __name__ == "__main__":
    main()
