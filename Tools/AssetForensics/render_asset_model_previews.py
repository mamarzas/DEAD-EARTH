#!/usr/bin/env python3
"""Blender background preview renderer for archived asset models.
Extracts ZIPs recursively with path/link/size guards, renders isolated studio previews,
and produces a labelled contact sheet. No source package is modified or executed.
"""
from pathlib import Path, PurePosixPath
import argparse, json, os, re, shutil, subprocess, tempfile, zipfile

MAX_DEPTH=4
MAX_ENTRY=2*1024**3
MAX_TOTAL=8*1024**3
SUPPORTED={".glb",".gltf",".fbx",".obj",".ply",".usd",".usda",".usdc",".usdz"}

def safe_name(n):
    n=n.replace("\\","/")
    p=PurePosixPath(n)
    return bool(n) and not n.startswith("/") and not re.match(r"^[A-Za-z]:",n) and all(x not in ("..","") for x in p.parts)

def extract_zip(zpath, dest, depth, budget, seen):
    if depth>MAX_DEPTH: return
    try:
        with zipfile.ZipFile(zpath) as z:
            for info in z.infolist():
                n=info.filename
                if info.is_dir(): continue
                mode=(info.external_attr>>16)&0xffff
                if not safe_name(n) or (mode&0o170000)==0o120000 or (info.flag_bits&1): continue
                if info.file_size>MAX_ENTRY or budget[0]+info.file_size>MAX_TOTAL: continue
                target=dest / f"level_{depth}" / Path(*PurePosixPath(n).parts)
                target.parent.mkdir(parents=True,exist_ok=True)
                try:
                    with z.open(info) as src, target.open("wb") as out:
                        total=0
                        while True:
                            chunk=src.read(1024*1024)
                            if not chunk: break
                            total+=len(chunk); budget[0]+=len(chunk)
                            if total>info.file_size or budget[0]>MAX_TOTAL: raise ValueError("size cap")
                            out.write(chunk)
                    if total!=info.file_size: raise ValueError("length mismatch")
                    seen.append(target)
                    with target.open("rb") as f: magic=f.read(4)
                    if target.suffix.lower()==".zip" or magic.startswith(b"PK"):
                        extract_zip(target,target.parent/(target.stem+"_nested"),depth+1,budget,seen)
                except Exception:
                    target.unlink(missing_ok=True)
    except Exception:
        return

def blender_script(path):
    return r'''
import bpy, sys, json, math, os
from mathutils import Vector
args=sys.argv[sys.argv.index("--")+1:]
model_path=args[0]; out_path=args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
ext=os.path.splitext(model_path)[1].lower()
ok=False; err=None
try:
    if ext in (".glb",".gltf"): bpy.ops.import_scene.gltf(filepath=model_path)
    elif ext==".fbx": bpy.ops.import_scene.fbx(filepath=model_path, use_custom_normals=True)
    elif ext==".obj":
        if hasattr(bpy.ops.wm,"obj_import"): bpy.ops.wm.obj_import(filepath=model_path)
        else: bpy.ops.import_scene.obj(filepath=model_path)
    elif ext==".ply": bpy.ops.wm.ply_import(filepath=model_path)
    elif ext in (".usd",".usda",".usdc",".usdz"): bpy.ops.wm.usd_import(filepath=model_path)
    else: raise RuntimeError("unsupported format")
    ok=True
except Exception as e:
    err=str(e)[:400]
mesh_objs=[o for o in bpy.context.scene.objects if o.type=="MESH"]
if not mesh_objs: ok=False; err=err or "No mesh objects imported"
if not ok:
    print("DE_REPORT="+json.dumps({"source":model_path,"status":"IMPORT_FAILED","error":err}))
    raise SystemExit(0)
deps=bpy.context.evaluated_depsgraph_get()
points=[]; verts=0; tris=0; mats=set()
for obj in mesh_objs:
    verts+=len(obj.data.vertices)
    tris+=sum(max(0,len(p.vertices)-2) for p in obj.data.polygons)
    for m in obj.data.materials:
        if m: mats.add(m.name)
    for co in obj.bound_box:
        points.append(obj.matrix_world @ Vector(co))
if not points: raise SystemExit(0)
mn=Vector((min(p.x for p in points),min(p.y for p in points),min(p.z for p in points)))
mx=Vector((max(p.x for p in points),max(p.y for p in points),max(p.z for p in points)))
center=(mn+mx)*0.5; dims=mx-mn; maxdim=max(dims)
if maxdim<=0: maxdim=1.0
scene=bpy.context.scene
scene.render.engine="BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys() else "BLENDER_EEVEE"
scene.render.resolution_x=512; scene.render.resolution_y=512; scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"; scene.render.film_transparent=False
scene.render.image_settings.color_mode="RGBA"
scene.view_settings.view_transform="AgX" if "AgX" in bpy.types.ColorManagedViewSettings.bl_rna.properties["view_transform"].enum_items.keys() else "Standard"
world=bpy.data.worlds.new("DE_AuditWorld"); world.use_nodes=True; world.node_tree.nodes["Background"].inputs[0].default_value=(0.12,0.13,0.14,1); world.node_tree.nodes["Background"].inputs[1].default_value=0.8
scene.world=world
mat=bpy.data.materials.new("DE_AuditGround"); mat.diffuse_color=(0.20,0.21,0.22,1); mat.use_nodes=True
plane_size=maxdim*4
bpy.ops.mesh.primitive_plane_add(size=plane_size, location=(center.x,center.y,mn.z-maxdim*0.015))
plane=bpy.context.object; plane.name="AUDIT_GROUND"; plane.data.materials.append(mat)
def area(name,loc,power,size):
    data=bpy.data.lights.new(name,"AREA"); data.energy=power; data.shape="DISK"; data.size=size
    obj=bpy.data.objects.new(name,data); scene.collection.objects.link(obj); obj.location=center+Vector(loc)*maxdim
    obj.rotation_euler=(center-obj.location).to_track_quat("-Z","Y").to_euler()
area("Key",(1.6,-2.0,2.4),max(900,maxdim*maxdim*180),maxdim*2.0)
area("Fill",(-2.0,-0.5,1.3),max(400,maxdim*maxdim*90),maxdim*2.5)
area("Rim",(0.2,2.0,1.8),max(650,maxdim*maxdim*130),maxdim*1.6)
camdata=bpy.data.cameras.new("DE_AuditCamera"); cam=bpy.data.objects.new("DE_AuditCamera",camdata); scene.collection.objects.link(cam)
direction=Vector((1.8,-2.6,1.5)).normalized(); distance=maxdim*3.2+0.01
cam.location=center+direction*distance; cam.rotation_euler=(center-cam.location).to_track_quat("-Z","Y").to_euler()
camdata.type="ORTHO"; camdata.ortho_scale=max(maxdim*1.45,0.5); scene.camera=cam
scene.render.filepath=out_path
scene.render.image_settings.color_mode="RGBA"
scene.camera.data.lens=50
# The model is shown as supplied; no retopology, texture correction or grading is applied.
bpy.ops.render.render(write_still=True)
print("DE_REPORT="+json.dumps({"source":model_path,"status":"RENDERED","preview":out_path,
 "meshObjects":len(mesh_objs),"vertices":verts,"triangles":tris,"materialNames":sorted(mats),
 "boundsMin":[mn.x,mn.y,mn.z],"boundsMax":[mx.x,mx.y,mx.z],"dimensions":[dims.x,dims.y,dims.z]}))
'''

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--source",type=Path,default=Path("SourceAssets"))
    ap.add_argument("--out",type=Path,default=Path("audit-output/previews"))
    args=ap.parse_args(); src=args.source.resolve(); out=args.out.resolve(); out.mkdir(parents=True,exist_ok=True)
    blender=shutil.which("blender")
    if not blender: raise SystemExit("blender executable not found")
    results=[]; seen=[]
    with tempfile.TemporaryDirectory(prefix="de-preview-extract-") as td:
        tmp=Path(td); budget=[0]
        for z in sorted(src.rglob("*.zip")):
            pack=tmp/(z.stem+"_"+str(len(seen)))
            extract_zip(z,pack,1,budget,seen)
        models=[]
        for p in sorted(list(src.rglob("*"))+seen):
            if p.is_file() and p.suffix.lower() in SUPPORTED:
                if p not in models: models.append(p)
        for i,p in enumerate(models):
            name=re.sub(r"[^A-Za-z0-9._-]+","_",p.name)
            preview=out/f"{i:02d}_{name}.png"
            py=tmp/"render_one.py"; py.write_text(blender_script(p),encoding="utf-8")
            cmd=[blender,"--background","--factory-startup","--python",str(py),"--","{}".format(p),str(preview)]
            proc=subprocess.run(cmd,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,timeout=240)
            marker=[x.split("DE_REPORT=",1)[1] for x in proc.stdout.splitlines() if "DE_REPORT=" in x]
            if marker:
                try: results.append(json.loads(marker[-1]))
                except Exception: results.append({"source":str(p),"status":"PARSE_RESULT_FAILED"})
            else:
                results.append({"source":str(p),"status":"BLENDER_FAILED","exitCode":proc.returncode,"tail":proc.stdout[-1200:]})
    (out/"visual_preview_report.json").write_text(json.dumps(results,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    # Build contact sheet for rendered images.
    try:
        from PIL import Image, ImageDraw
        imgs=[]
        for p in sorted(out.glob("*.png")):
            im=Image.open(p).convert("RGB"); im.thumbnail((300,300))
            imgs.append((p.name,im.copy()))
        cols=4; cellw=320; cellh=350; rows=(len(imgs)+cols-1)//cols
        sheet=Image.new("RGB",(cols*cellw,rows*cellh),(36,38,40)); draw=ImageDraw.Draw(sheet)
        for i,(name,im) in enumerate(imgs):
            x=(i%cols)*cellw+(cellw-im.width)//2; y=(i//cols)*cellh+8
            sheet.paste(im,(x,y)); draw.text(((i%cols)*cellw+8,(i//cols)*cellh+316),name[:48],fill=(235,235,235))
        sheet.save(out/"asset_model_contact_sheet.jpg",quality=90)
    except Exception as e:
        (out/"contact_sheet_error.txt").write_text(str(e),encoding="utf-8")
    print(json.dumps({"rendered":sum(x.get("status")=="RENDERED" for x in results),
      "failed":sum(x.get("status")!="RENDERED" for x in results),"results":results},ensure_ascii=False))
if __name__=="__main__": main()
