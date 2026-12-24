#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Non-destructive GLB ingest and modular prefab builder. Only ArtSource/Generated are touched.
    /// No mission scenes, gameplay, objectives, AI, NavMesh, save or progression data are edited.
    /// </summary>
    public static class RedBayCaspianVesselPackInstaller
    {
        const string SourceFolder = "Assets/ArtSource/RedBay/CaspianVessel/Source";
        const string SourceFile = SourceFolder + "/DE_RB_Caspian_Fishing_Vessel_Asset_Family.glb";
        const string Root = "Assets/Generated/RedBayCaspianVessel";
        const string HeroFolder = Root + "/Prefabs/Hero";
        const string ModuleFolder = Root + "/Prefabs/Modules";
        const string PropFolder = Root + "/Prefabs/Props";
        const string HeroPath = HeroFolder + "/DE_RB_Caspian_Fishing_Vessel_Hero.prefab";
        const string ReportPath = Root + "/BuildReport.json";

        [MenuItem("DEAD-EARTH/Production/Import Caspian Vessel GLB Source")]
        static void ImportSource()
        {
            string from = EditorUtility.OpenFilePanel("Select Red Bay Caspian vessel GLB", "", "glb");
            if (string.IsNullOrEmpty(from)) return;
            if (!File.Exists(from) || !string.Equals(Path.GetExtension(from), ".glb", StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("Caspian Vessel", "Select an existing .glb file.", "OK");
                return;
            }
            EnsureFolder(SourceFolder);
            string to = SourceFile;
            if (File.Exists(to))
            {
                bool replace = EditorUtility.DisplayDialog("Source exists",
                    "Replace the canonical source GLB? Choosing Keep Existing preserves it.", "Replace", "Keep Existing");
                if (!replace)
                    to = SourceFolder + "/DE_RB_Caspian_Fishing_Vessel_Asset_Family_" +
                         DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + ".glb";
            }
            try
            {
                File.Copy(from, to, to == SourceFile && File.Exists(to));
                AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
                var imported = LoadMain(to);
                if (imported != null) { Selection.activeObject = imported; EditorGUIUtility.PingObject(imported); }
                Debug.Log("[Caspian Vessel] Copied source to " + to +
                          ". glTFast handles GLB Editor import; review importer warnings before continuing.");
            }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("Import failed", e.Message, "OK"); }
        }

        [MenuItem("DEAD-EARTH/Production/Build Caspian Vessel Prefab Library")]
        static void BuildLibrary()
        {
            GameObject source = LoadSource();
            if (source == null)
            {
                EditorUtility.DisplayDialog("Caspian Vessel",
                    "Source GLB missing or not imported. Run Import Caspian Vessel GLB Source first.", "OK");
                return;
            }
            EnsureFolder(HeroFolder); EnsureFolder(ModuleFolder); EnsureFolder(PropFolder);
            int created=0, preserved=0, skipped=0;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HeroPath) == null)
            {
                GameObject staging = null;
                try { staging=Instantiate(source); staging.name="DE_RB_Caspian_Fishing_Vessel_Hero";
                      PrefabUtility.SaveAsPrefabAsset(staging, HeroPath); created++; }
                finally { if (staging != null) DestroyImmediate(staging); }
            }
            else preserved++;

            var roots = source.GetComponentsInChildren<Transform>(true)
                .Where(IsExportRoot).OrderBy(t=>t.name,StringComparer.Ordinal).ToList();
            var entries = new List<string>();
            foreach (Transform module in roots)
            {
                bool prop = module.name.StartsWith("PROP_RB_",StringComparison.Ordinal);
                string safe = Sanitize(module.name);
                string path = (prop ? PropFolder : ModuleFolder) + "/DE_RB_" + safe + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                { preserved++; entries.Add("PRESERVED|" + module.name); continue; }

                Bounds bounds;
                if (!TryBounds(module,out bounds))
                { skipped++; entries.Add("SKIPPED_NO_RENDERER|" + module.name); continue; }

                GameObject stage=null;
                try
                {
                    stage=new GameObject("DE_RB_"+safe);
                    GameObject clone=Instantiate(module.gameObject);
                    clone.name=module.name;
                    clone.transform.SetParent(stage.transform,true);
                    // Recenter clone around its own renderer bounds so prefab pivot is predictable.
                    clone.transform.localPosition -= bounds.center;
                    bool collider=false;
                    // Simple broad-phase envelope only for standalone props; structural modules are visual-only.
                    if (prop && clone.GetComponentsInChildren<Collider>(true).Length==0)
                        collider=AddEnvelope(stage);
                    PrefabUtility.SaveAsPrefabAsset(stage,path);
                    created++; entries.Add((collider?"CREATED_WITH_ENVELOPE|":"CREATED|")+module.name);
                }
                catch(Exception e) { skipped++; Debug.LogError("[Caspian Vessel] "+module.name+": "+e); entries.Add("FAILED|"+module.name+"|"+e.GetType().Name); }
                finally { if(stage!=null) DestroyImmediate(stage); }
            }
            string json="{\n  \"hero\": \""+Escape(HeroPath)+"\",\n  \"created\": "+created+
                ",\n  \"preserved\": "+preserved+",\n  \"skipped_or_failed\": "+skipped+
                ",\n  \"lods_generated\": false,\n  \"mission_scenes_modified\": false,\n  \"entries\": ["+
                string.Join(",",entries.Select(x=>"\n    \""+Escape(x)+"\""))+"\n  ]\n}";
            File.WriteAllText(ReportPath,json);
            AssetDatabase.ImportAsset(ReportPath,ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Caspian Vessel] Build completed: created="+created+", preserved="+preserved+
                      ", skipped/failed="+skipped+". No mission scenes/gameplay data changed. LODs are not fabricated.");
        }

        [MenuItem("DEAD-EARTH/Production/Validate Caspian Vessel Prefab Library")]
        static void ValidateLibrary()
        {
            GameObject source=LoadSource();
            if(source==null){Debug.LogError("[Caspian Vessel Audit] Source GLB missing.");return;}
            int roots=0,missing=0,propsNoCollider=0,prefabs=0;
            foreach(Transform module in source.GetComponentsInChildren<Transform>(true).Where(IsExportRoot))
            {
                roots++;
                bool prop=module.name.StartsWith("PROP_RB_",StringComparison.Ordinal);
                string path=(prop?PropFolder:ModuleFolder)+"/DE_RB_"+Sanitize(module.name)+".prefab";
                GameObject prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(prefab==null){missing++;Debug.LogError("[Caspian Vessel Audit] Missing "+path);continue;}
                prefabs++;
                if(prefab.GetComponentsInChildren<Renderer>(true).Length==0)
                    Debug.LogError("[Caspian Vessel Audit] No Renderer: "+path);
                if(prop && prefab.GetComponentsInChildren<Collider>(true).Length==0)
                {propsNoCollider++;Debug.LogWarning("[Caspian Vessel Audit] Prop lacks envelope collider: "+path);}
            }
            bool report=File.Exists(ReportPath);
            if(roots>0&&missing==0&&propsNoCollider==0)
                Debug.Log("[Caspian Vessel Audit] PASS: roots="+roots+", prefabs="+prefabs+", report="+report+
                    ". AssetDatabase/hierarchy check only; not visual, UV, LOD, draw-call, physics, Android or runtime certification.");
            else Debug.LogError("[Caspian Vessel Audit] FAIL: roots="+roots+", missing="+missing+", propsNoCollider="+propsNoCollider);
        }

        static GameObject LoadSource()
        {
            if(!File.Exists(SourceFile)) return null;
            AssetDatabase.ImportAsset(SourceFile,ImportAssetOptions.ForceSynchronousImport);
            return LoadMain(SourceFile) as GameObject;
        }
        static UnityEngine.Object LoadMain(string path)
        {
            GameObject root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(root!=null)return root;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>()
                .OrderByDescending(x=>x.transform.childCount).FirstOrDefault();
        }
        static bool IsExportRoot(Transform t) => t!=null &&
            (t.name.StartsWith("MODULE_RB_",StringComparison.Ordinal)||
             t.name.StartsWith("PROP_RB_",StringComparison.Ordinal));
        static bool TryBounds(Transform root,out Bounds b)
        {
            Renderer[] rs=root.GetComponentsInChildren<Renderer>(true);
            if(rs.Length==0){b=new Bounds(root.position,Vector3.one*.1f);return false;}
            b=rs[0].bounds;for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);
            return b.size.sqrMagnitude>.0001f;
        }
        static bool AddEnvelope(GameObject root)
        {
            Renderer[] rs=root.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return false;
            Matrix4x4 inv=root.transform.worldToLocalMatrix;
            Vector3 min=Vector3.one*float.PositiveInfinity,max=Vector3.one*float.NegativeInfinity;
            foreach(Renderer r in rs)
            {
                Bounds b=r.bounds;Vector3 c=b.center,e=b.extents;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                {
                    Vector3 p=inv.MultiplyPoint3x4(c+Vector3.Scale(e,new Vector3(x,y,z)));
                    min=Vector3.Min(min,p);max=Vector3.Max(max,p);
                }
            }
            BoxCollider box=root.AddComponent<BoxCollider>();box.center=(min+max)*.5f;
            box.size=Vector3.Max(max-min,Vector3.one*.04f);return true;
        }
        static string Sanitize(string value)
        {
            foreach(char c in Path.GetInvalidFileNameChars())value=value.Replace(c,'_');
            return value.Replace("/","_").Replace("\\","_").Trim();
        }
        static string Escape(string value)=>value.Replace("\\","\\\\").Replace("\"","\\\"");
        static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            string parent=Path.GetDirectoryName(path).Replace("\\","/");
            string leaf=Path.GetFileName(path);
            if(!AssetDatabase.IsValidFolder(parent))EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,leaf);
        }
    }
}
#endif
