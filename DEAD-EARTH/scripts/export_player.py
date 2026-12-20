"""Mirror the shared Resources tree. No Unity metadata or network needed by the player."""
import json
import re
import shutil
from pathlib import Path
import sys

root=Path(__file__).resolve().parents[1]
res=root/'Assets/Resources'
out=Path(sys.argv[1]) if len(sys.argv)>1 else root/'FieldPlayer/public/game'
assets=[]
data=out.parents[1]/'src/data'
data.mkdir(exist_ok=True,parents=True)
for asset in sorted(res.rglob('*')):
    if not asset.is_file() or asset.suffix not in {'.bytes','.json','.png','.jpg','.ogg','.wav'}:
        continue
    path=asset.relative_to(res)
    if path.suffix=='.json':
        if path.name=='Landing.json':
            doc=json.loads(asset.read_text())
            (out/'World.json').write_text(json.dumps(doc.pop('props'),separators=(',',':')))
            assets.append('World.json')
            (data/'Campaign.json').write_text(json.dumps(doc,ensure_ascii=False,indent=2)+'\n')
        else:
            shutil.copyfile(asset,data/path.name)
        continue
    if path.suffix=='.bytes': path=path.with_suffix('.glb')
    (out/path.parent).mkdir(parents=True,exist_ok=True)
    shutil.copyfile(asset,out/path)
    assets.append(str(path))
weapons={}
for asset in sorted((res/'Weapons').glob('*.asset')):
    pairs=re.findall(r'^  ([a-z]\w+): ([\d.]+)$',asset.read_text(),re.M)
    weapons[asset.stem]={k:float(v) for k,v in pairs}
(data/'Weapons.json').write_text(json.dumps(weapons,indent=2)+'\n')
(out/'index.json').write_text(json.dumps(assets,indent=2)+'\n')
print('Field assets:',len(assets))