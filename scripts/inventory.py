"""Audit real import files and export their source, use, specification and integration status."""
import csv
import json
from pathlib import Path
import re
import struct
import subprocess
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
        if clips:
            use='Articulated character';spec+=f'; {len(clips)} embedded clips: '+', '.join(c['name'] for c in clips)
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
        elif category=='SFX' and key in ('Sand','Leaves','Stone','Hurt','Equip','Found','Rifle','Pistol','Checkpoint','Confirm','Scanner','Smoke','Hostile','Reload','Down','Impact','Empty','Interference','Crash','Radio','Select','Health','Jump','Land','Alert'):
            if key in ('Health','Jump','Land','Alert','Empty','Down'):active='Web gameplay effects only'
        return ('Ogg Vorbis',category,spec,src,active)
    if suffix in ('.png','.jpg'):
        from PIL import Image
        with Image.open(f) as img:
            spec=f'{img.width} x {img.height} {img.mode}';img.verify()
        src=images;purpose='Scene or menu background';status='UI texture'
        if key=='DeadEarth':src='Original distressed logotype / Anton SIL OFL 1.1';purpose='Title'
        if key=='Storm':status='Web sky only';purpose='Cloud panorama'
        if f.parent.name in ('Dossiers','Portraits'):
            src=original+' / render of project mesh'
            purpose='Profile turnaround' if f.parent.name=='Dossiers' else 'Operator portrait or weapon profile'
            if key in ('AR4','K9','Sentry','Warden','Crow','Marlowe','Airman'):status='Reference / field player'
        if f.parent.name=='Textures':
            purpose='Tiling surface map';src=original+' / surfaces.py synthesis'
            status='Field.shader detail' if key=='Weave' else 'Web surface only'
        return (suffix[1:].upper(),purpose,spec,src,status)
    if suffix=='.ttf':
        return ('TTF','HUD and menu type','Vazirmatn' if key=='Farsi' else 'Barlow Condensed SemiBold','SIL OFL 1.1 / Documentation/Notices','FieldUI')
    if suffix=='.json':
        return ('JSON','Level layout or timed dialogue',f'{f.stat().st_size} bytes UTF-8',original,'Referenced in scenes')
    if suffix=='.shader':return ('HLSL','Vertex tint and fog','URP forward pass',original,'Runtime material')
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
    for line in comms: assert (resources/'Audio/Voice'/(line+'.ogg')).exists()
    world=json.loads((resources/'Landing.json').read_text())
    for entry in world['props']+world['enemies']+world['targets']:
        assert (resources/'Models'/((entry.get('model') or entry['kind'])+'.bytes')).exists()
    assert len(set(t['id'] for t in world['targets']))==13
    assert len(world['missions'])==15
    print('Unique .meta IDs:',len(ids),'Serialized links resolved:',refs)


if __name__=='__main__':
    verify()
    if '--check' not in sys.argv:
        rows=[]
        for f in sorted(assets.rglob('*')):
            if not f.is_file() or f.suffix in ('.cs','.meta','.asmdef'):continue
            rows.append((f.relative_to(ROOT).as_posix(),*classify(f),f.stat().st_size))
        with output.open('w',encoding='utf-8',newline='') as handle:
            data=csv.writer(handle,lineterminator='\n')
            data.writerow(['Path','Format','Purpose','Technical specification','License / source','Unity integration (not editor-tested)','Bytes'])
            data.writerows(rows)
        print(len(rows),'non-code project assets catalogued')