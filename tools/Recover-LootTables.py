"""Restore only missing loot fields from original serialized data, never invent weights.
Requires UnityPy 1.23.0 and TypeTreeGeneratorAPI 0.0.10. Original game is read-only.
Usage: python Recover-LootTables.py <game_Data> <project> <report.json> [--apply]
"""
import json
from pathlib import Path
import re
import sys
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from UnityPy.helpers.Tpk import get_typetree_node
from UnityPy.enums import ClassIDType

source, project, report_path = map(Path, sys.argv[1:4])
apply = '--apply' in sys.argv[4:]
generator = TypeTreeGenerator('2021.3.45f2')
generator.load_local_dll_folder(str(source / 'Managed'))
classes = {'LootTable': 'table', 'TableGroup': 'tableGroup'}
scripts = {name: re.search(r'^guid: (\w+)', (project / f'Assets/Scripts/Assembly-CSharp/{name}.cs.meta').read_text(), re.M).group(1) for name in classes}
targets = {}
for path in (project / 'Assets').rglob('*.asset'):
    text = path.read_text(encoding='utf-8-sig', errors='replace')
    for cls, guid in scripts.items():
        if re.search(r'm_Script: \{fileID: 11500000, guid: ' + guid, text):
            name = re.search(r'^  m_Name: (.*)$', text, re.M).group(1)
            key = cls, name
            if key in targets:
                raise ValueError(f'Ambiguous target: {key}')
            targets[key] = (path, text, re.search(r'^guid: (\w+)', Path(str(path) + '.meta').read_text(), re.M).group(1))

def tree(obj, script):
    node = generator.get_nodes_up(script.m_AssemblyName, '.'.join(filter(None, (script.m_Namespace, script.m_ClassName))))
    # Generator's generic support supplies business fields; Unity's own base tree
    # supplies the exact aligned MonoBehaviour header for this serialized version.
    base = get_typetree_node(ClassIDType.MonoBehaviour, obj.version)
    node.m_Children = list(base.m_Children) + [n for n in node.m_Children if n.m_Name not in {b.m_Name for b in base.m_Children}]
    return obj.read_typetree(nodes=node)  # strict: must consume the complete object

records, sprite_audit = [], []
for filename in ('sharedassets0.assets', 'sharedassets1.assets', 'resources.assets', 'level0', 'level1'):
    env = UnityPy.load(str(source / filename))
    for obj in list(env.objects):
        if obj.type.name != 'MonoBehaviour':
            continue
        raw = obj.read(check_read=False)
        if not raw.m_Script.m_PathID:
            continue
        script = raw.m_Script.deref().read()
        cls = script.m_ClassName
        if cls in ('SpriteDict', 'DialogBubbleList'):
            data = tree(obj, script)
            seen, invalid, duplicates = set(), [], []
            for field, entries in data.items():
                if not isinstance(entries, list):
                    continue
                for i, entry in enumerate(entries):
                    if not isinstance(entry, dict) or 'sprite' not in entry:
                        continue
                    if not entry['key'] or not entry['sprite']['m_PathID']:
                        invalid.append(dict(field=field, index=i, entry=entry))
                    elif entry['key'] in seen:
                        duplicates.append(dict(field=field, index=i, entry=entry))
                    else:
                        seen.add(entry['key'])
            sprite_audit.append(dict(source=filename, pathId=obj.path_id, type=cls, invalid=invalid, duplicates=duplicates))
        if cls not in classes:
            continue
        data = tree(obj, script)
        key = cls, data['m_Name']
        if key not in targets:
            raise ValueError(f'Missing target for original {key}')
        path, text, guid = targets[key]
        field = classes[cls]
        original = data[field]

        def references(value):
            if isinstance(value, dict):
                if set(value) == {'m_FileID', 'm_PathID'}:
                    if value['m_PathID'] == 0:
                        return dict(fileID=0)
                    from UnityPy.classes import PPtr
                    ref = PPtr(m_FileID=value['m_FileID'], m_PathID=value['m_PathID'], assetsfile=obj.assets_file).deref()
                    target = ref.read(check_read=False)
                    target_type = target.m_Script.deref().read().m_ClassName
                    _, _, target_guid = targets[target_type, target.m_Name]
                    return dict(fileID=11400000, guid=target_guid, type=2)
                return {k: references(v) for k, v in value.items()}
            if isinstance(value, list):
                return [references(v) for v in value]
            return value

        restored = references(original)
        records.append(dict(source=filename, pathId=obj.path_id, type=cls, name=data['m_Name'], field=field,
                            assetPath=path.relative_to(project).as_posix(), guid=guid, data=restored))

def scalar(value):
    return json.dumps(value, ensure_ascii=False, allow_nan=False)

def yaml(value, indent):
    lines = []
    for key, val in value.items():
        prefix = ' ' * indent + key + ':'
        if isinstance(val, dict) and val and 'fileID' not in val:
            lines += [prefix] + yaml(val, indent + 2)
        elif isinstance(val, list) and val:
            lines.append(prefix)
            for item in val:
                if isinstance(item, dict):
                    inner = yaml(item, indent + 2)
                    lines.append(' ' * indent + '- ' + inner[0].lstrip())
                    lines += inner[1:]
                else:
                    lines.append(' ' * indent + '- ' + scalar(item))
        else:
            lines.append(prefix + ' ' + scalar(val))
    return lines

changes = []
if len(records) != len(targets) or len({r['assetPath'] for r in records}) != len(records):
    raise ValueError('Original/exported loot asset inventory differs or contains duplicates')
for record in records:
    path, text, _ = targets[record['type'], record['name']]
    extra = '\n'.join(yaml({record['field']: record['data']}, 2)) + '\n'
    if re.search(r'^  ' + record['field'] + ':', text, re.M):
        if not text.endswith(extra):
            raise ValueError(f'Refuse to overwrite existing loot data: {path}')
    else:
        changes.append((path, text.rstrip() + '\n' + extra))

report = dict(source='Original Windows serialized assets + original DLL metadata', applied=apply,
              assets=records, originalSpriteWarnings=sprite_audit,
              assetCount=len(records), itemCount=sum(len(r['data']['m_ProbabilityItems']) for r in records), errors=[])
report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
if apply:
    for path, content in changes:
        path.write_text(content, encoding='utf-8')
print(f'Loot assets={len(records)}; entries={report["itemCount"]}; changes={len(changes)}; applied={apply}')
