"""Rewrap an existing signed QA68 app from the unpublished draft release."""
from pathlib import Path, PurePosixPath
import hashlib
import json
import os
import plistlib
import stat
import subprocess
import tarfile
import zipfile

repo = os.environ['GITHUB_REPOSITORY']
release_id = os.environ['INPUT_RELEASE']
patch = os.environ['INPUT_PATCH']
assert release_id.isdecimal() and patch == 'p1-qa68'
mark = '20261227-mod127-underground-materials-qa68'
bundle_id = 'com.qqg.probablystolen.workshop68.qa'
product_name = 'Probably Stolen QA68'
ipa = Path('Probably-Stolen-QA68-underground-materials127.ipa')
receipt = ipa.with_suffix('.ipa.json')


def draft():
    r = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{release_id}']))
    assert r['draft'] and r['tag_name'] == 'qa127-underground-materials-input'
    return r


def digest(stream, output=None):
    sha = hashlib.sha256()
    for block in iter(lambda: stream.read(1 << 20), b''):
        sha.update(block)
        if output is not None:
            output.write(block)
    return sha.hexdigest()


release = draft()
assets = {a['name']: a for a in release['assets']}
assert ipa.name not in assets and receipt.name not in assets


def download(name):
    asset = assets[name]
    path = Path(name)
    with path.open('xb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
    assert path.stat().st_size == asset['size']
    with path.open('rb') as stream:
        assert asset['digest'] == 'sha256:' + digest(stream)
    return path


tar_name = f'qa68-{patch}.tar.gz'
tar_receipt = f'qa68-{patch}.tar.json'
expected_sha = json.loads(download(tar_receipt).read_text())['sha256']
assert assets[tar_name]['digest'] == 'sha256:' + expected_sha
archive = download(tar_name)
with zipfile.ZipFile(download('qa68-native-tools-r1.zip')) as tools:
    ids = json.loads(tools.read('ids.json'))
    assert len(ids) == len(set(ids)) == 127


def entry(name, mode, folder=False):
    z = zipfile.ZipInfo(name, (2026, 12, 27, 0, 0, 0))
    z.create_system = 3
    z.external_attr = ((stat.S_IFDIR if folder else stat.S_IFREG) | mode) << 16
    if folder:
        z.external_attr |= 0x10
    else:
        z.compress_type = zipfile.ZIP_DEFLATED
    return z


files = {}
dirs = {'Payload/'}
proof = None
app = None
prefix = None
print('Packaging the signed QA68 app without changing its contents', flush=True)
with tarfile.open(archive, 'r|gz') as src, zipfile.ZipFile(ipa, 'x', zipfile.ZIP_DEFLATED) as out:
    out.writestr(entry('Payload/', 0o755, True), b'')
    for m in src:
        if m.name == 'build-proof.json':
            assert m.isfile() and proof is None
            proof = json.load(src.extractfile(m))
            continue
        path = PurePosixPath(m.name)
        assert '..' not in path.parts and '\\' not in m.name
        if app is None:
            app = path.parts[0]
            assert app.endswith('.app'), app
            prefix = 'Payload/' + app + '/'
        assert path.parts[0] == app
        assert m.isfile() or m.isdir()
        dirs_to_add = list(reversed(path.parents)) + ([path] if m.isdir() else [])
        for parent in dirs_to_add:
            if not parent.parts:
                continue
            d = 'Payload/' + parent.as_posix() + '/'
            if d not in dirs:
                dirs.add(d)
                out.writestr(entry(d, 0o755, True), b'')
        if m.isdir():
            continue
        name = 'Payload/' + path.as_posix()
        assert name not in files and name.startswith(prefix)
        with src.extractfile(m) as source, out.open(entry(name, m.mode), 'w') as dest:
            files[name] = (m.size, m.mode, digest(source, dest))

assert proof['build'] == '68' and proof['strictSignature'] and proof['mark'] == mark
assert proof['mods'] == len(ids) == 127 and proof['mode'] == 'qa68-acceptance'
print('Reading every file back and checking content, CRC and permissions', flush=True)
with zipfile.ZipFile(ipa) as z:
    assert len(z.namelist()) == len(files) + len(dirs) and set(z.namelist()) == set(files) | dirs
    for name, (size, mode, sha) in files.items():
        item = z.getinfo(name)
        assert item.file_size == size and item.create_system == 3
        assert item.external_attr >> 16 == stat.S_IFREG | mode
        with z.open(item) as f:
            assert digest(f) == sha
    info = plistlib.loads(z.read(prefix + 'Info.plist'))
    assert info['CFBundleVersion'] == '68' and info['PortNativeBuildMark'] == mark
    assert info['CFBundleIdentifier'] == bundle_id
    assert info['CFBundleDisplayName'] == product_name
    assert info['MinimumOSVersion'] == '15.0' and info['UIDeviceFamily'] == [1, 2]
    assert info['UIFileSharingEnabled'] and info['LSSupportsOpeningDocumentsInPlace']
    assert info['UIApplicationSceneManifest']['UISceneConfigurations']['UIWindowSceneSessionRoleApplication'][0].get('UISceneClassName') == 'UIWindowScene'
    assert files[prefix + 'Frameworks/UnityFramework.framework/UnityFramework'][0] < 192 * 1024 * 1024
    for binary in (info['CFBundleExecutable'], 'Frameworks/UnityFramework.framework/UnityFramework'):
        assert files[prefix + binary][1] & 0o111
    assert prefix + '_CodeSignature/CodeResources' in files
    meta = z.read(prefix + 'Data/Managed/Metadata/global-metadata.dat')
    for text in [*ids, mark, '2026-11-23', 'PortMemoryGuard', 'DownscaleLarge', 'DownscaleIfNeeded',
                 'WingHeartAtlasPixels', 'RequiresCpuPixels', 'Factory48Assets',
                 'piggy_skincare', 'chiikawa.strawberry_shop', 'squidward_counter', 'upper_levels',
                 'RequiredFilesPiggy', 'RequiredFiles68', 'VERSION 101-Rev5', '1.0.1.5']:
        assert text.encode() in meta, text
    for text in ('WorkshopPlay', 'QuickReplace', 'SteamAccountButton', 'ascetic_home_storage',
                 'metal_wine_bottles', 'quick_replace', 'Footer65Probe', 'Menu64Probe',
                 'Piggy126Probe', 'Chiikawa68Probe', 'Gameplay68Probe'):
        assert text.encode() not in meta, text
    assert sum(n.startswith(prefix + 'Data/Raw/ArchiveMods/GothicDecor/') for n in files) == 169
    for forbidden_dir in ('ChiikawaShop', 'SquidwardCounter', 'UpperLevels', 'PiggySkincare',
                          '3843615476', '3838907328', '3838944803', '3831445822'):
        assert not any(n.startswith(prefix + f'Data/Raw/ArchiveMods/{forbidden_dir}/') for n in files), forbidden_dir

with ipa.open('rb') as f:
    sha = digest(f)
report = dict(build='68', mark=mark, ipa=ipa.name, size=ipa.stat().st_size, sha256=sha,
              sourceSha256=expected_sha, filesVerified=len(files), mods=len(ids),
              strictSignature=proof['strictSignature'], deviceTested=proof['deviceTested'],
              bundle=info['CFBundleIdentifier'], productName=info['CFBundleDisplayName'],
              appDir=app, qa=True, run=os.environ['GITHUB_RUN_ID'])
receipt.write_text(json.dumps(report, indent=2))
current = draft()
assert not any(a['name'] in (ipa.name, receipt.name) for a in current['assets'])
subprocess.run(['gh', 'release', 'upload', current['tag_name'], str(ipa), str(receipt), '--repo', repo], check=True)
uploaded = {a['name']: a for a in draft()['assets']}[ipa.name]
assert uploaded['size'] == report['size'] and uploaded['digest'] == 'sha256:' + sha
print('Verified signed QA68 IPA in unpublished draft:', len(files), 'files,', report['size'], 'bytes', flush=True)