"""Draft-release transport. Credentials stay with GitHub CLI, never in files."""
from pathlib import Path
import hashlib, json, os, plistlib, subprocess, sys, tarfile

root = Path(os.environ['NATIVE_WORK'])
repo = os.environ['GITHUB_REPOSITORY']
release_id = os.environ['RELEASE_ID']
assert release_id.isdecimal()
def gh(*args):
    return subprocess.check_output(['gh', *args])
release = json.loads(gh('api', f'repos/{repo}/releases/{release_id}'))
assert release['draft'], 'Only unpublished draft releases are used for inputs and outputs'
def download(name, target):
    asset, = [a for a in release['assets'] if a['name'] == name]
    with target.open('wb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
def upload(*paths):
    subprocess.run(['gh', 'release', 'upload', release['tag_name'], '--repo', repo,
                    *map(str, paths), '--clobber'], check=True)

mode = sys.argv[1]
if mode == 'receive':
    root.mkdir(parents=True, exist_ok=True)
    download('input.json', root / 'input.json')
    receipt = json.loads((root / 'input.json').read_text())
    assert receipt['build'] == 57 and receipt['mark'] == '20261207-mod120-decor57'
    archive = root / 'input.tar.gz'; download('input.tar.gz', archive)
    with archive.open('rb') as stream:
        assert hashlib.file_digest(stream, 'sha256').hexdigest() == receipt['sha256']
    assert archive.stat().st_size == receipt['bytes']
    with tarfile.open(archive) as tar:
        tar.extractall(root, filter='data')
    archive.unlink()
elif mode == 'send':
    proof = json.loads((root / 'formal-release/build-proof.json').read_text())
    assert proof['strictSignature'] and proof['build'] == '57'
    app = Path(proof['app'])
    rows = []
    # Unity Data is already on Windows. Return only new signed binaries and resources,
    # accompanied by an inventory for reconstructing the exact signed application.
    archive = root / 'signed-files.tar.gz'
    with tarfile.open(archive, 'w:gz', compresslevel=1) as tar:
        for path in sorted(app.rglob('*')):
            assert not path.is_symlink(), str(path)
            if not path.is_file(): continue
            relative = path.relative_to(app).as_posix()
            with path.open('rb') as stream:
                digest = hashlib.file_digest(stream, 'sha256').hexdigest()
            row = {'path': relative, 'size': path.stat().st_size,
                   'mode': path.stat().st_mode & 0o777, 'sha256': digest}
            rows.append(row)
            if relative.startswith('Data/'):
                source = root / 'UnityProject-custom' / relative
                with source.open('rb') as stream:
                    assert hashlib.file_digest(stream, 'sha256').hexdigest() == digest, relative
                row['local'] = relative
            else:
                tar.add(path, arcname=relative)
    inventory = root / 'signed-inventory.json'
    inventory.write_text(json.dumps(rows, separators=(',', ':')))
    upload(archive, inventory, root / 'formal-release/build-proof.json')
elif mode == 'logs':
    log = root / 'build.log'
    if log.exists(): upload(log)
else:
    raise ValueError(mode)
