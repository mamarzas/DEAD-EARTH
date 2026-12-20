"""Write a portable archive from a clean checkout and the signed local field build."""
import hashlib
from pathlib import Path
import subprocess
import tempfile
import zipfile

ROOT=Path(__file__).resolve().parents[1]
PLAYER=ROOT/'FieldPlayer'
DIST=PLAYER/'dist'
DEST=PLAYER/'public/downloads'


def package():
    if subprocess.check_output(['git','status','--porcelain','--untracked-files=no'],cwd=ROOT).strip():
        raise RuntimeError('Commit tracked work before exporting')
    files=subprocess.check_output(['git','ls-files','-z'],cwd=ROOT).decode().strip('\0').split('\0')
    manifest=[]
    def include(z,path,filename):
        z.write(path,'DEAD-EARTH/'+filename)
        manifest.append(hashlib.sha256(path.read_bytes()).hexdigest()+'  '+filename)
    apk=DEST/'DEAD-EARTH-field.apk'
    html=DIST/'DEAD-EARTH.html'
    report=ROOT/'Documentation/Validation.txt'
    assert apk.exists() and html.exists() and report.exists()
    archive=DEST/'DEAD-EARTH.zip'
    with tempfile.TemporaryDirectory() as temp:
        bundle=Path(temp)/'Development.bundle'
        subprocess.run(['git','bundle','create',str(bundle),'development/quiet-landing','main'],cwd=ROOT,check=True)
        with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
            for filename in files:
                include(z,ROOT/filename,filename)
            # Shared audio, plates and textures are already in Assets. Provide standard
            # GLB names too so artists can open the models without a Unity installation.
            for model in sorted((DIST/'game/Models').glob('*.glb')):
                include(z,model,'ArtExchange/'+model.name)
            include(z,bundle,'Development.bundle')
            include(z,apk,'Play/'+apk.name)
            include(z,html,'Play/'+html.name)
            z.writestr('DEAD-EARTH/SHA256SUMS.txt','\n'.join(manifest)+'\n')
    with zipfile.ZipFile(archive) as z:
        assert not z.testzip()
        print('Verified archive entries:',len(z.namelist()))
    (DEST/'Validation.txt').write_bytes(report.read_bytes())


if __name__=='__main__':package()