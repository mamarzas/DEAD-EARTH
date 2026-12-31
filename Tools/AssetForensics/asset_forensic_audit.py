#!/usr/bin/env python3
"""Non-destructive forensic inventory for DEAD-EARTH asset intake."""
from __future__ import annotations
import argparse, csv, hashlib, io, json, re, struct, tempfile, zipfile
from collections import Counter, defaultdict
from pathlib import Path, PurePosixPath
from typing import Any
try:
    from PIL import Image
except Exception:
    Image = None
try:
    from pxr import Usd, UsdGeom
except Exception:
    Usd = UsdGeom = None

MAX_PACKAGE_EXPANDED = 8 * 1024**3
MAX_ENTRY_EXPANDED = 2 * 1024**3
MAX_ENTRIES = 100_000
MAX_NESTING = 4
CHUNK = 1024 * 1024
EXT = {".glb":"glb",".gltf":"gltf",".usdz":"usdz",".usd":"usd",".usda":"usda",".usdc":"usdc",
       ".fbx":"fbx",".obj":"obj",".mtl":"mtl",".blend":"blend",".stl":"stl",
       ".png":"image",".jpg":"image",".jpeg":"image",".tga":"image",".tif":"image",".tiff":"image",
       ".exr":"image",".hdr":"image",".bmp":"image",".zip":"zip"}

def sha256_file(p: Path) -> str:
    h=hashlib.sha256()
    with p.open("rb") as f:
        for b in iter(lambda:f.read(CHUNK),b""): h.update(b)
    return h.hexdigest()

def safe_member_name(name: str) -> bool:
    n=name.replace("\\","/")
    p=PurePosixPath(n)
    return bool(n) and not n.startswith("/") and not re.match(r"^[A-Za-z]:",n) and all(x not in ("..","") for x in p.parts)

def image_info(data: bytes | Path) -> dict[str,Any]:
    if Image is None: return {"status":"Pillow unavailable"}
    try:
        im=Image.open(io.BytesIO(data) if isinstance(data,bytes) else data)
        return {"width":int(im.width),"height":int(im.height),"format":im.format,"mode":im.mode}
    except Exception as e: return {"error":str(e)[:180]}

def read_gltf(path: Path):
    """Read glTF JSON or a structurally bounded GLB 2.0 container."""
    raw=path.read_bytes()
    if raw[:4]==b"glTF":
        if len(raw)<20: raise ValueError("truncated GLB header")
        magic,version,total=struct.unpack_from("<4sII",raw,0)
        if magic!=b"glTF" or version!=2: raise ValueError(f"unsupported GLB magic/version: {magic!r}/{version}")
        if total!=len(raw): raise ValueError(f"GLB declared length {total} does not match file length {len(raw)}")
        if total<20 or total%4: raise ValueError(f"invalid GLB total length/alignment: {total}")
        offset=12; doc=None; binary=None; chunk_index=0
        while offset<total:
            if offset+8>total: raise ValueError("truncated GLB chunk header")
            size,kind=struct.unpack_from("<I4s",raw,offset); offset+=8
            if size%4: raise ValueError(f"GLB chunk length is not 4-byte aligned: {size}")
            end=offset+size
            if end<offset or end>total: raise ValueError("GLB chunk exceeds declared container boundary")
            chunk=raw[offset:end]; offset=end
            if chunk_index==0 and kind!=b"JSON": raise ValueError("first GLB chunk must be JSON")
            if kind==b"JSON":
                if doc is not None: raise ValueError("GLB contains multiple JSON chunks")
                try: doc=json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\0"))
                except (UnicodeDecodeError,json.JSONDecodeError) as exc: raise ValueError(f"invalid GLB JSON chunk: {exc}") from exc
                if not isinstance(doc,dict): raise ValueError("GLB JSON root must be an object")
            elif kind==b"BIN\0":
                if binary is not None: raise ValueError("GLB contains multiple BIN chunks")
                binary=chunk
            chunk_index+=1
        if offset!=total: raise ValueError("GLB chunk table does not end at declared file boundary")
        if doc is None: raise ValueError("GLB has no JSON chunk")
        return doc,binary
    document=json.loads(raw.decode("utf-8"))
    if not isinstance(document,dict): raise ValueError("glTF JSON root must be an object")
    return document,None

def accessor_stats(doc:dict, idx:int) -> dict[str,Any]:
    try:
        a=doc["accessors"][idx]
        return {"count":int(a.get("count",0)),"type":a.get("type"),"componentType":a.get("componentType"),
                "min":a.get("min"),"max":a.get("max"),"normalized":bool(a.get("normalized",False))}
    except Exception: return {"count":0,"error":"invalid accessor"}

def gltf_image_info(doc:dict, binary:bytes|None, base:Path) -> list[dict[str,Any]]:
    out=[]; views=doc.get("bufferViews",[]); buffers=doc.get("buffers",[])
    for i,img in enumerate(doc.get("images",[])):
        name=img.get("name") or img.get("uri") or f"image_{i}"; raw=None; source=None
        if "uri" in img:
            uri=img["uri"]
            if uri.startswith("data:") and "," in uri:
                import base64
                try: raw=base64.b64decode(uri.split(",",1)[1]); source="embedded-data-uri"
                except Exception: pass
            else:
                q=(base / uri).resolve()
                if q.is_file():
                    out.append({"index":i,"name":name,"uri":uri,"source":"external","path":str(q),"resolution":image_info(q)})
                    continue
        elif "bufferView" in img:
            try:
                v=views[int(img["bufferView"])]; buf=binary; bi=int(v.get("buffer",0))
                if bi<len(buffers) and buffers[bi].get("uri"):
                    q=(base / buffers[bi]["uri"]).resolve()
                    if q.is_file(): buf=q.read_bytes()
                if buf is not None:
                    start=int(v.get("byteOffset",0)); raw=buf[start:start+int(v["byteLength"])]; source="bufferView"
            except Exception: pass
        row={"index":i,"name":name,"mimeType":img.get("mimeType"),"source":source or "unresolved"}
        if raw is not None: row["resolution"]=image_info(raw)
        out.append(row)
    return out

def inspect_gltf(path:Path, rel:str, hashes:dict, models:list) -> None:
    try:
        doc,binary=read_gltf(path); primitives=[]; uv_sets=Counter(); meshes=doc.get("meshes",[])
        vertices=triangles=normals=tangents=0; bad_uv=[]
        for mi,mesh in enumerate(meshes):
            for pi,prim in enumerate(mesh.get("primitives",[])):
                attrs=prim.get("attributes",{})
                pos=accessor_stats(doc,attrs["POSITION"]) if "POSITION" in attrs else {"count":0}
                v=int(pos.get("count",0)); vertices+=v
                ind=accessor_stats(doc,prim["indices"]) if "indices" in prim else {"count":v}
                n=int(ind.get("count",0)); mode=int(prim.get("mode",4))
                tri=(n//3 if mode==4 else max(0,n-2) if mode in (5,6) else 0); triangles+=tri
                uv_names=sorted(k for k in attrs if k.startswith("TEXCOORD_"))
                for k in uv_names:
                    uv_sets[k]+=1; uv=accessor_stats(doc,attrs[k])
                    if uv.get("count")!=v: bad_uv.append({"mesh":mi,"primitive":pi,"attribute":k,"uvCount":uv.get("count"),"positionCount":v})
                    mn,mx=uv.get("min"),uv.get("max")
                    if mn is not None and mx is not None and (min(mn)<-0.01 or max(mx)>1.01):
                        bad_uv.append({"mesh":mi,"primitive":pi,"attribute":k,"range":[mn,mx]})
                normals+=int("NORMAL" in attrs); tangents+=int("TANGENT" in attrs)
                primitives.append({"meshIndex":mi,"meshName":mesh.get("name"),"primitiveIndex":pi,"vertices":v,"triangles":tri,
                  "mode":mode,"indices":n if "indices" in prim else None,"materialIndex":prim.get("material"),
                  "attributes":sorted(attrs),"positionMin":pos.get("min"),"positionMax":pos.get("max")})
        tex=doc.get("textures",[]); imgs=gltf_image_info(doc,binary,path.parent)
        def teximg(ti):
            try:
                ti=int(ti); src=tex[ti].get("source")
                return {"textureIndex":ti,"imageIndex":src,"image":imgs[src] if src is not None and src<len(imgs) else None}
            except Exception: return None
        mats=[]
        for i,m in enumerate(doc.get("materials",[])):
            pbr=m.get("pbrMetallicRoughness",{})
            maps={"baseColor":pbr.get("baseColorTexture"),"metallicRoughness":pbr.get("metallicRoughnessTexture"),
                  "normal":m.get("normalTexture"),"occlusion":m.get("occlusionTexture"),"emissive":m.get("emissiveTexture")}
            mats.append({"index":i,"name":m.get("name"),"alphaMode":m.get("alphaMode","OPAQUE"),
              "doubleSided":bool(m.get("doubleSided",False)),"metallicFactor":pbr.get("metallicFactor",1.0),
              "roughnessFactor":pbr.get("roughnessFactor",1.0),
              "maps":{k:teximg(v.get("index")) if v else None for k,v in maps.items()}})
        nodes=doc.get("nodes",[])
        skins=doc.get("skins",[])
        joints=[len(s.get("joints",[])) for s in skins]
        skin_details=[]
        for si,skin in enumerate(skins):
            joint_indices=skin.get("joints",[])
            joint_names=[]
            for ni in joint_indices:
                joint_names.append(nodes[ni].get("name") if isinstance(ni,int) and 0<=ni<len(nodes) and isinstance(nodes[ni],dict) else None)
            ibm=accessor_stats(doc,skin["inverseBindMatrices"]) if "inverseBindMatrices" in skin else None
            skeleton_index=skin.get("skeleton")
            skin_details.append({"index":si,"name":skin.get("name"),"jointCount":len(joint_indices),
                "jointNodeIndices":joint_indices,"jointNodeNames":joint_names,
                "skeletonNodeIndex":skeleton_index,
                "skeletonNodeName":nodes[skeleton_index].get("name") if isinstance(skeleton_index,int) and 0<=skeleton_index<len(nodes) and isinstance(nodes[skeleton_index],dict) else None,
                "inverseBindMatrices":ibm,
                "inverseBindMatricesCountMatchesJoints":bool(ibm and ibm.get("count")==len(joint_indices) and ibm.get("type")=="MAT4")})
        primitive_skin=[]
        skinning_issues=[]
        for mi,mesh in enumerate(meshes):
            for pi,prim in enumerate(mesh.get("primitives",[])):
                attrs=prim.get("attributes",{})
                joint_sets=sorted(k for k in attrs if re.fullmatch(r"JOINTS_\\d+",k))
                weight_sets=sorted(k for k in attrs if re.fullmatch(r"WEIGHTS_\\d+",k))
                joint_suffixes={k.split("_",1)[1] for k in joint_sets}
                weight_suffixes={k.split("_",1)[1] for k in weight_sets}
                paired=sorted(joint_suffixes & weight_suffixes)
                row={"meshIndex":mi,"meshName":mesh.get("name"),"primitiveIndex":pi,
                     "jointAttributes":{k:accessor_stats(doc,attrs[k]) for k in joint_sets},
                     "weightAttributes":{k:accessor_stats(doc,attrs[k]) for k in weight_sets},
                     "pairedInfluenceSets":paired,
                     "missingWeightSets":sorted(joint_suffixes-weight_suffixes),
                     "missingJointSets":sorted(weight_suffixes-joint_suffixes)}
                if row["missingWeightSets"] or row["missingJointSets"]:
                    skinning_issues.append({"meshIndex":mi,"primitiveIndex":pi,
                        "missingWeightSets":row["missingWeightSets"],"missingJointSets":row["missingJointSets"]})
                primitive_skin.append(row)
        animations=doc.get("animations",[])
        anims=[a.get("name") or f"animation_{i}" for i,a in enumerate(animations)]
        animation_details=[]
        for ai,animation in enumerate(animations):
            sampler_details=[]
            for sampler in animation.get("samplers",[]):
                input_stats=accessor_stats(doc,sampler["input"]) if isinstance(sampler.get("input"),int) else None
                minimum=input_stats.get("min") if input_stats else None
                maximum=input_stats.get("max") if input_stats else None
                duration=(float(maximum[0])-float(minimum[0])) if isinstance(minimum,list) and isinstance(maximum,list) and minimum and maximum else None
                sampler_details.append({"input":input_stats,"output":accessor_stats(doc,sampler["output"]) if isinstance(sampler.get("output"),int) else None,
                    "interpolation":sampler.get("interpolation","LINEAR"),"durationSeconds":duration})
            channel_details=[]
            for channel in animation.get("channels",[]):
                target=channel.get("target",{})
                ni=target.get("node")
                channel_details.append({"sampler":channel.get("sampler"),"nodeIndex":ni,
                    "nodeName":nodes[ni].get("name") if isinstance(ni,int) and 0<=ni<len(nodes) and isinstance(nodes[ni],dict) else None,
                    "path":target.get("path")})
            animation_details.append({"index":ai,"name":anims[ai],"samplers":sampler_details,
                "channels":channel_details,"channelCount":len(channel_details)})
        morph_target_counts=[sum(len(prim.get("targets",[])) for prim in mesh.get("primitives",[])) for mesh in meshes]
        models.append({"path":rel,"format":"GLB" if path.suffix.lower()==".glb" else "glTF","sha256":sha256_file(path),
          "bytes":path.stat().st_size,"sceneCount":len(doc.get("scenes",[])),"nodeCount":len(nodes),
          "meshCount":len(meshes),"primitiveCount":len(primitives),"vertexCount":vertices,"triangleCount":triangles,
          "materialCount":len(mats),"materials":mats,"imageCount":len(imgs),"images":imgs,
          "uvSetPrimitiveCounts":dict(uv_sets),"uvIssues":bad_uv,"normalPrimitiveCount":normals,
          "tangentPrimitiveCount":tangents,"skinCount":len(skins),"skinJointCounts":joints,
          "skinDetails":skin_details,"primitiveSkinAttributes":primitive_skin,"skinningIssues":skinning_issues,
          "morphTargetCountsByMesh":morph_target_counts,
          "animationCount":len(anims),"animations":anims,"animationDetails":animation_details,"primitives":primitives,
          "extensionsUsed":doc.get("extensionsUsed",[]),"extensionsRequired":doc.get("extensionsRequired",[]),
          "bufferBytes":sum(int(x.get("byteLength",0)) for x in doc.get("buffers",[])),
          "boundsNote":"Accessor-local POSITION bounds only; scene transforms, world-axis orientation, humanoid Avatar mapping and measured joint deformation require DCC/Unity review.",
          "skinningValidationNote":"JOINTS_n/WEIGHTS_n presence and accessor declarations are inventoried; vertex-level weight normalization, maximum non-zero influences and bind-pose deformation are not numerically certified by this static audit."})
    except Exception as e:
        models.append({"path":rel,"format":path.suffix.upper().lstrip("."),"status":"PARSE_FAILED",
          "error":str(e)[:500],"bytes":path.stat().st_size})

def inspect_usdz(path:Path, rel:str, models:list) -> None:
    row={"path":rel,"format":"USDZ","bytes":path.stat().st_size,"sha256":sha256_file(path)}
    try:
        with zipfile.ZipFile(path) as z:
            infos=z.infolist(); row["memberCount"]=len(infos)
            row["members"]=[{"path":i.filename,"bytes":i.file_size,"compressedBytes":i.compress_size} for i in infos[:5000]]
            row["usdFiles"]=[i.filename for i in infos if Path(i.filename).suffix.lower() in (".usd",".usda",".usdc")]
        if Usd is not None:
            stage=Usd.Stage.Open(str(path)); meshes=[]
            if stage:
                for prim in stage.Traverse():
                    if prim.IsA(UsdGeom.Mesh):
                        m=UsdGeom.Mesh(prim); pts=m.GetPointsAttr().Get() or []
                        faces=m.GetFaceVertexCountsAttr().Get() or []
                        pv=UsdGeom.PrimvarsAPI(prim).FindPrimvarWithInheritance("st")
                        meshes.append({"path":str(prim.GetPath()),"points":len(pts),"faces":len(faces),
                          "triangles":sum(max(0,int(n)-2) for n in faces),"uvSt":bool(pv),
                          "uvInterpolation":str(pv.GetInterpolation()) if pv else None})
                row.update({"usdParsed":True,"meshCount":len(meshes),"meshes":meshes})
            else: row["usdParsed"]=False
        else: row["usdParsed"]="usd-core unavailable"
    except Exception as e: row["parseError"]=str(e)[:500]
    models.append(row)

def extract_archive(zippath:Path, rel:str, package:str, work:Path, depth:int, budget:dict,
                    hashes:dict, files:list, models:list, archives:list, errors:list) -> None:
    if depth>MAX_NESTING:
        errors.append(f"Nested ZIP depth exceeded: {rel}"); return
    try:
        with zipfile.ZipFile(zippath) as z:
            infos=z.infolist()
            entry={"package":package,"path":rel,"depth":depth,"memberCount":len(infos),
              "compressedBytes":zippath.stat().st_size,"declaredExpandedBytes":sum(i.file_size for i in infos),
              "status":"EXTRACTED","members":[]}
            archives.append(entry)
            if len(infos)>MAX_ENTRIES:
                entry["status"]="BLOCKED_ENTRY_COUNT"; errors.append(f"Too many ZIP members: {rel}"); return
            for info in infos:
                name=info.filename; valid=safe_member_name(name); mode=(info.external_attr>>16)&0xFFFF
                is_link=(mode & 0o170000)==0o120000
                mem={"path":name,"bytes":info.file_size,"compressedBytes":info.compress_size,
                  "crc32":f"{info.CRC:08x}","encrypted":bool(info.flag_bits&1),"safePath":valid,"symlink":is_link}
                entry["members"].append(mem)
                if info.is_dir(): continue
                if not valid or is_link or (info.flag_bits&1):
                    mem["status"]="BLOCKED_PATH_OR_LINK_OR_ENCRYPTION"; entry["status"]="PARTIAL_BLOCKED"; continue
                if info.file_size>MAX_ENTRY_EXPANDED or budget["expanded"]+info.file_size>MAX_PACKAGE_EXPANDED:
                    mem["status"]="SKIPPED_EXPANSION_LIMIT"; entry["status"]="PARTIAL_LIMIT"
                    errors.append(f"Expansion cap reached in {rel}!{name}"); continue
                dest=(work / f"pkg_{abs(hash(package))%1000000}" / f"depth_{depth}" / Path(*PurePosixPath(name.replace("\\","/")).parts))
                try:
                    dest.parent.mkdir(parents=True,exist_ok=True); h=hashlib.sha256(); written=0
                    with z.open(info,"r") as src, dest.open("wb") as out:
                        while True:
                            chunk=src.read(CHUNK)
                            if not chunk: break
                            written+=len(chunk); budget["expanded"]+=len(chunk)
                            if written>info.file_size or budget["expanded"]>MAX_PACKAGE_EXPANDED:
                                raise ValueError("expanded-size limit exceeded during extraction")
                            h.update(chunk); out.write(chunk)
                    if written!=info.file_size: raise ValueError("uncompressed byte count mismatch")
                    digest=h.hexdigest(); hashes[digest].append(f"{rel}!{name}")
                    subrel=f"{rel}!{name}"; suffix=Path(name).suffix.lower()
                    file_row={"package":package,"path":subrel,"name":Path(name).name,"extension":suffix,
                      "kind":EXT.get(suffix,"other"),"bytes":written,"sha256":digest}
                    if suffix in (".png",".jpg",".jpeg",".tga",".tif",".tiff",".exr",".hdr",".bmp"): file_row["image"]=image_info(dest)
                    files.append(file_row)
                    if suffix in (".glb",".gltf"): inspect_gltf(dest,subrel,hashes,models)
                    elif suffix==".usdz": inspect_usdz(dest,subrel,models)
                    with dest.open("rb") as sig: magic=sig.read(4)
                    if suffix==".zip" or magic.startswith(b"PK"):
                        mem["nestedZip"]=True
                        extract_archive(dest,subrel,package,work,depth+1,budget,hashes,files,models,archives,errors)
                except (zipfile.BadZipFile,RuntimeError,ValueError,OSError) as e:
                    mem["status"]="EXTRACTION_OR_CRC_ERROR"; entry["status"]="PARTIAL_ERROR"
                    errors.append(f"{rel}!{name}: {str(e)[:300]}")
    except (zipfile.BadZipFile,OSError,RuntimeError) as e:
        archives.append({"package":package,"path":rel,"depth":depth,"status":"INVALID_ZIP","error":str(e)[:400]})
        errors.append(f"Invalid ZIP {rel}: {str(e)[:300]}")

def load_checksums(path:Path)->dict[str,str]:
    out={}
    if path.is_file():
        for line in path.read_text(encoding="utf-8",errors="replace").splitlines():
            m=re.match(r"^([0-9a-fA-F]{64})\s+(.+)$",line.strip())
            if m: out[m.group(2).strip()]=m.group(1).lower()
    return out

def render_md(summary,top,archives,models,dups,errors):
    lines=["# DEAD-EARTH Asset Forensic Audit","","Source-package analysis only; not Unity, visual, legal or runtime approval.","",
      "## Summary","","| Metric | Result |","|---|---:|"]
    for k,v in summary.items(): lines.append(f"| {k} | {json.dumps(v,ensure_ascii=False) if isinstance(v,(dict,list)) else v} |")
    lines += ["","## Top-level files","","| File | Bytes | SHA-256 | Checksum |","|---|---:|---|---|"]
    for x in top: lines.append(f"| {x['path']} | {x['bytes']} | {x['sha256']} | {x['checksum']} |")
    lines += ["","## ZIP extraction","","| Archive | Depth | Members | Expanded bytes | Status |","|---|---:|---:|---:|---|"]
    for a in archives: lines.append(f"| {a['path']} | {a.get('depth','')} | {a.get('memberCount','')} | {a.get('declaredExpandedBytes','')} | {a['status']} |")
    lines += ["","## 3D model records","","| Model | Format | Meshes | Vertices/Points | Triangles | Materials | Images | UV | Skin/Bones | Animations |",
      "|---|---|---:|---:|---:|---:|---:|---|---|---:|"]
    for m in models:
        lines.append(f"| {m['path']} | {m['format']} | {m.get('meshCount','—')} | {m.get('vertexCount',m.get('pointCount','—'))} | {m.get('triangleCount','—')} | {m.get('materialCount','—')} | {m.get('imageCount','—')} | {m.get('uvSetPrimitiveCounts',m.get('uvSt','—'))} | {m.get('skinJointCounts','—')} | {m.get('animationCount','—')} |")
    lines += ["","## Exact duplicate groups",""]
    if dups:
        for h,loc in dups.items(): lines.append(f"- {h}: "+", ".join(loc))
    else: lines.append("No byte-identical duplicate members detected.")
    lines += ["","## Extraction / parsing errors",""]
    lines += [f"- {x}" for x in errors] if errors else ["No extraction errors recorded."]
    lines += ["","## Acceptance boundary","",
      "- Hashes and package structure do not prove source safety or licence rights.",
      "- GLB accessor counts, UV declarations, material channels and embedded image dimensions are static facts only.",
      "- USDZ parsing depends on usd-core; without it, only the ZIP container is indexed.",
      "- Visual realism, animation/deformation and material appearance require representative DCC/Unity review.",
      "- Unity import, collision, LODs, prefab wiring, play-mode tests and Android profiling remain mandatory.",""]
    return "\n".join(lines)

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--source",type=Path,default=Path("SourceAssets"))
    ap.add_argument("--out",type=Path,default=Path("audit-output"))
    ap.add_argument("--checksums",type=Path,default=Path("SHA256SUMS.txt"))
    args=ap.parse_args(); src=args.source.resolve(); out=args.out.resolve(); out.mkdir(parents=True,exist_ok=True)
    if not src.is_dir(): raise SystemExit(f"missing source directory: {src}")
    checks=load_checksums(args.checksums); files=[]; archives=[]; models=[]; errors=[]; hashes=defaultdict(list); top=[]
    for p in sorted(x for x in src.iterdir() if x.is_file()):
        rel=p.relative_to(src.parent).as_posix(); h=sha256_file(p); expected=checks.get(rel)
        row={"path":rel,"bytes":p.stat().st_size,"sha256":h,"expectedSha256":expected,
             "checksum":"PASS" if expected==h else ("MISSING_EXPECTED" if expected is None else "FAIL"),
             "format":p.suffix.lower()}
        top.append(row); hashes[h].append(rel)
        if p.suffix.lower()==".zip":
            with tempfile.TemporaryDirectory(prefix="dead-earth-asset-audit-") as td:
                extract_archive(p,rel,p.name,Path(td),1,{"expanded":0},hashes,files,models,archives,errors)
        elif p.suffix.lower() in (".glb",".gltf"): inspect_gltf(p,rel,hashes,models)
        elif p.suffix.lower()==".usdz": inspect_usdz(p,rel,models)
        else:
            row2={"package":p.name,"path":rel,"name":p.name,"extension":p.suffix.lower(),
              "kind":EXT.get(p.suffix.lower(),"other"),"bytes":p.stat().st_size,"sha256":h}
            if p.suffix.lower() in (".png",".jpg",".jpeg",".tga",".tif",".tiff",".exr",".hdr",".bmp"): row2["image"]=image_info(p)
            files.append(row2)
    dup={h:loc for h,loc in hashes.items() if len(set(loc))>1}
    ext_counts=Counter(x["extension"] for x in files); top_ext=Counter(x["format"] for x in top)
    summary={"topLevelFileCount":len(top),"topLevelBytes":sum(x["bytes"] for x in top),"topLevelFormats":dict(top_ext),
      "extractedFileCount":len(files),"extractedFormats":dict(ext_counts),"zipCount":len(archives),
      "zipStatusCounts":dict(Counter(x["status"] for x in archives)),"modelCount":len(models),
      "modelFormatCounts":dict(Counter(x.get("format","?") for x in models)),"exactDuplicateHashGroups":len(dup),
      "checksumPass":sum(x["checksum"]=="PASS" for x in top),"checksumFail":sum(x["checksum"]=="FAIL" for x in top),
      "checksumMissing":sum(x["checksum"]=="MISSING_EXPECTED" for x in top),"errors":len(errors),"usdCoreAvailable":Usd is not None}
    report={"schemaVersion":1,"scope":"source-package forensic inventory; not Unity approval","summary":summary,
      "topLevelFiles":top,"archives":archives,"files":files,"models":models,"exactDuplicates":dup,"errors":errors,
      "limitations":["No files were executed.","ZIP extraction and CRC validation were attempted for safe, bounded members only.",
        "Skipped members and failed parses are not approvals.","Visual realism, animation/deformation, Unity import, collision, runtime and Android performance require separate review."]}
    (out/"asset_forensic_audit.json").write_text(json.dumps(report,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    (out/"asset_file_inventory.json").write_text(json.dumps({"summary":summary,"files":files,"archives":archives},indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    (out/"model_technical_audit.json").write_text(json.dumps(models,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    (out/"asset_forensic_audit.md").write_text(render_md(summary,top,archives,models,dup,errors),encoding="utf-8")
    with (out/"asset_file_inventory.csv").open("w",newline="",encoding="utf-8") as f:
        w=csv.DictWriter(f,fieldnames=["package","path","name","extension","kind","bytes","sha256"]); w.writeheader()
        for row in files: w.writerow({k:row.get(k) for k in w.fieldnames})
    print(json.dumps({"summary":summary,"topLevelFiles":top,"modelRecords":models,"archiveErrors":errors},indent=2,ensure_ascii=False))
    return 2 if summary["checksumFail"] or errors else 0

if __name__=="__main__": raise SystemExit(main())
