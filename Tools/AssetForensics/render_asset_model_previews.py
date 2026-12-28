#!/usr/bin/env python3
"""Read-only asset preview renderer with Blender-version and format fallbacks.

Original archives and extracted source files are never modified. ZIP/RAR
members are extracted into temporary storage with path, link, nesting and
expanded-size guards. Geometry previews are diagnostic views, not approvals.
"""
from pathlib import Path, PurePosixPath
import argparse, json, os, re, shutil, subprocess, tempfile, zipfile

MAX_DEPTH = 4
MAX_ENTRY = 2 * 1024**3
MAX_TOTAL = 8 * 1024**3
SUPPORTED = {".glb", ".gltf", ".fbx", ".obj", ".ply", ".usd", ".usda", ".usdc", ".usdz"}

def safe_name(name):
    name = name.replace("\\", "/")
    p = PurePosixPath(name)
    return bool(name) and not name.startswith("/") and not re.match(r"^[A-Za-z]:", name) and all(x not in ("..", "") for x in p.parts)

def _copy_limited(src, target, declared_size, budget):
    target.parent.mkdir(parents=True, exist_ok=True)
    total = 0
    with src.open("rb") as inp, target.open("wb") as out:
        while True:
            chunk = inp.read(1024 * 1024)
            if not chunk:
                break
            total += len(chunk)
            budget[0] += len(chunk)
            if total > declared_size or budget[0] > MAX_TOTAL:
                raise ValueError("expanded-size limit exceeded")
            out.write(chunk)
    if total != declared_size:
        raise ValueError("uncompressed byte count mismatch")
    return total

def extract_rar(rpath, dest, depth, budget, seen, errors):
    if depth > MAX_DEPTH:
        errors.append(f"RAR nesting depth exceeded: {rpath}")
        return
    unar = shutil.which("unar")
    if not unar:
        errors.append(f"RAR not extracted; unar is unavailable: {rpath}")
        return
    dest.mkdir(parents=True, exist_ok=True)
    proc = subprocess.run([unar, "-q", "-o", str(dest), str(rpath)],
                          stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          text=True, timeout=600)
    if proc.returncode != 0:
        errors.append(f"RAR extraction failed ({proc.returncode}): {rpath}: {proc.stdout[-1200:]}")
        return
    root = dest.resolve()
    for path in sorted(dest.rglob("*")):
        if path.is_symlink():
            errors.append(f"RAR symlink skipped: {path}")
            continue
        if not path.is_file():
            continue
        resolved = path.resolve()
        if not resolved.is_relative_to(root):
            errors.append(f"RAR path escaped extraction root and was skipped: {path}")
            continue
        size = path.stat().st_size
        if size > MAX_ENTRY or budget[0] + size > MAX_TOTAL:
            errors.append(f"RAR member skipped by expanded-size limit: {path}")
            continue
        budget[0] += size
        seen.append(path)
        suffix = path.suffix.lower()
        if suffix == ".zip":
            extract_zip(path, path.parent / (path.stem + "_nested"), depth + 1, budget, seen, errors)
        elif suffix == ".rar":
            extract_rar(path, path.parent / (path.stem + "_rar"), depth + 1, budget, seen, errors)

def extract_zip(zpath, dest, depth, budget, seen, errors):
    if depth > MAX_DEPTH:
        errors.append(f"ZIP nesting depth exceeded: {zpath}")
        return
    try:
        with zipfile.ZipFile(zpath) as z:
            for info in z.infolist():
                name = info.filename
                if info.is_dir():
                    continue
                mode = (info.external_attr >> 16) & 0xffff
                if not safe_name(name) or (mode & 0o170000) == 0o120000 or (info.flag_bits & 1):
                    errors.append(f"Unsafe/encrypted archive member skipped: {zpath}!{name}")
                    continue
                if info.file_size > MAX_ENTRY or budget[0] + info.file_size > MAX_TOTAL:
                    errors.append(f"Archive member skipped by expanded-size limit: {zpath}!{name}")
                    continue
                target = dest / f"level_{depth}" / Path(*PurePosixPath(name.replace("\\", "/")).parts)
                try:
                    target.parent.mkdir(parents=True, exist_ok=True)
                    total = 0
                    with z.open(info) as inp, target.open("wb") as out:
                        while True:
                            chunk = inp.read(1024 * 1024)
                            if not chunk:
                                break
                            total += len(chunk)
                            budget[0] += len(chunk)
                            if total > info.file_size or budget[0] > MAX_TOTAL:
                                raise ValueError("expanded-size limit exceeded")
                            out.write(chunk)
                    if total != info.file_size:
                        raise ValueError("uncompressed byte count mismatch")
                    seen.append(target)
                    with target.open("rb") as inp:
                        magic = inp.read(8)
                    if target.suffix.lower() == ".zip" or magic.startswith(b"PK"):
                        extract_zip(target, target.parent / (target.stem + "_nested"), depth + 1, budget, seen, errors)
                    elif target.suffix.lower() == ".rar" or magic.startswith(b"Rar!"):
                        extract_rar(target, target.parent / (target.stem + "_rar"), depth + 1, budget, seen, errors)
                except Exception as exc:
                    target.unlink(missing_ok=True)
                    errors.append(f"Could not extract {zpath}!{name}: {type(exc).__name__}: {exc}")
    except Exception as exc:
        errors.append(f"Could not open ZIP {zpath}: {type(exc).__name__}: {exc}")

def blender_script():
    return r'''
import bpy, sys, json, math, os, traceback
from mathutils import Vector
args = sys.argv[sys.argv.index("--") + 1:]
model_path, out_path = args[0], args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
ext = os.path.splitext(model_path)[1].lower()
ok = False
err = None
method = "native"

def enable_addon(module):
    try:
        bpy.ops.preferences.addon_enable(module=module)
    except Exception:
        pass

def operator_properties(op):
    try:
        return {p.identifier for p in op.get_rna_type().properties}
    except Exception:
        return set()

try:
    if ext in (".glb", ".gltf"):
        enable_addon("io_scene_gltf2")
        op = bpy.ops.import_scene.gltf
        props = operator_properties(op)
        kwargs = {"filepath": model_path}
        if "import_pack_images" in props:
            kwargs["import_pack_images"] = True
        op(**kwargs)
    elif ext == ".fbx":
        enable_addon("io_scene_fbx")
        op = bpy.ops.import_scene.fbx
        props = operator_properties(op)
        kwargs = {"filepath": model_path}
        if "use_custom_normals" in props:
            kwargs["use_custom_normals"] = True
        op(**kwargs)
    elif ext == ".obj":
        if hasattr(bpy.ops.wm, "obj_import"):
            op = bpy.ops.wm.obj_import
            kwargs = {"filepath": model_path}
            props = operator_properties(op)
            if "forward_axis" in props: kwargs["forward_axis"] = "NEGATIVE_Z"
            if "up_axis" in props: kwargs["up_axis"] = "Y"
            op(**kwargs)
        else:
            enable_addon("io_scene_obj")
            bpy.ops.import_scene.obj(filepath=model_path)
    elif ext == ".ply":
        if hasattr(bpy.ops.wm, "ply_import"):
            bpy.ops.wm.ply_import(filepath=model_path)
        else:
            bpy.ops.import_mesh.ply(filepath=model_path)
    elif ext in (".usd", ".usda", ".usdc", ".usdz"):
        if hasattr(bpy.ops.wm, "usd_import"):
            bpy.ops.wm.usd_import(filepath=model_path)
        else:
            raise RuntimeError("USD importer is not available in this Blender build")
    else:
        raise RuntimeError("unsupported format: " + ext)
    ok = True
except Exception:
    err = traceback.format_exc()[-6000:]

mesh_objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
if not mesh_objs:
    ok = False
    err = (err or "") + "\nNo mesh objects were imported"
if not ok:
    print("DE_REPORT=" + json.dumps({"source": model_path, "status": "IMPORT_FAILED", "error": err, "importMethod": method}))
    raise SystemExit(0)

points = []
verts = 0
tris = 0
materials = set()
for obj in mesh_objs:
    verts += len(obj.data.vertices)
    tris += sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons)
    for material in obj.data.materials:
        if material: materials.add(material.name)
    for corner in obj.bound_box:
        points.append(obj.matrix_world @ Vector(corner))
if not points:
    print("DE_REPORT=" + json.dumps({"source": model_path, "status": "IMPORT_FAILED", "error": "No mesh bounds"}))
    raise SystemExit(0)
mn = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
mx = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
center = (mn + mx) * 0.5
dims = mx - mn
maxdim = max(dims)
if maxdim <= 0: maxdim = 1.0

scene = bpy.context.scene
scene.render.resolution_x = 640
scene.render.resolution_y = 640
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.film_transparent = False
scene.view_settings.view_transform = "AgX" if "AgX" in bpy.types.ColorManagedViewSettings.bl_rna.properties["view_transform"].enum_items.keys() else "Standard"

# CPU Cycles avoids the headless EGL/OpenGL dependency that caused prior runner crashes.
try:
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.cycles.device = "CPU"
except Exception:
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"

world = bpy.data.worlds.new("DE_AuditWorld")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.12, 0.13, 0.14, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.8
scene.world = world

def area(name, loc, power, size):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = power
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = center + Vector(loc) * maxdim
    obj.rotation_euler = (center - obj.location).to_track_quat("-Z", "Y").to_euler()

area("Key", (1.6, -2.0, 2.4), max(900, maxdim * maxdim * 180), maxdim * 2.0)
area("Fill", (-2.0, -0.5, 1.3), max(400, maxdim * maxdim * 90), maxdim * 2.5)
area("Rim", (0.2, 2.0, 1.8), max(650, maxdim * maxdim * 130), maxdim * 1.6)
camdata = bpy.data.cameras.new("DE_AuditCamera")
cam = bpy.data.objects.new("DE_AuditCamera", camdata)
scene.collection.objects.link(cam)
direction = Vector((1.8, -2.6, 1.5)).normalized()
distance = maxdim * 3.2 + 0.01
cam.location = center + direction * distance
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
camdata.type = "ORTHO"
camdata.ortho_scale = max(maxdim * 1.45, 0.5)
scene.camera = cam
scene.render.filepath = out_path
bpy.ops.render.render(write_still=True)
print("DE_REPORT=" + json.dumps({
    "source": model_path, "status": "RENDERED", "preview": out_path,
    "meshObjects": len(mesh_objs), "vertices": verts, "triangles": tris,
    "materialNames": sorted(materials),
    "boundsMin": [mn.x, mn.y, mn.z], "boundsMax": [mx.x, mx.y, mx.z],
    "dimensions": [dims.x, dims.y, dims.z], "importMethod": method
}))
'''

def _usd_to_obj(source, output_obj):
    """Convert USDZ mesh geometry to OBJ using OpenUSD when Blender lacks USD IO."""
    from pxr import Usd, UsdGeom
    stage = Usd.Stage.Open(str(source))
    if not stage:
        raise RuntimeError("OpenUSD could not open USDZ stage")
    cache = UsdGeom.XformCache()
    up_axis = str(UsdGeom.GetStageUpAxis(stage)).lower()
    vertex_offset = 0
    triangle_count = 0
    mesh_count = 0
    output_obj.parent.mkdir(parents=True, exist_ok=True)
    with output_obj.open("w", encoding="utf-8", newline="\n") as obj:
        obj.write("# DEAD-EARTH non-destructive USDZ geometry preview; no source edits\n")
        for prim in stage.Traverse():
            if not prim.IsA(UsdGeom.Mesh):
                continue
            mesh = UsdGeom.Mesh(prim)
            points = mesh.GetPointsAttr().Get() or []
            counts = mesh.GetFaceVertexCountsAttr().Get() or []
            indices = mesh.GetFaceVertexIndicesAttr().Get() or []
            if not points or not counts or not indices:
                continue
            matrix = cache.GetLocalToWorldTransform(prim)
            obj.write("o " + re.sub(r"[^A-Za-z0-9_]+", "_", prim.GetName()) + "\n")
            for point in points:
                world = matrix.Transform(point)
                x, y, z = float(world[0]), float(world[1]), float(world[2])
                # Blender preview camera convention is Z-up. Preserve handedness.
                if up_axis == "y":
                    x, y, z = x, -z, y
                obj.write(f"v {x:.9g} {y:.9g} {z:.9g}\n")
            cursor = 0
            for count_value in counts:
                count = int(count_value)
                face = indices[cursor:cursor + count]
                cursor += count
                if count < 3 or len(face) != count:
                    continue
                if any(int(i) < 0 or int(i) >= len(points) for i in face):
                    raise ValueError(f"USD mesh has out-of-range face index at {prim.GetPath()}")
                # Fan triangulation is only for diagnostic rendering; the USDZ source stays intact.
                for corner in range(1, count - 1):
                    a, b, d = (vertex_offset + int(face[0]) + 1,
                               vertex_offset + int(face[corner]) + 1,
                               vertex_offset + int(face[corner + 1]) + 1)
                    obj.write(f"f {a} {b} {d}\n")
                    triangle_count += 1
            vertex_offset += len(points)
            mesh_count += 1
    if mesh_count == 0 or triangle_count == 0:
        raise RuntimeError("USDZ stage contains no polygon mesh geometry")
    return {"meshes": mesh_count, "vertices": vertex_offset, "triangles": triangle_count,
            "upAxis": up_axis}


def _run_blender(blender, script_path, model_path, out_path):
    cmd = [blender, "--background", "--factory-startup", "--threads", "1",
           "--python", str(script_path), "--", str(model_path), str(out_path)]
    proc = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          text=True, timeout=420)
    markers = [line.split("DE_REPORT=", 1)[1] for line in proc.stdout.splitlines() if "DE_REPORT=" in line]
    if markers:
        try:
            result = json.loads(markers[-1])
            result["blenderExitCode"] = proc.returncode
            return result, proc.stdout[-6000:]
        except Exception:
            pass
    return {"source": str(model_path), "status": "BLENDER_FAILED", "exitCode": proc.returncode,
            "tail": proc.stdout[-6000:]}, proc.stdout[-6000:]

def _assimp_fallback(assimp, source, out_obj, work):
    proc = subprocess.run([assimp, "export", str(source), str(out_obj)],
                          cwd=str(work), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          text=True, timeout=420)
    return proc.returncode == 0 and out_obj.is_file() and out_obj.stat().st_size > 64, proc.stdout[-3000:]

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", type=Path, default=Path("SourceAssets"))
    parser.add_argument("--out", type=Path, default=Path("audit-output/previews"))
    args = parser.parse_args()
    source = args.source.resolve()
    output = args.out.resolve()
    output.mkdir(parents=True, exist_ok=True)
    blender = shutil.which("blender")
    if not blender:
        raise SystemExit("blender executable not found")

    results = []
    extraction_errors = []
    seen = []
    with tempfile.TemporaryDirectory(prefix="de-preview-extract-") as temp_dir:
        temp = Path(temp_dir)
        budget = [0]
        for archive in sorted(source.rglob("*.zip")):
            pack = temp / (re.sub(r"[^A-Za-z0-9._-]+", "_", archive.stem) + "_" + str(len(seen)))
            extract_zip(archive, pack, 1, budget, seen, extraction_errors)

        models = []
        for path in sorted(list(source.rglob("*")) + seen):
            if path.is_file() and path.suffix.lower() in SUPPORTED and path not in models:
                models.append(path)

        render_script = temp / "render_one.py"
        render_script.write_text(blender_script(), encoding="utf-8")
        assimp = shutil.which("assimp")
        unsupported_count = 0

        for index, model in enumerate(models):
            safe = re.sub(r"[^A-Za-z0-9._-]+", "_", model.name)
            preview = output / f"{index:03d}_{safe}.png"

            if model.suffix.lower() == ".usdz":
                converted_obj = temp / "usd_preview" / f"{index:03d}_{model.stem}.obj"
                try:
                    usd_stats = _usd_to_obj(model, converted_obj)
                    result, log_tail = _run_blender(blender, render_script, converted_obj, preview)
                    result["source"] = str(model)
                    result["conversion"] = "OpenUSD USDZ -> diagnostic OBJ -> Blender"
                    result["usdGeometry"] = usd_stats
                    if result.get("status") == "RENDERED":
                        result["status"] = "RENDERED_ASSIMP_FALLBACK"
                except Exception as exc:
                    result = {"source": str(model), "status": "IMPORT_FAILED",
                              "conversion": "OpenUSD USDZ -> diagnostic OBJ",
                              "error": f"{type(exc).__name__}: {exc}"}
                    log_tail = str(exc)
            else:
                result, log_tail = _run_blender(blender, render_script, model, preview)

            if result.get("status") != "RENDERED" and assimp and model.suffix.lower() not in (".obj", ".usdz"):
                fallback_dir = temp / "assimp_fallback" / f"{index:03d}"
                fallback_dir.mkdir(parents=True, exist_ok=True)
                fallback_obj = fallback_dir / f"{model.stem}_assimp.obj"
                converted, assimp_log = _assimp_fallback(assimp, model, fallback_obj, fallback_dir)
                if converted:
                    fallback_preview = output / f"{index:03d}_{safe}_assimp.png"
                    fallback_result, fallback_tail = _run_blender(blender, render_script, fallback_obj, fallback_preview)
                    if fallback_result.get("status") == "RENDERED":
                        fallback_result["source"] = str(model)
                        fallback_result["status"] = "RENDERED_ASSIMP_FALLBACK"
                        fallback_result["convertedPreviewSource"] = str(fallback_obj.name)
                        result = fallback_result
                    else:
                        result["assimpFallback"] = {"status": "FAILED", "detail": assimp_log, "blender": fallback_result}
                else:
                    result["assimpFallback"] = {"status": "CONVERSION_FAILED", "detail": assimp_log}
            if result.get("status") not in ("RENDERED", "RENDERED_ASSIMP_FALLBACK"):
                result["diagnosticTail"] = log_tail
                unsupported_count += 1
            results.append(result)

    (output / "visual_preview_report.json").write_text(
        json.dumps({"rendered": sum(x.get("status") in ("RENDERED", "RENDERED_ASSIMP_FALLBACK") for x in results),
                    "failedOrUnsupported": unsupported_count,
                    "modelCount": len(results), "extractionErrors": extraction_errors,
                    "results": results}, indent=2, ensure_ascii=False) + "\n",
        encoding="utf-8"
    )

    try:
        from PIL import Image, ImageDraw
        images = []
        for path in sorted(output.glob("*.png")):
            image = Image.open(path).convert("RGB")
            image.thumbnail((300, 300))
            images.append((path.name, image.copy()))
        if images:
            cols = 4
            cell_w, cell_h = 320, 350
            rows = (len(images) + cols - 1) // cols
            sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (36, 38, 40))
            draw = ImageDraw.Draw(sheet)
            for i, (name, image) in enumerate(images):
                x = (i % cols) * cell_w + (cell_w - image.width) // 2
                y = (i // cols) * cell_h + 8
                sheet.paste(image, (x, y))
                draw.text(((i % cols) * cell_w + 8, (i // cols) * cell_h + 316), name[:48], fill=(235, 235, 235))
            sheet.save(output / "asset_model_contact_sheet.jpg", quality=92)
        else:
            (output / "contact_sheet_error.txt").write_text("No model previews were rendered.\n", encoding="utf-8")
    except Exception as exc:
        (output / "contact_sheet_error.txt").write_text(f"{type(exc).__name__}: {exc}\n", encoding="utf-8")

    rendered = sum(x.get("status") in ("RENDERED", "RENDERED_ASSIMP_FALLBACK") for x in results)
    print(json.dumps({"rendered": rendered, "failedOrUnsupported": unsupported_count,
                      "modelCount": len(results), "extractionErrors": extraction_errors}, ensure_ascii=False))
    # Fail the action rather than silently green-lighting a broken preview stage.
    return 2 if unsupported_count or extraction_errors else 0

if __name__ == "__main__":
    raise SystemExit(main())
