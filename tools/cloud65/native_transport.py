from pathlib import Path
import json, os, subprocess, sys, zipfile
assert os.environ.get('GITHUB_ACTIONS')=='true'
repo=os.environ['GITHUB_REPOSITORY'];rid=os.environ['INPUT_RELEASE'];run=os.environ['VERIFIED_RUN']
assert rid.isdecimal() and run.isdecimal()
info=json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/releases/{rid}']));assert info['draft']
root=Path('candidate');root.mkdir(exist_ok=True)
if sys.argv[1]=='receive':
    check=json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/actions/runs/{run}']))
    assert check['conclusion']=='success' and check['path']=='.github/workflows/cloud65.yml'
    for name in ('native-base.zip','results-'+run+'.zip',os.environ['NATIVE_TOOLS']):
        asset,=[a for a in info['assets'] if a['name']==name]
        target=Path('input.zip')
        with target.open('wb') as out:subprocess.run(['gh','api','-H','Accept: application/octet-stream',f'repos/{repo}/releases/assets/{asset["id"]}'],stdout=out,check=True)
        assert target.stat().st_size==asset['size']
        with zipfile.ZipFile(target) as z:
            for n in z.namelist():assert (root/n).resolve().is_relative_to(root.resolve())
            z.extractall(root)
        target.unlink()
else:
    target=Path('native-logs-'+os.environ['GITHUB_RUN_ID']+'.zip')
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED) as z:
        for name in ('native.log','build-proof.json','native-error.txt'):
            if (root/name).is_file():z.write(root/name,name)
    subprocess.run(['gh','release','upload',info['tag_name'],str(target),'--repo',repo],check=True)
    if (root/'build-proof.json').exists():
        for path in root.glob('workshop65-*'):
            if path.is_file():subprocess.run(['gh','release','upload',info['tag_name'],str(path),'--repo',repo],check=True)
