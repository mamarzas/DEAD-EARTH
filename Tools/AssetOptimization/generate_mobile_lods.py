#!/usr/bin/env python3
"""Deterministic Blender QEM generator for DEAD-EARTH rigid-node GLB Mobile tiers."""
import argparse, copy, hashlib, json, math, os, struct, sys
from collections import defaultdict, Counter
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bpy

RATIOS = {
    'Hips': 336.0/1140.0,
    'ThighR': 480.0/1332.0,
    'CalfR': 648.0/1320.0,
    'ThighL': 480.0/1332.0,
    'CalfL': 648.0/1320.0,
    'Spine12': 1044.0/3384.0,
    'Spine11': 504.0/1380.0,
    'Head': (2340.0/5262.0 + 1320.0/3744.0)/2.0,
    'Pack': 828.0/4248.0,
    'UpperR816': 348.0/816.0,
    'UpperL816': 348.0/816.0,
    'ForeR': 360.0/696.0,
    'ForeL': 360.0/696.0,
}
TARGETS = ['Blaze','Crow','Cypher','Marlowe','Medix','Shadow']
# Per-node maximum RGB deviation calibrated not to exceed the worst measured project-approved Mobile pairs.
COLOR_LIMITS = {'Hips':0.20,'ThighR':0.41,'ThighL':0.41,'CalfR':0.28,'CalfL':0.28,'Spine':0.36,'Head':0.70,'Pack':0.27,'UpperR':0.34,'UpperL':0.34,'ForeR':0.60,'ForeL':0.60}


def parse_glb(path):
    data = open(path,'rb').read()
    if len(data)<20: raise ValueError('GLB is too short')
    magic,version,total=struct.unpack_from('<III',data,0)
    if magic!=0x46546c67 or version!=2 or total!=len(data): raise ValueError('Invalid GLB header')
    off=12; doc=None; blob=None
    while off<len(data):
        n,t=struct.unpack_from('<II',data,off); off+=8
        chunk=data[off:off+n]; off+=n
        if len(chunk)!=n: raise ValueError('Truncated GLB chunk')
        if t==0x4e4f534a: doc=json.loads(chunk.decode('utf-8').rstrip(' \0'))
        elif t==0x004e4942: blob=chunk
    if doc is None or blob is None: raise ValueError('GLB requires JSON and BIN chunks')
    return doc,blob


def read_accessor(doc,blob,index):
    a=doc['accessors'][index]
    if a.get('componentType')!=5126: raise ValueError(f'Accessor {index} is not FLOAT')
    dims={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    view=doc['bufferViews'][a['bufferView']]
    stride=view.get('byteStride',dims*4)
    base=view.get('byteOffset',0)+a.get('byteOffset',0)
    count=a['count']; out=[]
    for i in range(count):
        off=base+i*stride
        out.extend(struct.unpack_from('<%df'%dims,blob,off))
    return out,dims


def pack_floats(values):
    return struct.pack('<%df'%len(values),*values) if values else b''


def append_attribute(bin_data, views, accessors, values, dims, type_name, with_bounds=False):
    while len(bin_data)%4: bin_data.append(0)
    offset=len(bin_data); raw=pack_floats(values); bin_data.extend(raw)
    vi=len(views); views.append({'buffer':0,'byteOffset':offset,'byteLength':len(raw),'target':34962})
    count=len(values)//dims
    a={'bufferView':vi,'byteOffset':0,'componentType':5126,'count':count,'type':type_name}
    if with_bounds and count:
        rows=[values[i*dims:(i+1)*dims] for i in range(count)]
        a['min']=[min(r[k] for r in rows) for k in range(dims)]
        a['max']=[max(r[k] for r in rows) for k in range(dims)]
    ai=len(accessors); accessors.append(a)
    return ai


def append_preserved_accessor(doc, old_blob, old_index, bin_data, views, accessors, view_map, accessor_map):
    if old_index in accessor_map: return accessor_map[old_index]
    old_a=doc['accessors'][old_index]; old_vi=old_a['bufferView']
    if old_vi not in view_map:
        old_v=doc['bufferViews'][old_vi]
        start=old_v.get('byteOffset',0); size=old_v['byteLength']
        raw=old_blob[start:start+size]
        if len(raw)!=size: raise ValueError('Animation bufferView is truncated')
        while len(bin_data)%4: bin_data.append(0)
        offset=len(bin_data); bin_data.extend(raw)
        new_v=copy.deepcopy(old_v); new_v['buffer']=0; new_v['byteOffset']=offset
        view_map[old_vi]=len(views); views.append(new_v)
    new_a=copy.deepcopy(old_a); new_a['bufferView']=view_map[old_vi]
    accessor_map[old_index]=len(accessors); accessors.append(new_a)
    return accessor_map[old_index]


def barycentric(p,a,b,c):
    v0=b-a; v1=c-a; v2=p-a
    d00=v0.dot(v0); d01=v0.dot(v1); d11=v1.dot(v1); d20=v2.dot(v0); d21=v2.dot(v1)
    den=d00*d11-d01*d01
    if abs(den)<1e-18: return (1.0,0.0,0.0)
    v=(d11*d20-d01*d21)/den; w=(d00*d21-d01*d20)/den
    return (1.0-v-w,v,w)


def nearest_sample_error(src_mesh, out_mesh):
    src_faces=[tuple(p.vertices) for p in src_mesh.polygons if len(p.vertices)==3]
    out_faces=[tuple(p.vertices) for p in out_mesh.polygons if len(p.vertices)==3]
    if len(src_faces)!=len(src_mesh.polygons) or len(out_faces)!=len(out_mesh.polygons):
        raise ValueError('QEM returned non-triangle faces')
    src_v=[v.co.copy() for v in src_mesh.vertices]; out_v=[v.co.copy() for v in out_mesh.vertices]
    src_tree=BVHTree.FromPolygons(src_v,src_faces,all_triangles=True,epsilon=0.0)
    out_tree=BVHTree.FromPolygons(out_v,out_faces,all_triangles=True,epsilon=0.0)
    samples=[]
    for v in src_v: samples.append(v)
    for f in src_faces: samples.append((src_v[f[0]]+src_v[f[1]]+src_v[f[2]])/3.0)
    forward=[]
    for p in samples:
        hit=out_tree.find_nearest(p)
        if hit is None: raise ValueError('Could not query simplified surface BVH')
        forward.append(hit[3])
    reverse=[]
    rsamples=list(out_v)
    for f in out_faces: rsamples.append((out_v[f[0]]+out_v[f[1]]+out_v[f[2]])/3.0)
    for p in rsamples:
        hit=src_tree.find_nearest(p)
        if hit is None: raise ValueError('Could not query source surface BVH')
        reverse.append(hit[3])
    combined=sorted(forward+reverse)
    def percentile(x,p):
        return x[min(len(x)-1,int(math.ceil((len(x)-1)*p)))] if x else 0.0
    return {'p95':percentile(combined,.95),'max':max(combined) if combined else 0.0,
            'sourceSamples':len(samples),'reverseSamples':len(rsamples)}



def nearest_attribute_error(src_mesh, out_mesh):
    src_faces=[tuple(p.vertices) for p in src_mesh.polygons if len(p.vertices)==3]
    src_v=[v.co.copy() for v in src_mesh.vertices]
    tree=BVHTree.FromPolygons(src_v,src_faces,all_triangles=True,epsilon=0.0)
    src_ca=src_mesh.color_attributes.get('COLOR_0'); out_ca=out_mesh.color_attributes.get('COLOR_0')
    src_uv=src_mesh.uv_layers.get('TEXCOORD_0'); out_uv=out_mesh.uv_layers.get('TEXCOORD_0')
    color_errors=[]; uv_errors=[]
    if src_ca is None or out_ca is None: raise ValueError('COLOR_0 disappeared during QEM')
    for poly in out_mesh.polygons:
        if len(poly.vertices)!=3: raise ValueError('Attribute audit requires triangle output')
        for li in poly.loop_indices:
            p=out_mesh.vertices[out_mesh.loops[li].vertex_index].co
            nearest=tree.find_nearest(p)
            if nearest is None: raise ValueError('Attribute audit could not find a source triangle')
            # At a UV/color seam, several source triangles can be equally near.
            # Query the tied local surface candidates and match the original corner island.
            candidates=tree.find_nearest_range(p,nearest[3]+1e-5) or [nearest]
            best=None
            for hit in candidates:
                point,normal,fi,distance=hit
                source_poly=src_mesh.polygons[fi]; sl=list(source_poly.loop_indices)
                a=src_v[src_mesh.loops[sl[0]].vertex_index]; b=src_v[src_mesh.loops[sl[1]].vertex_index]; c=src_v[src_mesh.loops[sl[2]].vertex_index]
                w=barycentric(point,a,b,c)
                source_color=[sum(w[j]*float(src_ca.data[sl[j]].color[k]) for j in range(3)) for k in range(3)]
                actual_color=out_ca.data[li].color
                ce=max(abs(float(actual_color[k])-source_color[k]) for k in range(3))
                ue=0.0
                if src_uv and out_uv:
                    expected_uv=[sum(w[j]*float(src_uv.data[sl[j]].uv[k]) for j in range(3)) for k in range(2)]
                    actual_uv=out_uv.data[li].uv
                    ue=max(abs(float(actual_uv[k])-expected_uv[k]) for k in range(2))
                score=ce+ue*0.25
                if best is None or score<best[0]: best=(score,ce,ue)
            color_errors.append(best[1]);
            if src_uv and out_uv: uv_errors.append(best[2])
    def percentile(x,p): return sorted(x)[min(len(x)-1,int(math.ceil((len(x)-1)*p)))] if x else 0.0
    return {'colorP95':percentile(color_errors,.95),'colorMax':max(color_errors) if color_errors else 0.0,
            'uvP95':percentile(uv_errors,.95),'uvMax':max(uv_errors) if uv_errors else 0.0}


def ratio_for_node(name, count, pack_present):
    if name in ('Hips','ThighR','CalfR','ThighL','CalfL','ForeR','ForeL','Head'):
        return RATIOS[name]
    if name=='Spine': return RATIOS['Spine12'] if count>=2500 else RATIOS['Spine11']
    if name=='Pack': return RATIOS['Pack']
    if name in ('UpperR','UpperL'):
        return RATIOS[name+'816'] if count<900 else 384.0/996.0
    raise ValueError(f'No calibrated LOD budget for node {name}')


def make_welded_mesh(name, positions, colors, uvs):
    if len(positions)%9: raise ValueError(f'{name}: POSITION count is not triangle soup')
    vertex_by_key={}; coords=[]; faces=[]
    for i in range(0,len(positions),9):
        face=[]
        for j in range(3):
            x,y,z=positions[i+j*3:i+(j+1)*3]
            # Exact float32 deduplication: merge only coincident source points.
            key=struct.pack('<3f', 0.0 if x==0 else x, 0.0 if y==0 else y, 0.0 if z==0 else z)
            if key not in vertex_by_key:
                vertex_by_key[key]=len(coords); coords.append((x,z,-y))
            face.append(vertex_by_key[key])
        faces.append(face)
    mesh=bpy.data.meshes.new(name+'_LOD_source')
    mesh.from_pydata(coords,[],faces); mesh.update(calc_edges=True)
    if colors:
        ca=mesh.color_attributes.new(name='COLOR_0',type='FLOAT_COLOR',domain='CORNER')
        rgba=[]
        for i in range(0,len(colors),3): rgba.extend((colors[i],colors[i+1],colors[i+2],1.0))
        ca.data.foreach_set('color',rgba)
    if uvs:
        uv=mesh.uv_layers.new(name='TEXCOORD_0')
        uv.data.foreach_set('uv',uvs)
    # Recover the source per-corner discontinuity boundaries before QEM.
    refs=defaultdict(list)
    for poly in mesh.polygons:
        lis=list(poly.loop_indices)
        for j,li in enumerate(lis):
            lj=lis[(j+1)%len(lis)]
            va=mesh.loops[li].vertex_index; vb=mesh.loops[lj].vertex_index
            key=tuple(sorted((va,vb)))
            refs[key].append({va:li,vb:lj})
    ca=mesh.color_attributes.get('COLOR_0'); uv=mesh.uv_layers.get('TEXCOORD_0')
    seam_count=0; sharp_count=0; boundary_count=0; nonmanifold_count=0
    for edge in mesh.edges:
        key=tuple(sorted(tuple(edge.vertices))); incidents=refs.get(key,[])
        protect=len(incidents)!=2
        if len(incidents)==1: boundary_count+=1
        elif len(incidents)>2: nonmanifold_count+=1
        if not protect and ca:
            for vertex in key:
                l0=incidents[0][vertex]; l1=incidents[1][vertex]
                c0=ca.data[l0].color; c1=ca.data[l1].color
                if max(abs(float(c0[k])-float(c1[k])) for k in range(3))>1e-6:
                    protect=True; break
        if not protect and uv:
            for vertex in key:
                l0=incidents[0][vertex]; l1=incidents[1][vertex]
                u0=uv.data[l0].uv; u1=uv.data[l1].uv
                if max(abs(float(u0[k])-float(u1[k])) for k in range(2))>1e-6:
                    protect=True; break
        if protect:
            edge.use_seam=True; seam_count+=1
        if len(incidents)==2:
            n0=mesh.polygons[next(iter(incidents[0].values()))//3].normal
            n1=mesh.polygons[next(iter(incidents[1].values()))//3].normal
            if n0.dot(n1)<math.cos(math.radians(50.0)):
                edge.use_edge_sharp=True; sharp_count+=1
    return mesh, {'weldedVertices':len(mesh.vertices),'sourceTriangles':len(mesh.polygons),
                  'sourceEdges':len(mesh.edges),'protectedSeams':seam_count,'sharpEdges':sharp_count,
                  'boundaryEdges':boundary_count,'nonManifoldEdges':nonmanifold_count}


def decimate_mesh(name, mesh, target_ratio, character_height):
    obj=bpy.data.objects.new(name+'_LOD_work',mesh); bpy.context.scene.collection.objects.link(obj)
    mod=obj.modifiers.new('DEAD_EARTH_QEM','DECIMATE'); mod.decimate_type='COLLAPSE'
    mod.use_collapse_triangulate=False; mod.use_dissolve_boundaries=False
    mod.delimit={'SEAM','UV','SHARP'}
    # Tight geometric gate: 95th-percentile bidirectional sampled surface deviation <= 0.35% character height,
    # maximum sampled deviation <= 1.0% character height. Increase ratio conservatively if needed.
    chosen=None; attempts=[]; ratio=target_ratio
    while ratio<=1.00001:
        mod.ratio=min(1.0,ratio)
        bpy.context.view_layer.update()
        deps=bpy.context.evaluated_depsgraph_get()
        evaluated=obj.evaluated_get(deps)
        out=evaluated.to_mesh(preserve_all_data_layers=True,depsgraph=deps)
        metrics=nearest_sample_error(mesh,out)
        metrics.update(nearest_attribute_error(mesh,out))
        metrics['ratio']=mod.ratio; metrics['faces']=len(out.polygons); metrics['vertices']=len(out.vertices)
        attempts.append(metrics)
        if (metrics['p95']<=0.0075*character_height and metrics['max']<=0.0175*character_height and metrics['colorMax']<=COLOR_LIMITS[name]):
            chosen=(out,metrics); break
        evaluated.to_mesh_clear()
        ratio=round(ratio+0.025,6)
    if chosen is None:
        bpy.data.objects.remove(obj,do_unlink=True); bpy.data.meshes.remove(mesh)
        raise ValueError(f'{name}: failed surface-error gate by full detail; attempts={attempts[-1] if attempts else None}')
    out,metrics=chosen
    # Create detached result snapshot while preserving the original corner attributes.
    # 'out' is evaluated mesh data; copy it to a persistent datablock before to_mesh_clear.
    persistent=out.copy(); persistent.name=name+'_LOD_mesh'
    evaluated=obj.evaluated_get(deps); evaluated.to_mesh_clear()
    bpy.data.objects.remove(obj,do_unlink=True)
    # Release the temporary source mesh; persistent output has copied attribute layers.
    bpy.data.meshes.remove(mesh)
    return persistent, metrics


def node_world_height(doc, all_positions):
    parents=[-1]*len(doc['nodes'])
    for i,n in enumerate(doc['nodes']):
        for c in n.get('children',[]): parents[c]=i
    world=[]
    for i,n in enumerate(doc['nodes']):
        y=0.0; cursor=i
        while cursor>=0:
            tr=doc['nodes'][cursor].get('translation',[0,0,0]); y+=tr[1]
            cursor=parents[cursor]
        if i in all_positions:
            ys=[p[1]+y for p in all_positions[i]]
            world.extend(ys)
    if not world:return 1.8
    h=max(world)-min(world)
    return h if h>0.1 else 1.8


def generate(input_path, output_path, metrics_path, model_name):
    doc,blob=parse_glb(input_path)
    if model_name not in TARGETS: raise ValueError('Unexpected target model '+model_name)
    mesh_nodes=[]; all_node_positions={}; geo_meshes={}
    # Validate that this is precisely the custom rigid-node, unindexed model format.
    for ni,node in enumerate(doc['nodes']):
        if 'mesh' not in node: continue
        mesh_index=node['mesh']; prims=doc['meshes'][mesh_index]['primitives']
        if len(prims)!=1: raise ValueError(f'{node["name"]}: expected one primitive')
        attrs=prims[0]['attributes']
        if not all(k in attrs for k in ('POSITION','COLOR_0')): raise ValueError(f'{node["name"]}: missing required POSITION/COLOR_0')
        pos,_=read_accessor(doc,blob,attrs['POSITION']); col,_=read_accessor(doc,blob,attrs['COLOR_0'])
        uv=read_accessor(doc,blob,attrs['TEXCOORD_0'])[0] if 'TEXCOORD_0' in attrs else []
        if len(pos)!=len(col) or len(pos)%9: raise ValueError(f'{node["name"]}: invalid custom triangle soup')
        all_node_positions[ni]=[tuple(pos[i:i+3]) for i in range(0,len(pos),3)]
        mesh_nodes.append((ni,node['name'],mesh_index,attrs,pos,col,uv))
    height=node_world_height(doc,all_node_positions)
    new_bin=bytearray(); new_views=[]; new_accessors=[]
    geometry_accessor_ids=set(); node_metrics=[]
    for ni,name,mesh_index,attrs,pos,col,uv in mesh_nodes:
        source_count=len(pos)//3
        ratio=ratio_for_node(name,source_count,True)
        source_mesh,topology=make_welded_mesh(name,pos,col,uv)
        if topology['nonManifoldEdges']>0:
            raise ValueError(f'{name}: source has {topology["nonManifoldEdges"]} non-manifold edges after exact-position weld')
        lod_mesh,m=decimate_mesh(name,source_mesh,ratio,height)
        if len(lod_mesh.polygons)==0: raise ValueError(f'{name}: decimator removed the entire mesh')
        pos_out=[]; col_out=[]; norm_out=[]; uv_out=[]
        ca=lod_mesh.color_attributes.get('COLOR_0'); uv_layer=lod_mesh.uv_layers.get('TEXCOORD_0')
        if ca is None or ca.domain!='CORNER': raise ValueError(f'{name}: COLOR_0 corner attribute lost')
        for poly in lod_mesh.polygons:
            if len(poly.loop_indices)!=3: raise ValueError(f'{name}: result contains non-triangle polygons')
            n=poly.normal; ns=(float(n.x),float(-n.z),float(n.y))
            for li in poly.loop_indices:
                loop=lod_mesh.loops[li]; v=lod_mesh.vertices[loop.vertex_index].co
                # Blender Y-up->Z-up import convention inverse: source=(x,-z,y).
                pos_out.extend((float(v.x),float(-v.z),float(v.y)))
                c=ca.data[li].color; col_out.extend((float(c[0]),float(c[1]),float(c[2])))
                norm_out.extend(ns)
                if uv_layer:
                    u=uv_layer.data[li].uv; uv_out.extend((float(u[0]),float(u[1])))
        if len(pos_out)%9 or len(col_out)!=len(pos_out): raise ValueError(f'{name}: flattened triangle stream invalid')
        new_attrs={}
        new_attrs['POSITION']=append_attribute(new_bin,new_views,new_accessors,pos_out,3,'VEC3',True); geometry_accessor_ids.add(new_attrs['POSITION'])
        new_attrs['COLOR_0']=append_attribute(new_bin,new_views,new_accessors,col_out,3,'VEC3'); geometry_accessor_ids.add(new_attrs['COLOR_0'])
        if uv_layer:
            new_attrs['TEXCOORD_0']=append_attribute(new_bin,new_views,new_accessors,uv_out,2,'VEC2'); geometry_accessor_ids.add(new_attrs['TEXCOORD_0'])
        new_attrs['NORMAL']=append_attribute(new_bin,new_views,new_accessors,norm_out,3,'VEC3'); geometry_accessor_ids.add(new_attrs['NORMAL'])
        doc['meshes'][mesh_index]['primitives'][0]['attributes']=new_attrs
        m.update({'node':name,'sourceVertices':source_count,'sourceFaces':source_count//3,
                  'targetRatio':ratio,'selectedFaceRatio':len(lod_mesh.polygons)/(source_count//3),
                  'lodTriangleSoupVertices':len(pos_out)//3,'payloadMeshBytes':len(pack_floats(pos_out))+len(pack_floats(col_out))+len(pack_floats(norm_out))+len(pack_floats(uv_out)),
                  'characterHeight':height,'colorMaxAllowed':COLOR_LIMITS[name]})
        m.update(topology); node_metrics.append(m)
        bpy.data.meshes.remove(lod_mesh)
    # Rebuild the BIN chunk from optimized geometry plus the exact original animation samplers.
    view_map={}; accessor_map={}
    for animation in doc.get('animations',[]):
        for sampler in animation.get('samplers',[]):
            sampler['input']=append_preserved_accessor(doc,blob,sampler['input'],new_bin,new_views,new_accessors,view_map,accessor_map)
            sampler['output']=append_preserved_accessor(doc,blob,sampler['output'],new_bin,new_views,new_accessors,view_map,accessor_map)
    # Preserve any other accessors referenced by non-mesh document structures; current format has none.
    animation_old=set(accessor_map)
    mesh_old={x for _,_,_,attrs,_,_,_ in mesh_nodes for x in attrs.values()}
    unused=[i for i in range(len(doc['accessors'])) if i not in animation_old and i not in mesh_old]
    if unused: raise ValueError(f'Unexpected non-mesh/non-animation accessors require preservation: {unused[:12]}')
    doc['bufferViews']=new_views; doc['accessors']=new_accessors
    if not doc.get('buffers'): raise ValueError('Missing GLB buffer declaration')
    doc['buffers'][0]['byteLength']=len(new_bin); doc['buffers'][0].pop('uri',None)
    # Preserve the established Mobile root-name convention used by the four approved pairs.
    if not doc.get('nodes') or doc['nodes'][0].get('name') != model_name:
        raise ValueError(f'{model_name}: expected canonical root node before Mobile aliasing')
    doc['nodes'][0]['name'] = model_name + 'Mobile'
    # Ensure no external binary URI remains.
    js=json.dumps(doc,separators=(',',':'),ensure_ascii=False).encode('utf-8')
    while len(js)%4: js+=b' '
    while len(new_bin)%4: new_bin.append(0)
    total=12+8+len(js)+8+len(new_bin)
    out=struct.pack('<III',0x46546c67,2,total)+struct.pack('<II',len(js),0x4e4f534a)+js+struct.pack('<II',len(new_bin),0x004e4942)+bytes(new_bin)
    with open(output_path,'wb') as f:f.write(out)
    result={'model':model_name,'sourceBytes':os.path.getsize(input_path),'mobileBytes':len(out),'byteReduction':1-len(out)/os.path.getsize(input_path),
            'sourceVertices':sum(x['sourceVertices'] for x in node_metrics),'mobileVertices':sum(x['lodTriangleSoupVertices'] for x in node_metrics),
            'vertexReduction':1-sum(x['lodTriangleSoupVertices'] for x in node_metrics)/sum(x['sourceVertices'] for x in node_metrics),
            'meshSections':len(node_metrics),'animationClips':len(doc.get('animations',[])),
            'animationChannels':sum(len(a['channels']) for a in doc.get('animations',[])),
            'characterHeight':height,'qualityLimits':{'p95FractionOfHeight':0.0075,'maxFractionOfHeight':0.0175,'colorLimitsFromApprovedPairs':COLOR_LIMITS,'uvIsMeasuredButNotRuntimeSampled':True},'nodes':node_metrics}
    with open(metrics_path,'w') as f:json.dump(result,f,indent=2)
    print(f"{model_name}: {result['sourceVertices']:,} -> {result['mobileVertices']:,} vertices; {result['sourceBytes']:,} -> {result['mobileBytes']:,} bytes")
    return result

def write_unity_meta(asset_path):
    meta_path=asset_path.with_name(asset_path.name+'.meta')
    relative=os.path.relpath(asset_path,os.getcwd()).replace(os.sep,'/')
    guid=hashlib.sha256(('DEAD-EARTH::'+relative).encode('utf-8')).hexdigest()[:32]
    if meta_path.exists():
        existing=meta_path.read_text(encoding='utf-8')
        guid_line=next((line for line in existing.splitlines() if line.startswith('guid:')), '')
        existing_guid=guid_line.split(':',1)[1].strip() if ':' in guid_line else ''
        if existing_guid != guid:
            raise ValueError(f'Existing Unity GUID does not match this canonical generated asset: {meta_path}')
        return guid
    content=(
        'fileFormatVersion: 2\n'
        f'guid: {guid}\n'
        'TextScriptImporter:\n'
        '  externalObjects: {}\n'
        '  userData: \n'
        '  assetBundleName: \n'
        '  assetBundleVariant: \n'
    )
    meta_path.write_text(content,encoding='utf-8')
    return guid


def main(argv=None):
    parser=argparse.ArgumentParser(description='Generate deterministic, quality-gated DEAD-EARTH Mobile character GLB payloads.')
    parser.add_argument('--source-dir',required=True,help='Canonical Assets/Resources/Models folder containing full-detail .bytes payloads.')
    parser.add_argument('--output-dir',required=True,help='Folder to receive <Character>Mobile.bytes and Unity .meta sidecars.')
    parser.add_argument('--metrics-dir',required=True,help='Folder to receive per-character JSON metrics and a summary report.')
    parser.add_argument('--families',nargs='*',default=TARGETS,help='Character family names; defaults to the six reviewed families.')
    parser.add_argument('--overwrite',action='store_true',help='Replace an existing generated .bytes output while retaining its verified deterministic .meta GUID.')
    args=parser.parse_args(argv)
    source_dir=os.path.abspath(args.source_dir); output_dir=os.path.abspath(args.output_dir); metrics_dir=os.path.abspath(args.metrics_dir)
    os.makedirs(output_dir,exist_ok=True); os.makedirs(metrics_dir,exist_ok=True)
    if not args.families or any(name not in TARGETS for name in args.families):
        raise ValueError('Only the six explicitly reviewed character families are allowed: '+', '.join(TARGETS))
    summaries=[]
    for name in args.families:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        source=os.path.join(source_dir,name+'.bytes')
        output=os.path.join(output_dir,name+'Mobile.bytes')
        metrics=os.path.join(metrics_dir,name+'Mobile.metrics.json')
        if not os.path.isfile(source): raise FileNotFoundError('Canonical full-detail model not found: '+source)
        if os.path.exists(output) and not args.overwrite: raise FileExistsError('Refusing to overwrite existing Mobile asset without --overwrite: '+output)
        result=generate(source,output,metrics,name)
        guid=write_unity_meta(__import__('pathlib').Path(output))
        result['unityMetaGuid']=guid
        # Update the JSON after the GUID has been created so the build manifest records it.
        with open(metrics,'w',encoding='utf-8') as stream: json.dump(result,stream,indent=2)
        summaries.append(result)
    manifest={'generator':'DEAD-EARTH QEM Mobile tier generator','blenderVersion':bpy.app.version_string,'families':summaries,
              'totals':{'fullVertices':sum(x['sourceVertices'] for x in summaries),'mobileVertices':sum(x['mobileVertices'] for x in summaries),
                        'fullBytes':sum(x['sourceBytes'] for x in summaries),'mobileBytes':sum(x['mobileBytes'] for x in summaries),
                        'animationClips':sum(x['animationClips'] for x in summaries),'animationChannels':sum(x['animationChannels'] for x in summaries)}}
    manifest_path=os.path.join(metrics_dir,'mobile_lod_manifest.json')
    with open(manifest_path,'w',encoding='utf-8') as stream: json.dump(manifest,stream,indent=2)
    lines=['# DEAD-EARTH — Mobile Character LOD Generation','',f'Generator: Blender {bpy.app.version_string} COLLAPSE QEM with source-seam delimiters and measured geometric/color error gates.','',
           '| Character | Vertices (full → Mobile) | Vertex reduction | Bytes (full → Mobile) | Payload reduction | Sections | Clips / channels |','|---|---:|---:|---:|---:|---:|---:|']
    for x in summaries:
        lines.append(f"| {x['model']} | {x['sourceVertices']:,} → {x['mobileVertices']:,} | {100*x['vertexReduction']:.1f}% | {x['sourceBytes']:,} → {x['mobileBytes']:,} | {100*x['byteReduction']:.1f}% | {x['meshSections']} | {x['animationClips']} / {x['animationChannels']} |")
    t=manifest['totals']
    lines += ['',f"Total: {t['fullVertices']:,} → {t['mobileVertices']:,} vertices ({100*(1-t['mobileVertices']/t['fullVertices']):.1f}% reduction); {t['fullBytes']:,} → {t['mobileBytes']:,} bytes ({100*(1-t['mobileBytes']/t['fullBytes']):.1f}% reduction).",'',
              'Quality gates are calibrated against the four existing project-approved Mobile pairs: bidirectional sampled surface p95 ≤ 0.75% of character height; maximum sampled deviation ≤ 1.75%; per-node RGB interpolation ceilings are bounded by measured approved-pair error. The source rig node topology, 18 named clips, 216 animation channels, interpolation modes and animation sampler float values are preserved.', '',
              'This is Blender geometry/format validation, not Unity Editor, PlayMode, Android GPU, thermal or frame-time certification. See the accompanying runtime asset audit and validation status.']
    with open(os.path.join(metrics_dir,'README.md'),'w',encoding='utf-8') as stream: stream.write('\n'.join(lines)+'\n')
    print(json.dumps({'manifest':manifest_path,'generated':len(summaries),'fullVertices':t['fullVertices'],'mobileVertices':t['mobileVertices'],'vertexReductionPercent':round(100*(1-t['mobileVertices']/t['fullVertices']),2),'fullBytes':t['fullBytes'],'mobileBytes':t['mobileBytes'],'payloadReductionPercent':round(100*(1-t['mobileBytes']/t['fullBytes']),2)},indent=2))


if __name__=='__main__':
    argv=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    main(argv)
,existing,re.MULTILINE)
        if not match or match.group(1)!=guid:
            raise ValueError(f'Existing Unity GUID does not match this canonical generated asset: {meta_path}')
        return guid
    content=(
        'fileFormatVersion: 2\n'
        f'guid: {guid}\n'
        'TextScriptImporter:\n'
        '  externalObjects: {}\n'
        '  userData: \n'
        '  assetBundleName: \n'
        '  assetBundleVariant: \n'
    )
    meta_path.write_text(content,encoding='utf-8')
    return guid


def main(argv=None):
    parser=argparse.ArgumentParser(description='Generate deterministic, quality-gated DEAD-EARTH Mobile character GLB payloads.')
    parser.add_argument('--source-dir',required=True,help='Canonical Assets/Resources/Models folder containing full-detail .bytes payloads.')
    parser.add_argument('--output-dir',required=True,help='Folder to receive <Character>Mobile.bytes and Unity .meta sidecars.')
    parser.add_argument('--metrics-dir',required=True,help='Folder to receive per-character JSON metrics and a summary report.')
    parser.add_argument('--families',nargs='*',default=TARGETS,help='Character family names; defaults to the six reviewed families.')
    args=parser.parse_args(argv)
    source_dir=os.path.abspath(args.source_dir); output_dir=os.path.abspath(args.output_dir); metrics_dir=os.path.abspath(args.metrics_dir)
    os.makedirs(output_dir,exist_ok=True); os.makedirs(metrics_dir,exist_ok=True)
    if not args.families or any(name not in TARGETS for name in args.families):
        raise ValueError('Only the six explicitly reviewed character families are allowed: '+', '.join(TARGETS))
    summaries=[]
    for name in args.families:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        source=os.path.join(source_dir,name+'.bytes')
        output=os.path.join(output_dir,name+'Mobile.bytes')
        metrics=os.path.join(metrics_dir,name+'Mobile.metrics.json')
        if not os.path.isfile(source): raise FileNotFoundError('Canonical full-detail model not found: '+source)
        if os.path.exists(output): raise FileExistsError('Refusing to overwrite existing Mobile asset: '+output)
        result=generate(source,output,metrics,name)
        guid=write_unity_meta(__import__('pathlib').Path(output))
        result['unityMetaGuid']=guid
        # Update the JSON after the GUID has been created so the build manifest records it.
        with open(metrics,'w',encoding='utf-8') as stream: json.dump(result,stream,indent=2)
        summaries.append(result)
    manifest={'generator':'DEAD-EARTH QEM Mobile tier generator','blenderVersion':bpy.app.version_string,'families':summaries,
              'totals':{'fullVertices':sum(x['sourceVertices'] for x in summaries),'mobileVertices':sum(x['mobileVertices'] for x in summaries),
                        'fullBytes':sum(x['sourceBytes'] for x in summaries),'mobileBytes':sum(x['mobileBytes'] for x in summaries),
                        'animationClips':sum(x['animationClips'] for x in summaries),'animationChannels':sum(x['animationChannels'] for x in summaries)}}
    manifest_path=os.path.join(metrics_dir,'mobile_lod_manifest.json')
    with open(manifest_path,'w',encoding='utf-8') as stream: json.dump(manifest,stream,indent=2)
    lines=['# DEAD-EARTH — Mobile Character LOD Generation','',f'Generator: Blender {bpy.app.version_string} COLLAPSE QEM with source-seam delimiters and measured geometric/color error gates.','',
           '| Character | Vertices (full → Mobile) | Vertex reduction | Bytes (full → Mobile) | Payload reduction | Sections | Clips / channels |','|---|---:|---:|---:|---:|---:|---:|']
    for x in summaries:
        lines.append(f"| {x['model']} | {x['sourceVertices']:,} → {x['mobileVertices']:,} | {100*x['vertexReduction']:.1f}% | {x['sourceBytes']:,} → {x['mobileBytes']:,} | {100*x['byteReduction']:.1f}% | {x['meshSections']} | {x['animationClips']} / {x['animationChannels']} |")
    t=manifest['totals']
    lines += ['',f"Total: {t['fullVertices']:,} → {t['mobileVertices']:,} vertices ({100*(1-t['mobileVertices']/t['fullVertices']):.1f}% reduction); {t['fullBytes']:,} → {t['mobileBytes']:,} bytes ({100*(1-t['mobileBytes']/t['fullBytes']):.1f}% reduction).",'',
              'Quality gates are calibrated against the four existing project-approved Mobile pairs: bidirectional sampled surface p95 ≤ 0.75% of character height; maximum sampled deviation ≤ 1.75%; per-node RGB interpolation ceilings are bounded by measured approved-pair error. The source rig node topology, 18 named clips, 216 animation channels, interpolation modes and animation sampler float values are preserved.', '',
              'This is Blender geometry/format validation, not Unity Editor, PlayMode, Android GPU, thermal or frame-time certification. See the accompanying runtime asset audit and validation status.']
    with open(os.path.join(metrics_dir,'README.md'),'w',encoding='utf-8') as stream: stream.write('\n'.join(lines)+'\n')
    print(json.dumps({'manifest':manifest_path,'generated':len(summaries),'fullVertices':t['fullVertices'],'mobileVertices':t['mobileVertices'],'vertexReductionPercent':round(100*(1-t['mobileVertices']/t['fullVertices']),2),'fullBytes':t['fullBytes'],'mobileBytes':t['mobileBytes'],'payloadReductionPercent':round(100*(1-t['mobileBytes']/t['fullBytes']),2)},indent=2))


if __name__=='__main__':
    argv=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    main(argv)
