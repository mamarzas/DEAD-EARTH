"""Package one portable project. Works in a Git checkout or the extracted handoff."""
import csv
import hashlib
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile

from check_delivery import ROOT,FIELD,builds,mirror,require,source_contracts

PREFIX='DEAD-EARTH/'
archive=FIELD/'public/downloads/DEAD-EARTH.zip'
directories=['.github','Assets','Packages','ProjectSettings','Documentation','Recovery','scripts','FieldPlayer']
ignored={'.git','__pycache__','node_modules','.vite','dist','proofs','.idea','.vscode','.cache'}


def source_files():
    files=[ROOT/'README.md',ROOT/'.gitignore']
    for directory in directories:
        for f in sorted((ROOT/directory).rglob('*')):
            local=f.relative_to(ROOT)
            if ignored.intersection(local.parts) or local.parts[:3]==('FieldPlayer','public','downloads'):continue
            if not f.is_file() or f.name in ('.DS_Store','Thumbs.db') or f.suffix in {'.pyc','.tmp','.log'}:continue
            require(not f.is_symlink() and not f.name.startswith('.env') and f.suffix not in ('.jks','.p12','.keystore','.key','.pem','.apk','.aab'),local)
            files.append(f)
    return files


def verify_zip(file):
    with zipfile.ZipFile(file) as z:
        names=z.namelist()
        require(len(names)==len(set(n.casefold() for n in names)),'case-insensitive duplicate')
        require(all(n.startswith(PREFIX) and '..' not in Path(n).parts and ':' not in n and '\\' not in n for n in names),'unexpected path')
        require(z.testzip() is None,'CRC')
        checks=z.read(PREFIX+'SHA256SUMS.txt').decode().splitlines()
        require(len(checks)==len(names)-1,'unlisted archive member')
        for line in checks:
            sha,name=line.split('  ',1)
            require(sha==hashlib.sha256(z.read(PREFIX+name)).hexdigest(),name)
        for key in ['README.md','Assets/Scenes/Chapter01.unity','Assets/Scenes/MainMenu.unity',
                    'FieldPlayer/package-lock.json','FieldPlayer/src/App.tsx','Assets/Online/DeadEarth.Online.asmdef',
                    'ProjectSettings/ProjectVersion.txt','Packages/manifest.json','Play/DEAD-EARTH.html',
                    'Play/DEAD-EARTH-field.apk','Documentation/Validation.txt','Documentation/ASSET_INVENTORY.csv',
                    'Documentation/Audit/INVESTIGATION.md','Documentation/Audit/CHANGED_FILES.csv',
                    'Documentation/ONLINE.md','Documentation/REFIT.md','Documentation/FIELD_BUILD.md',
                    'Recovery/Original.zip','.github/workflows/unity-ci.yml']:
            require(PREFIX+key in names,key)
        with tempfile.TemporaryDirectory() as path:
            z.extractall(path)
            dest=Path(path)/'DEAD-EARTH'
            for command in (['validate_repo.py'],['inventory.py','--check'],['check_delivery.py','--extracted']):
                subprocess.run([sys.executable,'scripts/'+command[0],*command[1:]],cwd=dest,check=True)
            with zipfile.ZipFile(dest/'Recovery/Original.zip') as original:
                require(not original.testzip(),'backup CRC')
                with (dest/'Documentation/Audit/BASELINE_ASSETS.csv').open(encoding='utf8') as f:
                    for row in csv.DictReader(f):
                        require(hashlib.sha256(original.read(row['Relative path'])).hexdigest()==row['Verified pre-refit SHA-256'],row['Relative path'])
    print('PASS: archive extracted, branch content and recovery tested,',len(names),'entries,',len(checks),'checksums')


def package():
    source_contracts();mirror();builds()
    temp=archive.with_suffix('.tmp')
    checks=[]
    with zipfile.ZipFile(temp,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        def include(f,name):
            data=f.read_bytes();z.write(f,PREFIX+name)
            checks.append(hashlib.sha256(data).hexdigest()+'  '+name)
        for f in source_files():include(f,f.relative_to(ROOT).as_posix())
        for path in [FIELD/'dist/DEAD-EARTH.html',FIELD/'public/downloads/DEAD-EARTH-field.apk']:
            include(path,'Play/'+path.name)
        z.writestr(PREFIX+'SHA256SUMS.txt','\n'.join(checks)+'\n')
    verify_zip(temp)
    temp.replace(archive)
    (archive.parent/'Validation.txt').write_bytes((ROOT/'Documentation/Validation.txt').read_bytes())
    print(archive.name,archive.stat().st_size,'bytes',hashlib.sha256(archive.read_bytes()).hexdigest())


if __name__=='__main__':
    if len(sys.argv)==2:verify_zip(Path(sys.argv[1]))
    else:package()