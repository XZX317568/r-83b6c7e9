"""GitHub CLI keeps credentials; source, logs and screenshots stay in a draft release."""
from pathlib import Path
import json, os, subprocess, sys, zipfile, tarfile, hashlib
sys.stdout.reconfigure(encoding='utf-8')

repo=os.environ['GITHUB_REPOSITORY']
release=os.environ['INPUT_RELEASE'];assert release.isdecimal()
info=json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/releases/{release}']))
assert info['draft']
base_release=os.environ['INPUT_BASE_RELEASE'];assert base_release.isdecimal()
base_info=json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/releases/{base_release}']))
assert base_info['draft']
root=Path('candidate');root.mkdir(exist_ok=True)
def digest(stream):
    value=hashlib.sha256()
    for block in iter(lambda:stream.read(1<<20),b''):value.update(block)
    return value.hexdigest()
def upload(target):
    subprocess.run(['gh','release','upload',info['tag_name'],str(target),'--repo',repo],check=True)
def download(name,target,source=info):
    asset,=[a for a in source['assets'] if a['name']==name]
    with target.open('wb') as out:subprocess.run(['gh','api','-H','Accept: application/octet-stream',f'repos/{repo}/releases/assets/{asset["id"]}'],stdout=out,check=True)
    assert target.stat().st_size==asset['size']
suffix=os.environ.get('INPUT_PATCH') or os.environ['INPUT_REVISION']
if sys.argv[1]=='inspect':
    job=os.environ.get('INPUT_JOB_LOG')
    if job:
        assert job.isdecimal()
        text=subprocess.check_output(['gh','api','--allow-escape-sequences',f'repos/{repo}/actions/jobs/{job}/logs']).decode('utf8')
        lines=text.splitlines()
        selected=[line for line in lines if any(term in line for term in ('Traceback','Error:','Error]','Error(','File "','upload failed','gh release','transport.py','No space','Validation Failed','422','413'))]
        print('\n'.join(selected[-60:]),flush=True)
    else:
        target=Path(os.environ['INPUT_REVISION']+'.zip');assert target.name==str(target)
        download(target.name,target,base_info)
        with zipfile.ZipFile(target) as z:
            for name in z.namelist():
                if name.endswith(('failure.txt','signed-out-state.txt','display.txt','passed.txt')):
                    print(name,z.read(name).decode('utf-8-sig')[:3000],flush=True)
elif sys.argv[1] in ('receive','source'):
    names=(['desktop-base.zip'] if sys.argv[1]=='receive' else [])+[os.environ['INPUT_REVISION']+'.zip']+([os.environ['INPUT_PATCH']+'.zip'] if os.environ.get('INPUT_PATCH') else [])
    for name in names:
        assert Path(name).name==name
        target=Path(name)
        source=base_info if name=='desktop-base.zip' or name==os.environ['INPUT_REVISION']+'.zip' else info
        download(name,target,source)
        with zipfile.ZipFile(target) as z:
            for n in z.namelist():assert (root/n).resolve().is_relative_to(root.resolve())
            z.extractall(root)
        target.unlink()
elif sys.argv[1]=='results':
    target=Path('results-'+os.environ['GITHUB_RUN_ID']+'.zip')
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED) as z:
        for scope in ('tests/evidence','tests/compiled'):
            for p in (root/scope).rglob('*'):
                if p.is_file() and p.suffix not in ('.dll','.pdb','.rsp'):z.write(p,p.relative_to(root))
    upload(target)
elif sys.argv[1]=='export':
    export=root/'Project/build/ios/UnityProject-custom'
    assert (export/'Unity-iPhone.xcodeproj/project.pbxproj').is_file()
    target=Path('export-'+suffix+'.tar.gz')
    with tarfile.open(target,'w:gz',compresslevel=1) as tar:
        tar.add(export,arcname='UnityProject-custom')
        tar.add(root/'tests/native_build.py',arcname='native_build.py')
    receipt=target.with_suffix('.json')
    with target.open('rb') as f:checksum=digest(f)
    receipt.write_text(json.dumps({'bytes':target.stat().st_size,'sha256':checksum,'revision':suffix}))
    upload(target);upload(receipt)
elif sys.argv[1]=='native-input':
    target=Path('export-'+suffix+'.tar.gz');receipt=target.with_suffix('.json')
    download(target.name,target);download(receipt.name,receipt)
    value=json.loads(receipt.read_text())
    with target.open('rb') as f:assert digest(f)==value['sha256']
    with tarfile.open(target) as tar:tar.extractall(root,filter='data')
elif sys.argv[1]=='native-build':
    with (root/'build.log').open('ab') as log:subprocess.run(['python3',str(root/'native-tools/native_build.py')],stdout=log,stderr=log,check=True)
    proof=json.loads((root/'formal-release/build-proof.json').read_text());assert proof['strictSignature']
    app=Path(proof['app']);target=Path('formal59-'+suffix+'.tar.gz')
    with tarfile.open(target,'w:gz',compresslevel=1) as tar:tar.add(app,arcname=app.name);tar.add(root/'formal-release/build-proof.json',arcname='build-proof.json')
    receipt=target.with_suffix('.json')
    with target.open('rb') as f:checksum=digest(f)
    receipt.write_text(json.dumps({'bytes':target.stat().st_size,'sha256':checksum,'revision':suffix}))
    upload(target);upload(receipt)
elif sys.argv[1]=='native-finish':
    name=os.environ['INPUT_NATIVE_TOOLS'];assert Path(name).name==name
    target=Path(name);download(name,target)
    tools=root/'native-tools';tools.mkdir()
    with zipfile.ZipFile(target) as z:
        for name in z.namelist():assert (tools/name).resolve().is_relative_to(tools.resolve())
        z.extractall(tools)
    with (root/'build.log').open('wb') as log:subprocess.run(['python3',str(tools/'finish_native.py')],stdout=log,stderr=log,check=True)
elif sys.argv[1] in ('export-logs','native-logs'):
    target=Path(sys.argv[1]+'-'+os.environ['GITHUB_RUN_ID']+'.zip')
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED) as z:
        logs=list((root/'Project/Logs').rglob('*')) if sys.argv[1]=='export-logs' else [root/'build.log',root/'formal-release/build-proof.json',root/'native-export-proof.json']
        for path in logs:
            if path.is_file():z.write(path,path.relative_to(root))
    upload(target)
