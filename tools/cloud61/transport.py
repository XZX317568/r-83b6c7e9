"""GitHub CLI keeps credentials; source, logs and exports stay in a draft release."""
from pathlib import Path
import json, os, subprocess, sys, zipfile, tarfile, hashlib
sys.stdout.reconfigure(encoding='utf-8')

repo = os.environ['GITHUB_REPOSITORY']
release = os.environ['INPUT_RELEASE']; assert release.isdecimal()
info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{release}']))
assert info['draft']
base_release = os.environ['INPUT_BASE_RELEASE']; assert base_release.isdecimal()
base_info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{base_release}']))
assert base_info['draft']
root = Path('candidate'); root.mkdir(exist_ok=True)


def digest(stream):
    value = hashlib.sha256()
    for block in iter(lambda: stream.read(1 << 20), b''):
        value.update(block)
    return value.hexdigest()


def upload(target):
    subprocess.run(['gh', 'release', 'upload', info['tag_name'], str(target), '--repo', repo, '--clobber'], check=True)


def download(name, target, source=info):
    asset, = [a for a in source['assets'] if a['name'] == name]
    with target.open('wb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
    assert target.stat().st_size == asset['size']


suffix = os.environ.get('INPUT_PATCH') or os.environ['INPUT_REVISION']

if sys.argv[1] in ('receive', 'source'):
    names = (['desktop-base.zip'] if sys.argv[1] == 'receive' else []) + [os.environ['INPUT_REVISION'] + '.zip'] + (
        [os.environ['INPUT_PATCH'] + '.zip'] if os.environ.get('INPUT_PATCH') else []
    )
    for name in names:
        assert Path(name).name == name
        target = Path(name)
        source = base_info if name in ('desktop-base.zip', os.environ['INPUT_REVISION'] + '.zip') else info
        download(name, target, source)
        with zipfile.ZipFile(target) as z:
            for n in z.namelist():
                assert (root / n).resolve().is_relative_to(root.resolve())
            z.extractall(root)
        target.unlink()
    deleted_file = root / 'deleted.json'
    if deleted_file.is_file():
        removed = 0
        for rel in json.loads(deleted_file.read_text(encoding='utf-8')):
            p = (root / rel).resolve()
            assert p.is_relative_to(root.resolve())
            if p.is_file():
                p.unlink()
                removed += 1
        deleted_file.unlink()
        print(f'Removed {removed} obsolete files from deleted.json', flush=True)
elif sys.argv[1] == 'export':
    export = root / 'Project/build/ios/UnityProject-custom'
    assert (export / 'Unity-iPhone.xcodeproj/project.pbxproj').is_file()
    target = Path('export-' + suffix + '.tar.gz')
    with tarfile.open(target, 'w:gz', compresslevel=1) as tar:
        tar.add(export, arcname='UnityProject-custom')
        tar.add(root / 'tests/native_build.py', arcname='native_build.py')
    receipt = target.with_suffix('.json')
    with target.open('rb') as f:
        checksum = digest(f)
    receipt.write_text(json.dumps({'bytes': target.stat().st_size, 'sha256': checksum, 'revision': suffix}))
    upload(target); upload(receipt)
    # Also upload updated beta 100066 vanilla 101-Rev5 AssetBundles if built
    bundles = root / 'Project/build/hybrid-bundles'
    if (bundles / 'port_scenes').is_file() and (bundles / 'port_resources').is_file():
        bt = Path('beta66-bundles-' + suffix + '.tar.gz')
        with tarfile.open(bt, 'w:gz', compresslevel=1) as tar:
            tar.add(bundles / 'port_scenes', arcname='port_scenes')
            tar.add(bundles / 'port_resources', arcname='port_resources')
            if (bundles / 'bundle-files.txt').is_file():
                tar.add(bundles / 'bundle-files.txt', arcname='bundle-files.txt')
        breceipt = bt.with_suffix('.json')
        with bt.open('rb') as f:
            bsha = digest(f)
        breceipt.write_text(json.dumps({'bytes': bt.stat().st_size, 'sha256': bsha, 'revision': suffix}))
        upload(bt); upload(breceipt)
        print('Uploaded beta66 bundles:', bt.stat().st_size, flush=True)
elif sys.argv[1] == 'native-input':
    target = Path('export-' + suffix + '.tar.gz'); receipt = target.with_suffix('.json')
    download(target.name, target); download(receipt.name, receipt)
    value = json.loads(receipt.read_text())
    with target.open('rb') as f:
        assert digest(f) == value['sha256']
    with tarfile.open(target) as tar:
        tar.extractall(root, filter='data')
elif sys.argv[1] == 'native-finish':
    name = os.environ['INPUT_NATIVE_TOOLS']; assert Path(name).name == name
    target = Path(name); download(name, target)
    tools = root / 'native-tools'; tools.mkdir()
    with zipfile.ZipFile(target) as z:
        for n in z.namelist():
            assert (tools / n).resolve().is_relative_to(tools.resolve())
        z.extractall(tools)
    with (root / 'build.log').open('wb') as log:
        subprocess.run(['python3', str(tools / 'finish_native.py')], stdout=log, stderr=log, check=True)
elif sys.argv[1] == 'native-build':
    with (root / 'build.log').open('ab') as log:
        subprocess.run(['python3', str(root / 'native-tools/native_build.py')], stdout=log, stderr=log, check=True)
    proof = json.loads((root / 'formal-release/build-proof.json').read_text()); assert proof['strictSignature']
    app = Path(proof['app']); target = Path('formal61-' + suffix + '.tar.gz')
    with tarfile.open(target, 'w:gz', compresslevel=1) as tar:
        tar.add(app, arcname=app.name)
        tar.add(root / 'formal-release/build-proof.json', arcname='build-proof.json')
    receipt = target.with_suffix('.json')
    with target.open('rb') as f:
        checksum = digest(f)
    receipt.write_text(json.dumps({'bytes': target.stat().st_size, 'sha256': checksum, 'revision': suffix}))
    upload(target); upload(receipt)
elif sys.argv[1] in ('export-logs', 'native-logs'):
    target = Path(sys.argv[1] + '-' + os.environ['GITHUB_RUN_ID'] + '.zip')
    with zipfile.ZipFile(target, 'w', zipfile.ZIP_DEFLATED) as z:
        logs = list((root / 'Project/Logs').rglob('*')) if sys.argv[1] == 'export-logs' else [
            root / 'build.log', root / 'formal-release/build-proof.json', root / 'native-export-proof.json'
        ]
        for path in logs:
            if path.is_file():
                z.write(path, path.relative_to(root))
    upload(target)
