"""Audit real import files and export their source, use, specification and integration status."""
import csv
import json
from pathlib import Path
import re
import struct
import subprocess
import hashlib
import sys
from metadata import ROOT

assets=ROOT/'Assets'
resources=assets/'Resources'
output=ROOT/'Documentation/ASSET_INVENTORY.csv'
original='Original DEAD-EARTH project asset'
images='Generated for DEAD-EARTH using OpenAI image generation'
comms={row['id']:row for row in json.loads((resources/'Comms.json').read_text())['lines']}
glb_cast={'Shadow','Medix','Blaze','Cypher','Crow','Marlowe'}


def classify(f):
    key=f.stem
    suffix=f.suffix
    name=f.relative_to(ROOT).as_posix()
    if suffix=='.bytes':
        blob=f.read_bytes()
        kind,ver,size,n=struct.unpack_from('<4sIII',blob)
        assert kind==b'glTF' and ver==2 and size==len(blob)
        doc=json.loads(blob[20:20+n])
        tris=sum(doc['accessors'][m['primitives'][0]['attributes']['POSITION']]['count']//3 for m in doc['meshes'])
        clips=doc.get('animations',[])
        spec=f'{tris} triangles; {len(doc["nodes"])} nodes'
        use='Third-person weapon' if key in ('AR4','K9') else 'Modular island surface'
        spec+='; vertex colors, normals and UV0'
        if clips:
            use='Reduced rig' if key.endswith('Mobile') else 'Articulated character'
            spec+=f'; {len(clips)} embedded clips: '+', '.join(c['name'] for c in clips)
        status='Reference plates + web inspector only' if key in glb_cast else 'FieldModels loader / Red Bay'
        return ('GLB 2.0 (.bytes)',use,spec,original+' / atelier',status)
    if suffix=='.ogg':
        info=json.loads(subprocess.check_output(['ffprobe','-v','error','-of','json','-show_streams',str(f)]))['streams'][0]
        length=float(info['duration']); assert length>0 and info['codec_name']=='vorbis'
        spec=f'{length:.3f} s; {info["sample_rate"]} Hz; {info["channels"]} ch'
        category=f.parent.name
        src=original+' / score.py synthesis'
        active='FieldAudio cue library'
        if category=='Voice':
            line=comms[key];category+=' / '+line['speaker']
            assert abs(length-line['seconds'])<.01 and line['fa'] and line['en']
            src='Project script; synthetic Kokoro-82M v1.0 (Apache-2.0 model)'
            if not line['mission'].startswith('01'):active='Later chapter asset only; not in current scene'
        elif category=='SFX':
            if key in ('Alert','Down'):active='Field player only'
            if key in ('Sand','Stone','Leaves'):active='Original one-shot / retained, superseded'
            if key[-1].isdigit():
                category='Foley / '+key[:-1]
                src=original+' / footsteps.py synthesis'
        elif key=='Static':active='FieldAudio / Echo and multiplayer notice'
        return ('Ogg Vorbis',category,spec,src,active)
    if suffix in ('.png','.jpg'):
        from PIL import Image
        with Image.open(f) as img:
            spec=f'{img.width} x {img.height} {img.mode}';img.verify()
        src=images;purpose='Scene or menu background';status='UI texture'
        if key=='DeadEarth':src='Original distressed logotype / Anton SIL OFL 1.1';purpose='Title'
        if key=='Storm':status='Web sky only';purpose='Cloud panorama'
        if key=='RedBay':status='Original title / retained for rollback';purpose='Previous key art'
        if key=='Aftermath':purpose='Refit main menu'
        if key=='Blackout':purpose='Online availability backdrop'
        if f.parent.name=='Marks':
            purpose='Tactical UI mark: '+key;src=original+' / marks.py'
            status='Native menu glyph' if key in ('Start','Resume','Online','Exit','Echo','Credits','Chapters','Settings') else 'Field player glyph'
            if key in ('Sprint','Fire','Low','Scope','Journal','Pause','Reload','Jump'):status='Native HUD / Field HUD'
        if f.parent.name in ('Dossiers','Portraits'):
            src=original+' / render of project mesh'
            purpose='Profile turnaround' if f.parent.name=='Dossiers' else 'Operator portrait or weapon profile'
            if f.parent.name=='Portraits' and key in ('AR4','K9','Sentry','Warden','Crow','Marlowe','Airman'):status='Reference / field player'
        if f.parent.name=='Textures':
            purpose='Tiling surface map';src=original+' / surfaces.py synthesis'
            status='Field.shader detail' if key=='Weave' else 'Web surface only'
            if key.startswith(('Tidal','Alloy','Basalt')):
                purpose='AO + roughness + metalness (RGB)' if key.endswith('ORM') else 'Linear normal detail' if key.endswith('N') else 'Tileable albedo'
                status='Field.shader / projected UV and field PBR inputs'
                src=images+' + weathering.py' if key.startswith('Tidal') else original+' / weathering.py'
            if key=='Sparks':status='IslandEffects and field impact pool';purpose='Shot sparks';src=original+' / weathering.py'
        return (suffix[1:].upper(),purpose,spec,src,status)
    if suffix=='.ttf':
        return ('TTF','HUD and menu type','Vazirmatn' if key=='Farsi' else 'Barlow Condensed SemiBold','SIL OFL 1.1 / Documentation/Notices','FieldUI')
    if suffix=='.json':
        return ('JSON','Level layout or timed dialogue',f'{f.stat().st_size} bytes UTF-8',original,'Referenced in scenes')
    if suffix=='.shader':return ('HLSL','Pooled weather' if key=='Weather' else 'Surface and fog','URP pass',original,'Runtime material')
    if suffix in ('.asset','.prefab','.unity'):
        return ('Unity YAML',{'.asset':'Authored gameplay definition','.prefab':'Actor root','.unity':'Scene entry point'}[suffix],key,original,'Serialized references')
    raise ValueError(name)


def verify():
    sources=set(assets.rglob('*'))
    meta=[f for f in sources if f.suffix=='.meta']
    ids=[re.search(r'^guid: (\w+)',m.read_text(),re.M)[1] for m in meta]
    assert len(ids)==len(set(ids))
    refs=0
    for f in sources:
        if f.suffix=='.meta':
            assert f.with_suffix('') in sources,f
            continue
        assert Path(str(f)+'.meta') in sources,f
        if f.suffix in ('.unity','.prefab','.asset'):
            for guid in re.findall('guid: ([a-f0-9]{32})',f.read_text()):
                assert guid in ids,(f,guid)
                refs+=1
    for line,cue in comms.items():
        assert (resources/'Audio/Voice'/(line+'.ogg')).exists()
        assert cue['seconds']>0 and cue['en'] and cue['fa']
    world=json.loads((resources/'Landing.json').read_text())
    for entry in world['props']+world['enemies']+world['targets']:
        assert (resources/'Models'/((entry.get('model') or entry['kind'])+'.bytes')).exists()
    assert len(set(t['id'] for t in world['targets']))==13
    assert len(world['missions'])==15
    assert [o['id'] for o in world['targets']]==sum([m['ids'] for m in world['missions'][:3]],[])
    for f in (resources/'Models').glob('*.bytes'):
        data=f.read_bytes()
        sig,v,size,n,tag=struct.unpack_from('<4sIII4s',data,0)
        assert sig==b'glTF' and v==2 and size==len(data) and tag==b'JSON',f
        doc=json.loads(data[20:20+n]);offset=28+n
        assert doc['buffers'][0]['byteLength']==len(data)-offset,f
        for i,view in enumerate(doc['bufferViews']):
            assert view['byteOffset']+view['byteLength']<=size-offset,f
            assert doc['accessors'][i]['bufferView']==i and doc['accessors'][i]['componentType']==5126,f
        for mesh in doc['meshes']:
            attrs=mesh['primitives'][0]['attributes']
            assert {'NORMAL','TEXCOORD_0','POSITION','COLOR_0'}<=set(attrs),f
            assert len({doc['accessors'][i]['count'] for i in attrs.values()})==1,f
        if doc.get('animations'):
            assert 'Mount' in [node['name'] for node in doc['nodes']],f
            assert {'Run','Walk','Jog','Fire','Land','Swap','Idle','Fall','Jump','Reload'}<={a['name'] for a in doc['animations']},f
    for family in ('Dune','Shale','Brush','Plank','Wash','Brass','Harness'):
        for i in range(1,5):assert (resources/f'Audio/SFX/{family}{i}.ogg').read_bytes().startswith(b'OggS')
    for name in ('Tidal','Alloy','Basalt'):
        for suffix in ('.jpg','ORM.png','N.png'):assert (resources/'Textures'/(name+suffix)).is_file()
    for scene in ['MainMenu','Chapter01']:
        file=assets/f'Scenes/{scene}.unity'
        assert file.is_file() and f'path: Assets/Scenes/{scene}.unity' in (ROOT/'ProjectSettings/EditorBuildSettings.asset').read_text()
    if '--check' in sys.argv:
        with output.open(encoding='utf-8') as stream:
            rows=list(csv.DictReader(stream))
        real={p.relative_to(ROOT).as_posix() for p in sources if p.is_file() and p.suffix not in ('.meta','.cs','.asmdef')}
        assert real==set(row['Path'] for row in rows), 'Inventory and asset paths differ'
        for row in rows:assert (ROOT/row['Path']).stat().st_size==int(row['Bytes']),row['Path']
    print('Unique .meta IDs:',len(ids),'Serialized links resolved:',refs)


if __name__=='__main__':
    verify()
    if '--check' not in sys.argv:
        with (ROOT/'Documentation/Audit/BASELINE_ASSETS.csv').open(encoding='utf8') as f:
            previous={r['Relative path']:r for r in csv.DictReader(f)}
        rows=[]
        for f in sorted(assets.rglob('*')):
            if not f.is_file() or f.suffix in ('.cs','.meta','.asmdef'):continue
            name=f.relative_to(ROOT).as_posix()
            before=previous.get(name)
            checksum=hashlib.sha256(f.read_bytes()).hexdigest()
            change='New' if not before else 'Unchanged' if before['Verified pre-refit SHA-256']==checksum else 'Updated'
            field='Not required' if not f.is_relative_to(resources) else 'Shared / exported'
            if f.suffix in ('.ttf','.shader'):field='Unity only'
            if f.stem=='RedBay' or f.stem in ('Sand','Leaves','Stone'):field='Legacy / not active'
            if f.parent.name=='Voice' and not comms[f.stem]['mission'].startswith('01'):field='Future chapter / not active'
            if f.suffix=='.bytes' and f.stem in glb_cast:field='Roster only'
            if f.stem.endswith('Mobile') and f.suffix=='.bytes':field='Reduced mesh LOD'
            rows.append((name,*classify(f),f.stat().st_size,change,before['PR24 Unity layout'] if before else 'n/a',field,checksum))
        assert not (set(previous)-{r[0] for r in rows}),'an original asset was lost'
        with output.open('w',encoding='utf-8',newline='') as handle:
            data=csv.writer(handle,lineterminator='\n')
            data.writerow(['Path','Format','Purpose','Technical specification','License / source','Unity integration (not editor-tested)','Bytes','Change','Native source in PR24','Field integration (source)','SHA256'])
            data.writerows(rows)
        print(len(rows),'non-code project assets catalogued')