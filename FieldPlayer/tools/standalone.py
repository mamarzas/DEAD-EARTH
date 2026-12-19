"""Ship the same renderer and assets in a single HTML file, usable from file://."""
import base64
import json
from pathlib import Path
import sys

root=Path(__file__).resolve().parents[1]/'dist'
data={}
types={'.glb':'model/gltf-binary','.json':'application/json','.png':'image/png','.jpg':'image/jpeg','.ogg':'audio/ogg'}
for p in sorted((root/'game').rglob('*')):
    if not p.is_file() or p.suffix not in types: continue
    data[p.relative_to(root/'game').as_posix()]='data:'+types[p.suffix]+';base64,'+base64.b64encode(p.read_bytes()).decode()
text=(root/'index.html').read_text()
assert '<head>' in text and data.get('Art/DeadEarth.png')
html=text.replace('<head>','<head><script>window.DE_ASSETS='+json.dumps(data,separators=(',',':'))+';</script>',1)
dest=Path(sys.argv[1]) if len(sys.argv)>1 else root/'DEAD-EARTH.html'
dest.write_text(html)
print(len(data),'embedded files;',len(html),'characters')