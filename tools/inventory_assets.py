"""Count Unity serialized objects in the source ZIP without exporting assets."""

from __future__ import annotations

import argparse
import collections
import json
import zipfile
from pathlib import Path

import UnityPy


NAMED_TYPES = {
    "AnimationClip", "AnimatorController", "AudioClip", "GameObject", "Material",
    "Mesh", "Shader", "Sprite", "Texture2D",
}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = {"files": {}, "totals": collections.Counter(), "names": collections.defaultdict(set)}
    with zipfile.ZipFile(args.archive) as zf:
        paths = [
            name for name in zf.namelist()
            if name.startswith("depot_1677741/Stumble Guys_Data/")
            and (
                name.endswith(".assets")
                or name.endswith("globalgamemanagers")
                or Path(name).name.startswith("level") and Path(name).name[5:].isdigit()
            )
        ]
        for path in paths:
            try:
                env = UnityPy.load(zf.read(path))
                counts = collections.Counter(obj.type.name for obj in env.objects)
                result["totals"].update(counts)
                for obj in env.objects:
                    if obj.type.name in NAMED_TYPES:
                        try:
                            name = getattr(obj.read(), "m_Name", None)
                            if name:
                                result["names"][obj.type.name].add(str(name))
                        except Exception:
                            pass
                result["files"][path] = {"objects": sum(counts.values()), "types": counts}
                print(f"{Path(path).name}: {sum(counts.values())} objects")
            except Exception as exc:
                result["files"][path] = {"error": str(exc)}
                print(f"{Path(path).name}: ERROR {exc}")
    result["names"] = {name: sorted(values) for name, values in result["names"].items()}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print("TOTAL", sum(result["totals"].values()), "objects in", len(paths), "files")


if __name__ == "__main__":
    main()
