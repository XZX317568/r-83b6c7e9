"""Read the original ResourceManager; match exported native sprites without guessing filenames.
Requires UnityPy==1.23.0. No source-game or sprite asset writes.
Usage: python Build-ResourceSpriteMap.py <game_Data> <project> <report.json>
"""
import collections
import json
from pathlib import Path
import re
import sys
import UnityPy

source, project, output = map(Path, sys.argv[1:])
index = collections.defaultdict(list)
for path in (project / "Assets").rglob("*.asset"):
    text = path.read_text(encoding="utf-8-sig", errors="replace")
    match = re.search(r"^--- !u!213 &(-?\d+)", text, re.M)
    if not match:
        continue
    name = re.search(r"^  m_Name: (.*)", text, re.M).group(1).strip('"')
    key = int(re.search(r"  m_RenderDataKey:\s*\n    [0-9a-f]{32}: (-?\d+)", text).group(1))
    guid = re.search(r"^guid: ([0-9a-f]{32})", Path(str(path) + ".meta").read_text(), re.M).group(1)
    index[name, key].append((path, guid, int(match.group(1)), text))

env = UnityPy.load(str(source / "globalgamemanagers"))
manager = next(obj for obj in env.objects if obj.type.name == "ResourceManager").read()
entries, errors, source_duplicates = [], [], []
seen = set()
for resource_path, ptr in manager.m_Container:
    if not ptr.m_PathID:
        continue
    obj = ptr.deref()
    if obj.type.name != "Sprite":
        continue
    data = obj.read_typetree()
    name, key = data["m_Name"], data["m_RenderDataKey"][1]
    candidates = index[name, key]
    if len(candidates) != 1:
        errors.append(f"{resource_path}/{name} render key {key}: {len(candidates)} candidates")
        continue
    path, guid, file_id, text = candidates[0]
    # Atlas repacking changes rect position and render-key GUID, but not the stable
    # sprite-local key, name, pixel density, pivot or border. Validate those too.
    for field in ("m_Pivot", "m_Border"):
        values = dict((k, float(v)) for k, v in re.findall(r"([xyzw]): ([^,}]+)", re.search(r"^  " + field + r": (.*)", text, re.M).group(1)))
        if any(abs(values[k] - v) > 1e-5 for k, v in data[field].items()):
            errors.append(f"{path}: {field} differs from source")
    ppu = float(re.search(r"^  m_PixelsToUnits: (.*)", text, re.M).group(1))
    if abs(ppu - data["m_PixelsToUnits"]) > 1e-5:
        errors.append(f"{path}: pixel density differs from source")
    identity = (resource_path, name)
    if identity in seen:
        source_duplicates.append(dict(resourcePath=resource_path, name=name, sourcePathId=ptr.m_PathID))
    seen.add(identity)
    entries.append(dict(resourcePath=resource_path, name=name, guid=guid, fileId=file_id,
                        assetPath=path.relative_to(project).as_posix(), sourcePathId=ptr.m_PathID, renderKey=key))
report = dict(source="Original Windows globalgamemanagers ResourceManager", entries=entries, errors=errors,
              sourceDuplicates=source_duplicates)
output.write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
print(f"Sprite mappings={len(entries)}; resource paths={len(set(e['resourcePath'] for e in entries))}; errors={len(errors)}")
if errors:
    print("\n".join(errors[:20]))
    sys.exit(1)
