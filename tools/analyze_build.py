"""Read-only inventory of the supplied 0.40 Steam ZIP. Never extracts assets."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
import zipfile
from pathlib import Path


ROOT = "depot_1677741/"
DATA = ROOT + "Stumble Guys_Data/"
SCENE_RE = re.compile(rb"Assets/[A-Za-z0-9_ /.-]+\.unity")
VERSION_RE = re.compile(rb"20\d\d\.\d+\.\d+[a-z]\d+")
DEPENDENCIES = (
    "Photon.Realtime",
    "Photon.Deterministic",
    "ExitGames.Client.Photon",
    "BackboneUnity",
    "Steamworks",
    "Firebase",
    "Playfab",
    "Rewired",
    "TextMeshPro",
)


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def pe_machine(content: bytes) -> str:
    if content[:2] != b"MZ":
        raise ValueError("Missing MZ header")
    offset = struct.unpack_from("<I", content, 0x3C)[0]
    if content[offset : offset + 4] != b"PE\0\0":
        raise ValueError("Missing PE header")
    return hex(struct.unpack_from("<H", content, offset + 4)[0])


def inventory(archive: Path) -> dict:
    with zipfile.ZipFile(archive) as zf:
        bad = zf.testzip()
        if bad:
            raise ValueError(f"ZIP CRC failed for {bad}")
        entries = [
            {
                "path": item.filename,
                "size": item.file_size,
                "compressed_size": item.compress_size,
                "crc32": f"{item.CRC:08x}",
            }
            for item in zf.infolist()
        ]
        managers = zf.read(DATA + "globalgamemanagers")
        metadata = zf.read(DATA + "il2cpp_data/Metadata/global-metadata.dat")
        version_match = VERSION_RE.search(managers[:128])
        if not version_match:
            raise ValueError("Unity version absent from serialized header")
        if len(metadata) < 8:
            raise ValueError("IL2CPP metadata header too short")
        magic, metadata_version = struct.unpack_from("<II", metadata)
        scene_paths = sorted(
            {match.decode("ascii") for match in SCENE_RE.findall(managers)}
        )
        strings = set(re.findall(rb"[\x20-\x7e]{4,160}", metadata))
        found = {
            name: sorted(
                {s.decode("ascii", "replace") for s in strings if s == name.encode()}
            )
            for name in DEPENDENCIES
        }
        return {
            "archive": str(archive),
            "sha256": sha256(archive),
            "zip_crc_ok": True,
            "entry_count": len(entries),
            "entries": entries,
            "unity_version": version_match.group().decode("ascii"),
            "il2cpp_metadata_magic": hex(magic),
            "il2cpp_metadata_version": metadata_version,
            "pe_machines": {
                name: pe_machine(zf.read(ROOT + name))
                for name in ("Stumble Guys.exe", "GameAssembly.dll", "UnityPlayer.dll")
            },
            "scenes": scene_paths,
            "dependency_strings": found,
            "app_info": zf.read(DATA + "app.info").decode("utf-8").strip(),
            "build_info": zf.read(DATA + "StreamingAssets/build_info")
            .decode("utf-8")
            .strip(),
        }


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = inventory(args.archive)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(
        f"{result['entry_count']} entries; Unity {result['unity_version']}; "
        f"{len(result['scenes'])} scenes; SHA256 {result['sha256']}"
    )


if __name__ == "__main__":
    main()
