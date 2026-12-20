"""Fail closed on an incomplete import or stale distribution. No Editor or network needed."""
from pathlib import Path
import csv
import hashlib
import json
import re
import sys
import xml.etree.ElementTree as ET
import zipfile

ROOT=Path(__file__).resolve().parents[1]
FIELD=ROOT/'FieldPlayer'
RES=ROOT/'Assets/Resources'
GAME=FIELD/'public/game'


def require(ok, reason):
    if not ok: raise SystemExit('Delivery check failed: '+str(reason))


def load(p):return json.loads(p.read_text(encoding='utf-8'))
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()


def source_contracts():
    for folder in ['Assets','Packages','ProjectSettings','FieldPlayer','scripts','Documentation','Assets/Online']:
        require((ROOT/folder).is_dir(),folder)
    catalog=load(RES/'Landing.json')
    text=(ROOT/'Assets/Scripts/Story/CampaignContent.cs').read_text(encoding='utf8')
    source=re.findall(r'new CampaignMission\("(.*?)",(\d),"(.*?)","(.*?)","(.*?)",new\[\]\{(.*?)\}',text)
    require(len(source)==15,'campaign size')
    for definition,mission in zip(source,catalog['missions']):
        require(definition[0]==mission['id'] and json.loads('['+definition[5]+']')==mission['ids'],mission['id'])
    with (ROOT/'Documentation/ASSET_INVENTORY.csv').open(encoding='utf8') as file:
        rows=list(csv.DictReader(file))
    for row in rows:
        path=ROOT/row['Path'];require(path.is_file(),path)
        require(path.stat().st_size==int(row['Bytes']),path)
        if row.get('SHA256'):require(row['SHA256']==digest(path),path)
    for path in (ROOT/'Assets').rglob('*.asmdef'):
        assembly=load(path);require(assembly['name']==path.stem,path)
    online=ROOT/'Assets/Online'
    asm=load(online/'DeadEarth.Online.asmdef')
    require(asm['noEngineReferences'] and not asm.get('references'),'online assembly independence')
    for path in list(online.rglob('*.cs'))+list((FIELD/'src/online').glob('*.ts*')):
        code=path.read_text(encoding='utf-8')
        require(not re.search(r'PlayerPrefs|AdventureSaveSystem|CampaignDirector|localStorage|sessionStorage|WebSocket\(|HttpClient\(|fetch\(',code),path)
    require('ONLINE MULTIPLAYER' in (FIELD/'src/menu/Menu.tsx').read_text(encoding='utf8'),'Field online entry')
    require('Availability.Entry' in (ROOT/'Assets/Scripts/UI/TitleConsole.cs').read_text(encoding='utf8'),'Unity online entry')
    checkpoint=(ROOT/'Assets/Scripts/Save/PlayerCheckpointController.cs').read_text()
    require('SceneManager.LoadScene(' not in checkpoint and '.LoadChapter(destinationScene)' in checkpoint,'flow ownership')
    require('RestoreCheckpoint()' in checkpoint and 'Recovered?.Invoke()' in checkpoint,'death recovery contract')
    manifest=ET.parse(FIELD/'android/AndroidManifest.xml')
    require(not manifest.findall('uses-permission'),'unexpected Field permission')
    require(manifest.find('application/activity').get('{http://schemas.android.com/apk/res/android}screenOrientation')=='sensorLandscape','Field orientation changed')
    builder=(ROOT/'Assets/Editor/FieldBuild.cs').read_text()
    ci=(ROOT/'.github/workflows/unity-ci.yml').read_text()
    require('public static void Development()' in builder and 'DeadEarth.Editor.FieldBuild.Development' in ci,'native CI entry')
    require('allowedAutorotateToPortrait=false' in builder and 'allowedAutorotateToLandscapeLeft=true' in builder,'Unity orientation changed')
    require('build/Android/DEAD-EARTH.apk' in ci,'CI path')
    require('"build/Android/DEAD-EARTH"' in builder,'build output')
    require('public/downloads/DEAD-EARTH-field.apk' in (FIELD/'android/build.sh').read_text(),'field output')
    print('PASS: native contracts, inventory, campaign, online isolation, orientation, CI and build paths')


def mirror():
    actual=set(load(GAME/'index.json'))
    expected={'World.json'}
    for f in RES.rglob('*'):
        if f.suffix not in ('.png','.jpg','.bytes','.ogg','.wav'):continue
        key=f.relative_to(RES)
        if f.suffix=='.bytes':key=key.with_suffix('.glb')
        require((GAME/key).is_file() and digest(f)==digest(GAME/key),key)
        expected.add(key.as_posix())
    require(expected==actual,'missing or stale game/index.json entries')
    require(actual|{'index.json'}=={f.relative_to(GAME).as_posix() for f in GAME.rglob('*') if f.is_file()},'unlisted assets')
    layout=load(RES/'Landing.json');require(layout.pop('props')==load(GAME/'World.json'),'World.json')
    require(load(FIELD/'src/data/Campaign.json')==layout,'Field story data')
    require(digest(FIELD/'src/data/Comms.json')==digest(RES/'Comms.json'),'Field comms')
    weaponData=load(FIELD/'src/data/Weapons.json')
    for f in (RES/'Weapons').glob('*.asset'):
        fields=re.findall(r'^  ([a-z]\w+): ([\d.]+)$',f.read_text(),re.M)
        require(weaponData[f.stem]=={k:float(v) for k,v in fields},f.name+' stale')
    print(f'PASS: {len(actual)} Field assets and all story, cue and weapon exports')


def builds(player=FIELD/'dist/DEAD-EARTH.html', package=FIELD/'public/downloads/DEAD-EARTH-field.apk'):
    require(player.is_file() and package.is_file(),'both field outputs required')
    import base64
    with zipfile.ZipFile(package) as z:
        require(not z.testzip() and {'classes.dex','assets/index.html','AndroidManifest.xml'}<=set(z.namelist()),'invalid Field APK')
        page=player.read_text(encoding='utf8')
        embedded=json.loads(page.split('window.DE_ASSETS=',1)[1].split(';</script>',1)[0])
        for name in [*load(GAME/'index.json'),'index.json']:
            f=GAME/name
            require(base64.b64decode(embedded[name].split(',',1)[1])==f.read_bytes(),f'HTML: {name}')
            require(z.read('assets/game/'+name)==f.read_bytes(),f'APK: {name}')
        unpacked=re.sub(r'<script>window\.DE_ASSETS=.*?;</script>', '', page,count=1)
        require(unpacked==z.read('assets/index.html').decode('utf-8'),'HTML & APK differ')
    print('PASS: CRC, byte-for-byte access to embedded assets, HTML and APK runtime parity')


if __name__=='__main__':
    source_contracts()
    if '--source-only' not in sys.argv:mirror()
    if '--outputs' in sys.argv:builds()
    if '--extracted' in sys.argv:builds(ROOT/'Play/DEAD-EARTH.html',ROOT/'Play/DEAD-EARTH-field.apk')