"""Reduce signed app transfer using the existing formal57 signed inventory."""
from pathlib import Path
import hashlib
import json
import os
import subprocess
import tarfile
import tempfile

assert os.environ.get('GITHUB_ACTIONS') == 'true'
repo = os.environ['GITHUB_REPOSITORY']
release_id = os.environ['INPUT_RELEASE']
patch = os.environ['INPUT_PATCH']
assert release_id.isdecimal() and patch.isalnum()
info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{release_id}']))
assert info['draft']

def digest(stream):
    value = hashlib.sha256()
    for data in iter(lambda: stream.read(1 << 20), b''):
        value.update(data)
    return value.hexdigest()

def download(name):
    asset, = [a for a in info['assets'] if a['name'] == name]
    path = Path(name)
    with path.open('wb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
    assert path.stat().st_size == asset['size']
    return path

archive = download('formal58-' + patch + '.tar.gz')
receipt = json.loads(download('formal58-' + patch + '.tar.json').read_text())
with archive.open('rb') as stream:
    assert digest(stream) == receipt['sha256']
base = {r['path']: r for r in json.loads(download('formal57-signed-inventory.json').read_text())}
delta = Path('formal58-' + patch + '-delta.tar.gz')
inventory = []
reused = 0
with tarfile.open(archive) as source, tarfile.open(delta, 'w:gz', compresslevel=1) as output:
    app_names = {m.name.split('/')[0] for m in source if '.app/' in m.name}
    app_name, = app_names
    proof = json.load(source.extractfile('build-proof.json'))
    assert proof['build'] == '58' and proof['mark'] == '20261209-mod120-cloud58' and proof['strictSignature']
    for member in source:
        if not member.isfile():
            assert member.isdir(), 'Unexpected signed bundle link: ' + member.name
            continue
        if not member.name.startswith(app_name + '/'):
            continue
        rel = member.name[len(app_name) + 1:]
        with source.extractfile(member) as stream, tempfile.TemporaryFile() as staged:
            checksum = hashlib.sha256()
            for data in iter(lambda: stream.read(1 << 20), b''):
                checksum.update(data)
                staged.write(data)
            sha = checksum.hexdigest()
            row = dict(path=rel, size=member.size, mode=member.mode, sha256=sha)
            old = base.get(rel)
            if old and old['size'] == member.size and old['sha256'] == sha:
                row['base'] = rel
                reused += member.size
            else:
                staged.seek(0)
                output.addfile(member, staged)
        inventory.append(row)
manifest = Path('formal58-' + patch + '-manifest.json')
manifest.write_text(json.dumps(dict(appName=app_name, files=inventory, proof=proof,
                                   fullArchive=receipt, reusedBytes=reused), indent=2))
with delta.open('rb') as stream:
    transfer = dict(bytes=delta.stat().st_size, sha256=digest(stream))
delta_receipt = Path('formal58-' + patch + '-delta.json')
delta_receipt.write_text(json.dumps(transfer))
for path in (delta, manifest, delta_receipt):
    subprocess.run(['gh', 'release', 'upload', info['tag_name'], str(path), '--repo', repo], check=True)
print('Signed entries:', len(inventory), 'Reused bytes:', reused, 'Transferred bytes:', delta.stat().st_size)
