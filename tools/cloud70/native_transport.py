from pathlib import Path
import json, os, subprocess, sys, tarfile, zipfile

assert os.environ.get('GITHUB_ACTIONS') == 'true'
repo = os.environ['GITHUB_REPOSITORY']
rid = os.environ['INPUT_RELEASE']
base_rid = os.environ['BASE_RELEASE']
bundles_rid = os.environ['BUNDLES_RELEASE']
bundles_asset = os.environ['BUNDLES_ASSET']
assert rid.isdecimal() and base_rid.isdecimal() and bundles_rid.isdecimal()

info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{rid}'])); assert info['draft']
base_info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{base_rid}'])); assert base_info['draft']
bundles_info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{bundles_rid}'])); assert bundles_info['draft']
root = Path('candidate'); root.mkdir(exist_ok=True)


def dl(src_info, name, target):
    asset, = [a for a in src_info['assets'] if a['name'] == name]
    with target.open('wb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
    assert target.stat().st_size == asset['size']


if sys.argv[1] == 'receive':
    for src_info, name in (
        (base_info, 'native-base.zip'),
        (info, 'hot70.zip'),
        (info, 'aa-101rev5-ios.zip'),
        (info, 'native-tools70.zip'),
    ):
        target = Path('input.zip')
        dl(src_info, name, target)
        with zipfile.ZipFile(target) as z:
            for n in z.namelist():
                assert (root / n).resolve().is_relative_to(root.resolve())
            z.extractall(root)
        target.unlink()
    btar = Path('bundles.tar.gz')
    dl(bundles_info, bundles_asset, btar)
    bdir = root / 'bundles'; bdir.mkdir(exist_ok=True)
    with tarfile.open(btar) as tar:
        tar.extractall(bdir, filter='data')
    btar.unlink()
else:
    target = Path('native-logs-' + os.environ['GITHUB_RUN_ID'] + '.zip')
    with zipfile.ZipFile(target, 'w', zipfile.ZIP_DEFLATED) as z:
        for name in ('native.log', 'build-proof.json', 'native-error.txt'):
            if (root / name).is_file():
                z.write(root / name, name)
    subprocess.run(['gh', 'release', 'upload', info['tag_name'], str(target), '--repo', repo, '--clobber'], check=True)
    if (root / 'build-proof.json').exists():
        for path in root.glob('workshop70-*'):
            if path.is_file():
                subprocess.run(['gh', 'release', 'upload', info['tag_name'], str(path), '--repo', repo, '--clobber'], check=True)

