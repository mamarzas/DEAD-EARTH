"""Small offline surface modeller and glTF writer. Metres, Y up, rig faces +Z."""
from math import sin, cos, pi, sqrt, radians, copysign
from pathlib import Path
from functools import lru_cache
import numpy as np
import json
import random
import struct

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / 'Assets/Resources'
random.seed(59)
tau = 2*pi


@lru_cache(maxsize=4096)
def rgb(c):
    return tuple(int(c[i:i+2], 16) for i in (0, 2, 4))


def tint(c, k):
    return ''.join(f'{round(min(255,max(0,b*k))):02x}' for b in rgb(c))


def rotation(x=0, y=0, z=0):
    a, b, c = radians(x)/2, radians(y)/2, radians(z)/2
    return (sin(a)*cos(b)*cos(c)+cos(a)*sin(b)*sin(c),
            cos(a)*sin(b)*cos(c)-sin(a)*cos(b)*sin(c),
            cos(a)*cos(b)*sin(c)+sin(a)*sin(b)*cos(c),
            cos(a)*cos(b)*cos(c)-sin(a)*sin(b)*sin(c))


class Part:
    mobile = False

    def __init__(self, name, p=(0, 0, 0)):
        self.name, self.p = name, p
        self.xyz, self.color, self.children = [], [], []

    def part(self, name, p):
        item = Part(name, p)
        self.children.append(item)
        return item

    def face(self, c, *vertices, both=False):
        shade = random.uniform(.975, 1.025)
        color = [min(1, (shade*b/255)**2.2) for b in rgb(c)]
        for i in range(2, len(vertices)):
            t = [vertices[0], vertices[i-1], vertices[i]]
            if both:
                t += t[::-1]
            self.xyz.extend(t)
            self.color.extend([color]*len(t))

    def rings(self, c, rows, n=12, power=1, jitter=0, phase=0):
        """Loft elliptical or superelliptic cross sections with offset centres."""
        if Part.mobile:
            n=min(6,n)
        def f(v):
            return copysign(abs(v)**power, v)
        pairs = [(f(sin(i*tau/n+phase)),f(cos(i*tau/n+phase))) for i in range(n)]
        prev = []
        for index, row in enumerate(rows):
            y, rx, rz, x, z = (*row,0,0)[:5]
            ring = []
            for a,b in pairs:
                k = 1+random.uniform(-jitter,jitter)
                ring.append((x+a*rx*k, y, z+b*rz*k))
            color = c[min(len(c)-1,index)] if type(c) is list else c
            if prev:
                for i in range(n):
                    self.face(color, prev[i-1], prev[i], ring[i], ring[i-1])
            else:
                self.face(color, *ring[::-1])
            prev = ring
        self.face(color, *ring)

    def panel(self, c, pos, size, bevel=.1, n=8):
        x,y,z=pos
        if Part.mobile:
            if max(size)<.041: return
            bevel=0
            n=4
        a,b,d=(v/2 for v in size)
        r=min(a,b,d)*bevel
        rows=[(y-b,a-r,d-r,x,z),(y-b+r,a,d,x,z),(y+b-r,a,d,x,z),(y+b,a-r,d-r,x,z)]
        self.rings(c, rows if r else rows[1:3], n=n, power=.23, phase=pi/n)

    def orb(self, c, pos, radii, n=9, m=6, rough=0):
        x,y,z=pos
        if Part.mobile: n,m=5,4
        a,b,d=radii
        self.rings(c,[(y+sin(t)*b,cos(t)*a,cos(t)*d,x,z) for t in np.linspace(-1.52,1.52,m)], n, jitter=rough)

    def rod(self, c, start, end, r, r2=None, n=6):
        if Part.mobile:
            if r<.009:return
            n=4
        a,b=np.array(start),np.array(end)
        axis=(b-a)/np.linalg.norm(b-a)
        u=np.cross(axis,[1,0,0] if abs(axis[0])<.9 else [0,0,1])
        u=u/np.linalg.norm(u)
        v=np.cross(axis,u)
        points=[u*cos(i*tau/n)+v*sin(i*tau/n) for i in range(n)]
        lo=[a+p*r for p in points]
        hi=[b+p*(r if r2 is None else r2) for p in points]
        for i in range(n):
            self.face(c,lo[i-1],lo[i],hi[i],hi[i-1])
        self.face(c,*lo[::-1]); self.face(c,*hi)

    def append(self, part, pos, angle=0, scale=1, tilt=0):
        s,c=sin(angle),cos(angle)
        a,b=sin(tilt),cos(tilt)
        for x,y,z in part.xyz:
            x,y=b*x-a*y,a*x+b*y
            self.xyz.append((pos[0]+(x*c+z*s)*scale, pos[1]+y*scale, pos[2]+(z*c-x*s)*scale))
        self.color.extend(part.color)


def export(model, clips=None, folder='Models'):
    # Independent, tightly packed buffers make these files directly readable by both players.
    nodes, meshes, views, accessors, animations = [], [], [], [], []
    data=bytearray()

    def stream(values, kind):
        arr=np.asarray(values,dtype='<f4')
        i=len(views)
        views.append(dict(buffer=0,byteOffset=len(data),byteLength=arr.nbytes))
        accessors.append(dict(bufferView=i, componentType=5126, type=kind, count=len(arr),
                              min=np.atleast_1d(arr.min(0)).tolist(), max=np.atleast_1d(arr.max(0)).tolist()))
        data.extend(arr.tobytes())
        return i

    def add(part):
        node=dict(name=part.name,translation=part.p)
        idx=len(nodes)
        nodes.append(node)
        if part.xyz:
            # Remove coincident tip triangles before computing per-facet normals.
            triangles=np.array(part.xyz).reshape((-1,3,3))
            normal=np.cross(triangles[:,1]-triangles[:,0],triangles[:,2]-triangles[:,0])
            valid=np.linalg.norm(normal,axis=1)>1e-12
            xyz=triangles[valid].reshape((-1,3))
            pos=stream(xyz, 'VEC3')
            col=stream(np.asarray(part.color).reshape((-1,3,3))[valid].reshape((-1,3)), 'VEC3')
            # Bake surface projection once, with a common texel scale per material family.
            # Keep the existing unindexed float stream layout for the Unity reader.
            n=normal[valid]
            n=n/np.linalg.norm(n,axis=1,keepdims=True)
            axis=np.repeat(np.argmax(np.abs(n),axis=1),3)
            uv=np.column_stack((np.where(axis==0,xyz[:,2],xyz[:,0]),np.where(axis==1,xyz[:,2],xyz[:,1])))
            density=1.85 if clips else 2.1 if model.name in ('K9','AR4') else .72
            uv_index=stream(uv*density,'VEC2')
            normals=np.repeat(n,3,axis=0)
            # Partial smoothing on rounded body parts; keep hard edges on plates and weapons.
            if clips and part.name.startswith(('Thigh','Calf','Upper','Fore','Head','Spine')):
                _,point_ids=np.unique(np.round(xyz,5),axis=0,return_inverse=True)
                point_ids=point_ids.reshape(-1)
                avg=np.zeros((int(point_ids.max())+1,3));np.add.at(avg,point_ids,normals)
                avg/=np.maximum(1e-8,np.linalg.norm(avg,axis=1,keepdims=True))
                avg=avg[point_ids]
                selected=(avg*normals).sum(1)>.79
                normals[selected]=.25*normals[selected]+.75*avg[selected]
                normals/=np.linalg.norm(normals,axis=1,keepdims=True)
            normal_index=stream(normals,'VEC3')
            node['mesh']=len(meshes)
            meshes.append(dict(name=part.name, primitives=[dict(attributes=dict(POSITION=pos, COLOR_0=col,NORMAL=normal_index,TEXCOORD_0=uv_index),material=0)]))
        if part.children:
            node['children']=[add(p) for p in part.children]
        return idx

    add(model)
    for name,seconds,pose in clips or []:
        samplers,channels=[],[]
        frames=np.linspace(0,1,17)
        times=stream(frames*seconds,'SCALAR')
        poses=[pose(t) for t in frames]
        for i,node in enumerate(nodes):
            for path in ['rotation','translation']:
                key=node['name'] if path=='rotation' else node['name']+'Pos'
                if key not in poses[0]:
                    continue
                values=[p[key] for p in poses]
                out=stream([rotation(*a) for a in values], 'VEC4') if path=='rotation' else stream(values,'VEC3')
                channels.append(dict(sampler=len(samplers),target=dict(node=i,path=path)))
                samplers.append(dict(input=times,interpolation='LINEAR',output=out))
        animations.append(dict(name=name,samplers=samplers,channels=channels))
    doc=dict(asset=dict(version='2.0',generator='DEAD-EARTH / Red Bay Atelier'),
             scene=0, scenes=[dict(nodes=[0])], nodes=nodes, meshes=meshes,
             materials=[dict(name='Weathered',pbrMetallicRoughness=dict(metallicFactor=.085,roughnessFactor=.78))],
             accessors=accessors,bufferViews=views,buffers=[dict(byteLength=len(data))])
    if animations:
        doc['animations']=animations
    head=json.dumps(doc,separators=(',',':'),allow_nan=False).encode()
    head+=b' '*(-len(head)%4)
    total=28+len(head)+len(data)
    blob=struct.pack('<4sIII4s',b'glTF',2,total,len(head),b'JSON')+head+struct.pack('<I4s',len(data),b'BIN\0')+data
    dest=RES / folder / (model.name+'.bytes')
    dest.parent.mkdir(exist_ok=True,parents=True)
    dest.write_bytes(blob)
    print(model.name, sum(accessors[m['primitives'][0]['attributes']['POSITION']]['count']//3 for m in meshes), 'tris,', len(blob)//1024, 'KiB')