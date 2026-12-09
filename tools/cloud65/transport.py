"""Keep proprietary inputs and test outputs in an unpublished draft release."""
from pathlib import Path
import json, os, shutil, subprocess, sys, zipfile
assert os.environ.get('GITHUB_ACTIONS')=='true'
repo=os.environ['GITHUB_REPOSITORY'];release=os.environ['INPUT_RELEASE']
assert release.isdecimal()
def api(endpoint):return json.loads(subprocess.check_output(['gh','api',f'repos/{repo}/'+endpoint]))
info=api('releases/'+release);assert info['draft']
root=Path('candidate');root.mkdir(exist_ok=True)
def receive(info,name,dest):
    assert info['draft']
    asset,=[a for a in info['assets'] if a['name']==name]
    target=Path('input.zip')
    with target.open('wb') as out:subprocess.run(['gh','api','-H','Accept: application/octet-stream',f'repos/{repo}/releases/assets/{asset["id"]}'],stdout=out,check=True)
    assert target.stat().st_size==asset['size']
    with zipfile.ZipFile(target) as z:
        for name in z.namelist():assert (dest/name).resolve().is_relative_to(dest.resolve())
        z.extractall(dest)
    target.unlink()
if sys.argv[1]=='receive':
    cached=Path('shared-base');cached.mkdir()
    receive(api('releases/475205286'),'desktop-base.zip',cached)
    receive(info,'base.zip',root)
    receive(info,os.environ['INPUT_REVISION']+'.zip',root)
    host=root/'work/hybridclr-beta-integration/test/folder-player'
    for rel in json.loads((root/'host-reuse.json').read_text()):
        target=host/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(cached/'base-player'/rel,target)
    for name in ('NetCoreRuntime','DotNetSdkRoslyn'):
        shutil.copytree(cached/'tools'/name,root/'work/Unity2021/Editor/Data'/name)
    cecil=root/'work/tools/pkgs/com.unity.burst-1.6.6/package/Unity.Burst.CodeGen/Unity.Burst.Cecil.dll'
    cecil.parent.mkdir(parents=True);shutil.copyfile(cached/'tools/Unity.Burst.Cecil.dll',cecil)
    # The logic fixture uses the runner's supported .NET 8 SDK.
    script=root/'work/workshop-online100065/test.ps1'
    script.write_text(script.read_text().replace("$net = Join-Path $root 'work/tools/dotnet'", "$net = 'C:/Program Files/dotnet'"))
elif sys.argv[1]=='results':
    here=root/'work/workshop-online100065'
    target=Path('results-'+os.environ['GITHUB_RUN_ID']+'.zip')
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED) as z:
        for folder in ('evidence','compiled'):
            for p in (here/folder).rglob('*'):
                if p.is_file() and (folder=='evidence' or p.name in ('Assembly-CSharp.dll','types.txt','merge.log','sprites-merge.log')):z.write(p,p.relative_to(here))
    subprocess.run(['gh','release','upload',info['tag_name'],str(target),'--repo',repo],check=True)
else:raise ValueError(sys.argv[1])
