"""Rewrap an existing signed app from the build draft. Never publish the draft."""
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
assert release_id.isdecimal() and os.environ['INPUT_PATCH'] == 'p1'
expected_sha = ''
mark = '20261224-mod122-memory68'
ipa = Path('Probably-Stolen-formal68.ipa')
receipt = ipa.with_suffix('.ipa.json')


def draft():
    r = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{release_id}']))
    assert r['draft'] and r['tag_name'] == 'formal-68-input'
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


expected_sha = json.loads(download('formal68-p1.tar.json').read_text())['sha256']
assert assets['formal68-p1.tar.gz']['digest'] == 'sha256:' + expected_sha
archive = download('formal68-p1.tar.gz')
with zipfile.ZipFile(download('formal68-native-tools-r1.zip')) as tools:
    ids = json.loads(tools.read('ids.json'))
    assert len(ids) == len(set(ids)) == 122


def entry(name, mode, folder=False):
    z = zipfile.ZipInfo(name, (2026, 12, 24, 0, 0, 0))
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
app = 'ProbablyStolenCustom.app'
prefix = 'Payload/' + app + '/'
print('Packaging the signed app without changing its contents', flush=True)
with tarfile.open(archive, 'r|gz') as src, zipfile.ZipFile(ipa, 'x', zipfile.ZIP_DEFLATED) as out:
    out.writestr(entry('Payload/', 0o755, True), b'')
    for m in src:
        if m.name == 'build-proof.json':
            assert m.isfile() and proof is None
            proof = json.load(src.extractfile(m))
            continue
        path = PurePosixPath(m.name)
        assert path.parts[0] == app and '..' not in path.parts and '\\' not in m.name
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
assert proof['mods'] == len(ids) and proof['mode'] == 'formal-release'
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
    assert info['CFBundleIdentifier'] == 'com.qqg.probablystolen.custom'
    assert info['MinimumOSVersion'] == '15.0' and info['UIDeviceFamily'] == [1, 2]
    assert info['UIFileSharingEnabled'] and info['LSSupportsOpeningDocumentsInPlace']
    assert info['UIApplicationSceneManifest']['UISceneConfigurations']['UIWindowSceneSessionRoleApplication'][0].get('UISceneClassName') == 'UIWindowScene'
    assert files[prefix + 'Frameworks/UnityFramework.framework/UnityFramework'][0] < 160 * 1024 * 1024
    for binary in (info['CFBundleExecutable'], 'Frameworks/UnityFramework.framework/UnityFramework'):
        assert files[prefix + binary][1] & 0o111
    assert prefix + '_CodeSignature/CodeResources' in files
    meta = z.read(prefix + 'Data/Managed/Metadata/global-metadata.dat')
    for text in [*ids, mark, 'PortMemoryGuard', 'DownscaleLarge', 'DownscaleIfNeeded', 'VERSION 101-Rev5', '1.0.1.5', 'PortTitleMenuLayout', 'PortMenuSkin',
                 'SteamSaveSync', 'PortCloudSync', 'saves_steam_import', 'saves_cloud', 'saves_backups']:
        assert text.encode() in meta
    for text in ('WorkshopPlay', 'QuickReplace', 'SteamAccountButton', 'ascetic_home_storage',
                 'metal_wine_bottles', 'quick_replace', 'Footer65Probe', 'Menu64Probe'):
        assert text.encode() not in meta
    assert sum(n.startswith(prefix + 'Data/Raw/ArchiveMods/GothicDecor/') for n in files) == 169

with ipa.open('rb') as f:
    sha = digest(f)
report = dict(build='68', mark=mark, ipa=ipa.name, size=ipa.stat().st_size, sha256=sha,
              sourceSha256=expected_sha, filesVerified=len(files), mods=len(ids),
              strictSignature=proof['strictSignature'], deviceTested=proof['deviceTested'],
              bundle=info['CFBundleIdentifier'], run=os.environ['GITHUB_RUN_ID'])
receipt.write_text(json.dumps(report, indent=2))
current = draft()
assert not any(a['name'] in (ipa.name, receipt.name) for a in current['assets'])
subprocess.run(['gh', 'release', 'upload', current['tag_name'], str(ipa), str(receipt), '--repo', repo], check=True)
uploaded = {a['name']: a for a in draft()['assets']}[ipa.name]
assert uploaded['size'] == report['size'] and uploaded['digest'] == 'sha256:' + sha
print('Verified signed IPA in unpublished draft:', len(files), 'files,', report['size'], 'bytes')
