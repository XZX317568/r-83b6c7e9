"""GitHub CLI keeps credentials; source, logs and screenshots stay in a draft release."""
from pathlib import Path
import json, os, subprocess, sys, zipfile

repo=os.environ['GITHUB_REPOSITORY']
release=os.environ['INPUT_RELEASE'];assert release.isdecimal()
info=json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/releases/{release}']))
assert info['draft']
root=Path('candidate');root.mkdir(exist_ok=True)
if sys.argv[1]=='receive':
    for name in ['desktop-base.zip',os.environ['INPUT_REVISION']+'.zip']+([os.environ['INPUT_PATCH']+'.zip'] if os.environ.get('INPUT_PATCH') else []):
        assert Path(name).name==name
        asset,=[a for a in info['assets'] if a['name']==name]
        target=Path(name)
        with target.open('wb') as out:subprocess.run(['gh','api','-H','Accept: application/octet-stream',f'repos/{repo}/releases/assets/{asset["id"]}'],stdout=out,check=True)
        assert target.stat().st_size==asset['size']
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
    subprocess.run(['gh','release','upload',info['tag_name'],str(target),'--repo',repo],check=True)
