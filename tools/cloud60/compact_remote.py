"""Reduce signed app transfer using the existing formal57 signed inventory."""
from pathlib import Path
import hashlib
import json
import os
import subprocess
import tarfile
import tempfile
import ctypes as ct
import io
import shutil

assert os.environ.get('GITHUB_ACTIONS') == 'true'
repo = os.environ['GITHUB_REPOSITORY']
release_id = os.environ['INPUT_RELEASE']
base_release_id = os.environ['INPUT_BASE_RELEASE']
patch = os.environ['INPUT_PATCH']
build = '60'
mark = '20261211-mod121-seveneleven60'
assert release_id.isdecimal() and base_release_id.isdecimal() and patch.isalnum()
info = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{release_id}']))
assert info['draft']
baseline = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/{base_release_id}']))
assert baseline['draft']

def digest(stream):
    value = hashlib.sha256()
    for data in iter(lambda: stream.read(1 << 20), b''):
        value.update(data)
    return value.hexdigest()

def download(name, release=info, prefix=''):
    asset, = [a for a in release['assets'] if a['name'] == name]
    path = Path(prefix + name)
    with path.open('wb') as out:
        subprocess.run(['gh', 'api', '-H', 'Accept: application/octet-stream',
                        f'repos/{repo}/releases/assets/{asset["id"]}'], stdout=out, check=True)
    assert path.stat().st_size == asset['size']
    return path

asset_prefix = 'formal' + build + '-'
archive = download(asset_prefix + patch + '.tar.gz')
receipt = json.loads(download(asset_prefix + patch + '.tar.json').read_text())
with archive.open('rb') as stream:
    assert digest(stream) == receipt['sha256']
base = {r['path']: r for r in json.loads(download('formal57-signed-inventory.json', baseline).read_text())}
previous = json.loads(subprocess.check_output(['gh', 'api', f'repos/{repo}/releases/472084293']))
assert previous['draft']
base_folder = Path('formal57-base')
base_folder.mkdir()
for name, member_prefix in (('input.tar.gz', 'UnityProject-custom/Data/'), ('signed-files.tar.gz', '')):
    prior = download(name, previous, 'formal57-')
    with tarfile.open(prior) as saved:
        for member in saved:
            if not member.isfile() or not member.name.startswith(member_prefix):
                continue
            rel = ('Data/' + member.name[len(member_prefix):]) if member_prefix else member.name
            if rel not in base:
                continue
            dest = base_folder / rel
            assert dest.resolve().is_relative_to(base_folder.resolve())
            dest.parent.mkdir(parents=True, exist_ok=True)
            with saved.extractfile(member) as source, dest.open('wb') as out:
                shutil.copyfileobj(source, out)
lib = ct.CDLL('libzstd.so.1')
ptr, size = ct.c_void_p, ct.c_size_t
lib.ZSTD_createCCtx.restype = ptr
lib.ZSTD_compressBound.argtypes = [size]
lib.ZSTD_compressBound.restype = size
lib.ZSTD_CCtx_setParameter.argtypes = [ptr, ct.c_int, ct.c_int]
lib.ZSTD_CCtx_setParameter.restype = size
lib.ZSTD_CCtx_refPrefix.argtypes = [ptr, ptr, size]
lib.ZSTD_CCtx_refPrefix.restype = size
lib.ZSTD_compress2.argtypes = [ptr, ptr, size, ptr, size]
lib.ZSTD_compress2.restype = size
lib.ZSTD_freeCCtx.argtypes = [ptr]
lib.ZSTD_isError.argtypes = [size]
lib.ZSTD_isError.restype = ct.c_uint
lib.ZSTD_createDCtx.restype = ptr
lib.ZSTD_decompress_usingDict.argtypes = [ptr, ptr, size, ptr, size, ptr, size]
lib.ZSTD_decompress_usingDict.restype = size
lib.ZSTD_freeDCtx.argtypes = [ptr]

def encode(old, current):
    context = lib.ZSTD_createCCtx()
    output = ct.create_string_buffer(lib.ZSTD_compressBound(len(current)))
    try:
        for parameter, value in ((100, 3), (101, 29), (160, 1)):
            assert not lib.ZSTD_isError(lib.ZSTD_CCtx_setParameter(context, parameter, value))
        assert not lib.ZSTD_isError(lib.ZSTD_CCtx_refPrefix(context, old, len(old)))
        count = lib.ZSTD_compress2(context, output, len(output), current, len(current))
        assert not lib.ZSTD_isError(count)
        encoded = output[:count]
        decoder = lib.ZSTD_createDCtx()
        restored = ct.create_string_buffer(len(current))
        try:
            assert lib.ZSTD_decompress_usingDict(decoder, restored, len(current), encoded, len(encoded), old, len(old)) == len(current)
            assert restored.raw == current, 'Signed transfer delta does not reproduce source bytes'
        finally:
            lib.ZSTD_freeDCtx(decoder)
        return encoded
    finally:
        lib.ZSTD_freeCCtx(context)
delta = Path(asset_prefix + patch + '-delta-v2.tar.gz')
inventory = []
reused = 0
with tarfile.open(archive) as source, tarfile.open(delta, 'w:gz', compresslevel=1) as output:
    app_names = {m.name.split('/')[0] for m in source if '.app/' in m.name}
    app_name, = app_names
    proof = json.load(source.extractfile('build-proof.json'))
    assert str(proof['build']) == build and proof['mark'] == mark and proof['strictSignature']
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
                if old and member.size > 48 * 1024:
                    prior = (base_folder / rel).read_bytes()
                    assert len(prior) == old['size'] and hashlib.sha256(prior).hexdigest() == old['sha256']
                    encoded = encode(prior, staged.read())
                    del prior
                    if len(encoded) < member.size * .7:
                        row.update(patch='patch/' + rel + '.zst', baseSha256=old['sha256'], baseSize=old['size'])
                        packed = tarfile.TarInfo(row['patch'])
                        packed.size = len(encoded)
                        output.addfile(packed, io.BytesIO(encoded))
                    else:
                        staged.seek(0)
                        output.addfile(member, staged)
                else:
                    output.addfile(member, staged)
        inventory.append(row)
manifest = Path(asset_prefix + patch + '-manifest-v2.json')
manifest.write_text(json.dumps(dict(appName=app_name, files=inventory, proof=proof,
                                   fullArchive=receipt, reusedBytes=reused, nativeTransferRun=os.environ['GITHUB_RUN_ID']), indent=2))
with delta.open('rb') as stream:
    transfer = dict(bytes=delta.stat().st_size, sha256=digest(stream))
delta_receipt = Path(asset_prefix + patch + '-delta-v2.json')
delta_receipt.write_text(json.dumps(transfer))
for path in (delta, manifest, delta_receipt):
    subprocess.run(['gh', 'release', 'upload', info['tag_name'], str(path), '--repo', repo], check=True)
print('Signed entries:', len(inventory), 'Reused bytes:', reused, 'Transferred bytes:', delta.stat().st_size)
