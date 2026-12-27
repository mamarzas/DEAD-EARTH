#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Editor-only builder for reusable Red Bay environmental prop prefabs.
    /// It does not open or save mission scenes or modify campaign data.
    /// </summary>
    public static class RedBayPropPackBuilder
    {
        private const string Root = "Assets/Generated/RedBayPropPack";
        private const string PrefabRoot = Root + "/Prefabs";
        private const string MeshRoot = Root + "/Meshes";
        private const string MaterialRoot = Root + "/Materials";
        private const string SourceMaterialRoot = "Assets/Generated/RedBayRealism/Materials";
        private static readonly List<Renderer> HighRenderers = new List<Renderer>();
        private static readonly List<Renderer> LowRenderers = new List<Renderer>();

        private sealed class PropSpec
        {
            public string Id;
            public string Label;
            public Vector3 Bounds;
            public PrimitiveType Proxy;
            public string ProxyMaterial;
        }

        private static readonly PropSpec[] Specs =
        {
            new PropSpec { Id="CaspianFishCrate", Label="Caspian fish transport crate", Bounds=new Vector3(0.82f,0.56f,0.54f), Proxy=PrimitiveType.Cube, ProxyMaterial="Timber" },
            new PropSpec { Id="NetDryingFrame", Label="Fishing net drying frame", Bounds=new Vector3(2.8f,1.9f,0.28f), Proxy=PrimitiveType.Cube, ProxyMaterial="Timber" },
            new PropSpec { Id="WeatheredBuoy", Label="Weathered Caspian mooring buoy", Bounds=new Vector3(0.42f,0.80f,0.42f), Proxy=PrimitiveType.Sphere, ProxyMaterial="Canvas" },
            new PropSpec { Id="HempRopeCoil", Label="Wet hemp rope coil", Bounds=new Vector3(1.00f,0.16f,0.72f), Proxy=PrimitiveType.Cylinder, ProxyMaterial="Canvas" },
            new PropSpec { Id="DieselGenerator", Label="Portable coastal diesel generator", Bounds=new Vector3(1.05f,0.90f,0.68f), Proxy=PrimitiveType.Cube, ProxyMaterial="Steel" },
            new PropSpec { Id="CoastalCableReel", Label="Heavy coastal cable reel", Bounds=new Vector3(0.56f,1.02f,0.98f), Proxy=PrimitiveType.Cylinder, ProxyMaterial="Timber" },
            new PropSpec { Id="OxideFuelDrum", Label="Salt-corroded fuel drum", Bounds=new Vector3(0.58f,0.98f,0.58f), Proxy=PrimitiveType.Cylinder, ProxyMaterial="Steel" },
            new PropSpec { Id="MilitarySandbagCover", Label="Layered military sandbag cover", Bounds=new Vector3(2.45f,0.92f,0.68f), Proxy=PrimitiveType.Cube, ProxyMaterial="Canvas" },
            new PropSpec { Id="ConcreteRoadBarrier", Label="Precast concrete road barrier", Bounds=new Vector3(2.2f,0.92f,0.72f), Proxy=PrimitiveType.Cube, ProxyMaterial="Concrete" },
            new PropSpec { Id="WreckFuselageFragment", Label="Cracked aircraft fuselage fragment", Bounds=new Vector3(1.35f,1.35f,3.00f), Proxy=PrimitiveType.Cylinder, ProxyMaterial="Steel" },
            new PropSpec { Id="WreckedSeatFrame", Label="Aircraft seat frame and restraints", Bounds=new Vector3(0.68f,1.10f,0.72f), Proxy=PrimitiveType.Cube, ProxyMaterial="Steel" },
            new PropSpec { Id="FieldSupplyChest", Label="Olive field supply chest", Bounds=new Vector3(0.96f,0.62f,0.84f), Proxy=PrimitiveType.Cube, ProxyMaterial="Steel" }
        };

        private static Material timber, steel, concrete, canvas, rope, olive, rust;

        [MenuItem("DEAD-EARTH/Production/Build Red Bay Prop Pack")]
        public static void BuildAll()
        {
            bool hasMissingOutput = false;
            var affectedPaths = new List<string> { Root, PrefabRoot, MeshRoot, MaterialRoot };
            foreach (PropSpec spec in Specs)
            {
                string candidate = PrefabRoot + "/DE_RB_" + spec.Id + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(candidate) == null)
                {
                    hasMissingOutput = true;
                    affectedPaths.Add(candidate);
                }
            }

            foreach (string materialId in new[]
            {
                "MAT_RBP_HempRope", "MAT_RBP_OlivePaint", "MAT_RBP_DeepOxide"
            })
            {
                string materialPath = MaterialRoot + "/" + materialId + ".mat";
                if (!AssetDatabase.LoadAssetAtPath<Material>(materialPath))
                {
                    hasMissingOutput = true;
                    affectedPaths.Add(materialPath);
                }
            }

            if (hasMissingOutput &&
                !EditorDestructiveOperationGuard.Confirm(
                    "Generate missing additive Red Bay prop prefabs and shared material variants. Existing prefabs/materials are preserved; only listed missing outputs are created.",
                    affectedPaths.ToArray()))
                return;

            EnsureFolder("Assets/Generated");
            EnsureFolder(Root);
            EnsureFolder(PrefabRoot);
            EnsureFolder(MeshRoot);
            EnsureFolder(MaterialRoot);
            LoadSourceMaterials();
            BuildVariantMaterials();

            int built = 0;
            foreach (PropSpec spec in Specs)
            {
                string path = PrefabRoot + "/DE_RB_" + spec.Id + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    Debug.Log("[Red Bay Props] Preserved existing prefab: " + path);
                    continue;
                }
                BuildPrefab(spec, path);
                built++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Red Bay Props] Built " + built + " new prop prefabs. Catalog size: " +
                      Specs.Length + ". Scene files and mission data were not modified.");
        }


        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Prop Pack")]
        public static void ValidateBuiltPack()
        {
            int valid = 0;
            int missing = 0;
            int invalid = 0;
            foreach (PropSpec spec in Specs)
            {
                string path = PrefabRoot + "/DE_RB_" + spec.Id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("[Red Bay Props] Missing prefab: " + path);
                    missing++;
                    continue;
                }

                LODGroup lod = prefab.GetComponent<LODGroup>();
                BoxCollider collider = prefab.GetComponent<BoxCollider>();
                LOD[] levels = lod != null ? lod.GetLODs() : Array.Empty<LOD>();
                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                bool hasHigh = levels.Length > 0 && levels[0].renderers != null && levels[0].renderers.Length > 0;
                bool hasLow = levels.Length > 1 && levels[1].renderers != null && levels[1].renderers.Length > 0;
                bool materialsAssigned = true;
                foreach (Renderer renderer in renderers)
                    if (renderer.sharedMaterial == null) materialsAssigned = false;

                if (lod == null || collider == null || !hasHigh || !hasLow ||
                    renderers.Length == 0 || !materialsAssigned || collider.size.x <= 0f ||
                    collider.size.y <= 0f || collider.size.z <= 0f)
                {
                    Debug.LogError("[Red Bay Props] Invalid prefab structure: " + path);
                    invalid++;
                    continue;
                }

                Debug.Log("[Red Bay Props] PASS: " + spec.Id + " | renderers=" +
                          renderers.Length + " | LODs=" + levels.Length);
                valid++;
            }

            if (missing == 0 && invalid == 0)
                Debug.Log("[Red Bay Props] VALIDATION PASS: " + valid +
                          " prefabs contain LOD0/LOD1, assigned materials and root BoxCollider. " +
                          "Visual quality, mesh normals, scale and device performance still require manual Unity review.");
            else
                Debug.LogError("[Red Bay Props] VALIDATION FAIL: valid=" + valid +
                               ", missing=" + missing + ", invalid=" + invalid);
        }

        private static void LoadSourceMaterials()
        {
            timber = LoadSource("MAT_RB_WeatheredTimber");
            steel = LoadSource("MAT_RB_OxideSteel");
            concrete = LoadSource("MAT_RB_SaltConcrete");
            canvas = LoadSource("MAT_RB_WetCanvas");
        }

        private static Material LoadSource(string name)
        {
            string path = SourceMaterialRoot + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
                throw new InvalidOperationException("Run DEAD-EARTH > Production > Build Red Bay Realism Kit first. Missing source material: " + path);
            return material;
        }

        private static void BuildVariantMaterials()
        {
            rope = Variant("MAT_RBP_HempRope", canvas, new Color(0.62f,0.52f,0.35f,1f));
            olive = Variant("MAT_RBP_OlivePaint", steel, new Color(0.30f,0.32f,0.22f,1f));
            rust = Variant("MAT_RBP_DeepOxide", steel, new Color(0.38f,0.19f,0.10f,1f));
        }

        private static Material Variant(string id, Material source, Color tint)
        {
            string path = MaterialRoot + "/" + id + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Material material = new Material(source) { name = id, enableInstancing = true };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildPrefab(PropSpec spec, string path)
        {
            GameObject root = new GameObject("DE_RB_" + spec.Id);
            try
            {
                Transform high = new GameObject("LOD0_HighDetail").transform;
                high.SetParent(root.transform, false);
                BuildHighDetail(spec, high);
                HighRenderers.Clear();
                HighRenderers.AddRange(high.GetComponentsInChildren<Renderer>(true));

                Transform low = new GameObject("LOD1_Silhouette").transform;
                low.SetParent(root.transform, false);
                Vector3 proxyScale = spec.Id == "WreckFuselageFragment"
                    ? new Vector3(spec.Bounds.x, spec.Bounds.z * 0.5f, spec.Bounds.x)
                    : spec.Bounds;
                Quaternion proxyRotation = spec.Id == "WreckFuselageFragment"
                    ? Quaternion.Euler(90f, 0f, 0f)
                    : Quaternion.identity;
                AddPrimitive(low, spec.Proxy, "LOD1 proxy", Vector3.zero, proxyScale,
                    ProxyMaterial(spec.ProxyMaterial), proxyRotation);
                LowRenderers.Clear();
                LowRenderers.AddRange(low.GetComponentsInChildren<Renderer>(true));

                LODGroup lod = root.AddComponent<LODGroup>();
                lod.fadeMode = LODFadeMode.CrossFade;
                lod.animateCrossFading = false;
                lod.SetLODs(new[]
                {
                    new LOD(0.58f, HighRenderers.ToArray()),
                    new LOD(0.12f, LowRenderers.ToArray())
                });
                lod.RecalculateBounds();

                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, spec.Bounds.y * 0.5f, 0f);
                collider.size = spec.Bounds;
                GameObjectUtility.SetStaticEditorFlags(root,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildHighDetail(PropSpec s, Transform t)
        {
            switch (s.Id)
            {
                case "CaspianFishCrate": BuildFishCrate(t); break;
                case "NetDryingFrame": BuildNetFrame(t); break;
                case "WeatheredBuoy": BuildBuoy(t); break;
                case "HempRopeCoil": BuildRopeCoil(t); break;
                case "DieselGenerator": BuildGenerator(t); break;
                case "CoastalCableReel": BuildCableReel(t); break;
                case "OxideFuelDrum": BuildFuelDrum(t); break;
                case "MilitarySandbagCover": BuildSandbagCover(t); break;
                case "ConcreteRoadBarrier": BuildRoadBarrier(t); break;
                case "WreckFuselageFragment": BuildFuselageFragment(t); break;
                case "WreckedSeatFrame": BuildSeatFrame(t); break;
                case "FieldSupplyChest": BuildSupplyChest(t); break;
                default: throw new ArgumentOutOfRangeException(nameof(s.Id), s.Id, "Unknown Red Bay prop");
            }
        }

        private static void BuildFishCrate(Transform t)
        {
            AddBox(t,"Crate shadow base",new Vector3(0,0.035f,0),new Vector3(0.82f,0.07f,0.54f),timber);
            for (int x=-1; x<=1; x+=2)
            for (int z=-1; z<=1; z+=2)
                AddBox(t,"Corner post",new Vector3(x*0.36f,0.28f,z*0.23f),new Vector3(0.07f,0.49f,0.07f),rust);
            for (int y=0; y<4; y++)
            for (int z=-1; z<=1; z+=2)
                AddBox(t,"Side slat",new Vector3(0,0.12f+y*0.125f,z*0.235f),new Vector3(0.68f,0.075f,0.035f),timber);
            for (int y=0; y<4; y++)
            for (int x=-1; x<=1; x+=2)
                AddBox(t,"End slat",new Vector3(x*0.36f,0.12f+y*0.125f,0),new Vector3(0.035f,0.075f,0.43f),timber);
            for (int x=-1; x<=1; x++)
                AddBox(t,"Top cross slat",new Vector3(x*0.23f,0.53f,0),new Vector3(0.055f,0.04f,0.50f),timber);
            AddBox(t,"Worn stencil plate",new Vector3(0,0.32f,-0.256f),new Vector3(0.28f,0.12f,0.012f),olive);
        }

        private static void BuildNetFrame(Transform t)
        {
            for (int x=-1; x<=1; x++)
                AddBox(t,"Weathered upright",new Vector3(x*1.25f,0.92f,0),new Vector3(0.075f,1.84f,0.075f),timber);
            AddBox(t,"Top beam",new Vector3(0,1.82f,0),new Vector3(2.75f,0.09f,0.09f),timber);
            AddBox(t,"Lower beam",new Vector3(0,0.18f,0),new Vector3(2.75f,0.08f,0.08f),timber);
            for (int x=0; x<=24; x++)
            {
                float px = Mathf.Lerp(-1.18f,1.18f,x/24f);
                AddTube(t,"Net vertical strand",new[]{new Vector3(px,0.23f,0.015f),new Vector3(px,1.75f,0.015f)},0.008f,rope);
            }
            for (int y=0; y<=16; y++)
            {
                float py = Mathf.Lerp(0.25f,1.73f,y/16f);
                AddTube(t,"Net horizontal strand",new[]{new Vector3(-1.18f,py,0.015f),new Vector3(1.18f,py,0.015f)},0.008f,rope);
            }
            for (int x=-1; x<=1; x+=2)
                AddBox(t,"Foot brace",new Vector3(x*1.25f,0.12f,0.13f),new Vector3(0.56f,0.09f,0.34f),concrete);
        }

        private static void BuildBuoy(Transform t)
        {
            AddPrimitive(t,PrimitiveType.Sphere,"Painted buoy body",new Vector3(0,0.34f,0),new Vector3(0.40f,0.66f,0.40f),rust);
            AddCylinder(t,"Top neck",new Vector3(0,0.68f,0),0.075f,0.11f,steel);
            AddCylinder(t,"Top cap",new Vector3(0,0.75f,0),0.12f,0.045f,olive);
            AddTube(t,"Mooring eye",Circle(Vector3.zero,0.075f,0.045f,24),0.018f,steel);
            AddTube(t,"Lower rope eye",Circle(new Vector3(0,0.13f,0),0.11f,0.02f,24),0.014f,rope);
            AddBox(t,"Faded reflector strip",new Vector3(0,0.38f,-0.201f),new Vector3(0.22f,0.055f,0.012f),olive);
        }

        private static void BuildRopeCoil(Transform t)
        {
            AddCylinder(t,"Coil central shadow",new Vector3(0,0.025f,0),0.20f,0.05f,canvas);
            for (int turn=0; turn<4; turn++)
            {
                float radius=0.16f+turn*0.052f;
                List<Vector3> points=new List<Vector3>();
                for (int i=0;i<=72;i++)
                {
                    float a=i/72f*Mathf.PI*2f;
                    points.Add(new Vector3(Mathf.Cos(a)*radius,0.075f+0.006f*Mathf.Sin(a*8f+turn),Mathf.Sin(a)*radius));
                }
                AddTube(t,"Hemp coil turn",points,0.022f,rope);
            }
            AddTube(t,"Loose rope tail",new[]{new Vector3(0.32f,0.07f,0),new Vector3(0.42f,0.06f,0.10f),new Vector3(0.46f,0.055f,0.22f)},0.022f,rope);
        }

        private static void BuildGenerator(Transform t)
        {
            AddBox(t,"Skid base",new Vector3(0,0.12f,0),new Vector3(1.0f,0.12f,0.62f),steel);
            AddBox(t,"Engine enclosure",new Vector3(-0.06f,0.47f,0),new Vector3(0.62f,0.56f,0.48f),olive);
            AddBox(t,"Fuel tank",new Vector3(0.23f,0.79f,0),new Vector3(0.36f,0.14f,0.43f),rust);
            for (int i=0;i<8;i++)
                AddBox(t,"Cooling louver",new Vector3(-0.06f,0.34f+i*0.055f,-0.247f),new Vector3(0.36f,0.018f,0.018f),steel);
            AddCylinder(t,"Exhaust muffler",new Vector3(0.36f,0.62f,0.12f),0.055f,0.30f,steel,Quaternion.Euler(0,0,90));
            AddCylinder(t,"Exhaust tip",new Vector3(0.36f,0.78f,0.12f),0.032f,0.08f,rust);
            for (int side=-1; side<=1; side+=2)
            {
                AddCylinder(t,"Rubber isolator",new Vector3(side*0.40f,0.17f,0.23f),0.055f,0.12f,canvas);
                AddBox(t,"Guard rail",new Vector3(0.48f,0.52f,side*0.27f),new Vector3(0.045f,0.62f,0.045f),steel);
            }
            AddBox(t,"Control panel",new Vector3(-0.06f,0.49f,-0.253f),new Vector3(0.22f,0.20f,0.018f),steel);
            AddCylinder(t,"Starter knob",new Vector3(-0.08f,0.47f,-0.28f),0.025f,0.035f,olive);
            AddTube(t,"Fuel hose",new[]{new Vector3(0.24f,0.34f,0.23f),new Vector3(0.36f,0.26f,0.31f),new Vector3(0.44f,0.18f,0.31f)},0.016f,rope);
        }

        private static void BuildCableReel(Transform t)
        {
            for (int side=-1; side<=1; side+=2)
            {
                AddCylinder(t,"Reel flange",new Vector3(side*0.23f,0.50f,0),0.46f,0.055f,timber,Quaternion.Euler(0,0,90));
                for (int spoke=0;spoke<8;spoke++)
                {
                    float a=spoke*Mathf.PI/4f;
                    AddBox(t,"Flange rib",new Vector3(side*0.23f+Mathf.Cos(a)*0.27f,0.50f+Mathf.Sin(a)*0.27f,0),
                        new Vector3(0.06f,0.40f,0.045f),steel,Quaternion.Euler(0,0,spoke*45f));
                }
            }
            AddCylinder(t,"Axle",new Vector3(0,0.50f,0),0.075f,0.58f,steel,Quaternion.Euler(0,0,90));
            for (int turn=0;turn<8;turn++)
            {
                float y=0.50f+(turn-3.5f)*0.043f;
                AddTube(t,"Wound cable",Circle(new Vector3(0,y,0),0.27f,0.27f,48),0.018f,rope);
            }
        }

        private static void BuildFuelDrum(Transform t)
        {
            AddCylinder(t,"Drum shell",new Vector3(0,0.45f,0),0.285f,0.82f,rust);
            for (int y=0;y<5;y++)
                AddTube(t,"Rolled steel rib",Circle(new Vector3(0,0.10f+y*0.17f,0),0.291f,0.291f,32),0.012f,steel);
            AddCylinder(t,"Top lid",new Vector3(0,0.88f,0),0.276f,0.035f,steel);
            AddCylinder(t,"Fill neck",new Vector3(-0.11f,0.91f,0),0.047f,0.045f,rust);
            AddCylinder(t,"Vent cap",new Vector3(0.11f,0.91f,0),0.032f,0.04f,olive);
            AddBox(t,"Faded hazard panel",new Vector3(0,0.51f,-0.285f),new Vector3(0.19f,0.12f,0.012f),olive);
        }

        private static void BuildSandbagCover(Transform t)
        {
            for (int row=0;row<3;row++)
            for (int i=0;i<4;i++)
            {
                float x=(i-1.5f)*0.47f+(row%2==0?0f:0.23f);
                float y=0.16f+row*0.23f;
                GameObject bag=AddPrimitive(t,PrimitiveType.Sphere,"Bulging wet sandbag",new Vector3(x,y,0),
                    new Vector3(0.51f,0.27f,0.31f),canvas);
                bag.transform.localRotation=Quaternion.Euler(0,0,(i%2==0?-4f:4f));
                AddBox(t,"Stitched end seam",new Vector3(x+0.24f,y,0),new Vector3(0.018f,0.14f,0.04f),rope);
            }
            AddTube(t,"Tied bag cord",new[]{new Vector3(-0.65f,0.81f,-0.16f),new Vector3(-0.58f,0.84f,-0.20f),new Vector3(-0.54f,0.80f,-0.18f)},0.012f,rope);
        }

        private static void BuildRoadBarrier(Transform t)
        {
            AddBox(t,"Barrier base",new Vector3(0,0.12f,0),new Vector3(2.2f,0.24f,0.72f),concrete);
            AddBox(t,"Lower chamfered body",new Vector3(0,0.43f,0),new Vector3(1.88f,0.38f,0.62f),concrete);
            AddBox(t,"Upper narrow body",new Vector3(0,0.72f,0),new Vector3(1.34f,0.24f,0.50f),concrete);
            AddBox(t,"Top cap",new Vector3(0,0.86f,0),new Vector3(1.34f,0.07f,0.50f),concrete);
            AddBox(t,"Faded reflective strip",new Vector3(0,0.62f,-0.316f),new Vector3(1.1f,0.05f,0.015f),olive);
            for (int x=-1;x<=1;x+=2)
                AddBox(t,"Forklift pocket shadow",new Vector3(x*0.62f,0.11f,0),new Vector3(0.30f,0.10f,0.35f),steel);
        }

        private static void BuildFuselageFragment(Transform t)
        {
            AddCylinder(t,"Bent fuselage shell",new Vector3(0,0.64f,0),0.62f,2.72f,steel,Quaternion.Euler(90,0,0));
            AddCylinder(t,"Dark torn interior",new Vector3(0,0.64f,1.36f),0.49f,0.035f,concrete,Quaternion.Euler(90f,0f,0f));
            for (int x=-1;x<=1;x++)
            {
                AddBox(t,"Ripped outer skin flap",new Vector3(x*0.40f,0.96f,-1.30f),new Vector3(0.22f,0.06f,0.35f),rust,
                    Quaternion.Euler(x*12f,0,x*18f));
                AddBox(t,"Internal frame rib",new Vector3(x*0.20f,0.64f,0.75f),new Vector3(0.035f,0.82f,0.035f),olive);
            }
            for (int i=0;i<5;i++)
                AddBox(t,"Fuselage fastener strip",new Vector3(-0.50f+i*0.25f,1.02f,-0.65f),new Vector3(0.035f,0.025f,0.72f),rust);
            AddBox(t,"Exposed insulation",new Vector3(0,0.32f,-0.92f),new Vector3(0.34f,0.10f,0.28f),canvas);
        }

        private static void BuildSeatFrame(Transform t)
        {
            AddBox(t,"Seat pan",new Vector3(0,0.52f,0),new Vector3(0.58f,0.075f,0.52f),olive);
            AddBox(t,"Back rest",new Vector3(0,0.80f,0.22f),new Vector3(0.58f,0.48f,0.075f),canvas,Quaternion.Euler(-8,0,0));
            for (int x=-1;x<=1;x+=2)
            {
                AddTube(t,"Seat tubular leg",new[]{new Vector3(x*0.23f,0.06f,-0.20f),new Vector3(x*0.23f,0.52f,-0.20f),new Vector3(x*0.23f,0.80f,0.17f)},0.025f,steel);
                AddBox(t,"Side rail",new Vector3(x*0.28f,0.58f,0.05f),new Vector3(0.045f,0.06f,0.48f),steel);
            }
            AddBox(t,"Lap belt",new Vector3(0,0.60f,-0.10f),new Vector3(0.48f,0.035f,0.045f),rope);
            AddBox(t,"Buckle",new Vector3(0,0.63f,-0.10f),new Vector3(0.07f,0.04f,0.055f),rust);
            AddBox(t,"Torn cushion remnant",new Vector3(0,0.58f,0.08f),new Vector3(0.40f,0.045f,0.22f),canvas);
        }

        private static void BuildSupplyChest(Transform t)
        {
            AddBox(t,"Chest body",new Vector3(0,0.27f,0),new Vector3(0.96f,0.52f,0.66f),olive);
            AddBox(t,"Lid",new Vector3(0,0.56f,0),new Vector3(0.99f,0.08f,0.69f),steel);
            for (int x=-1;x<=1;x+=2)
            for (int z=-1;z<=1;z+=2)
                AddBox(t,"Corner protector",new Vector3(x*0.46f,0.30f,z*0.32f),new Vector3(0.055f,0.50f,0.055f),steel);
            for (int x=-1;x<=1;x+=2)
                AddBox(t,"Lid hinge",new Vector3(x*0.30f,0.59f,0.34f),new Vector3(0.14f,0.05f,0.025f),rust);
            AddBox(t,"Front latch plate",new Vector3(0,0.45f,-0.341f),new Vector3(0.12f,0.14f,0.025f),steel);
            AddBox(t,"Handle",new Vector3(0,0.47f,-0.38f),new Vector3(0.19f,0.035f,0.045f),rust);
            AddBox(t,"Identification plate",new Vector3(0.25f,0.34f,-0.341f),new Vector3(0.18f,0.08f,0.012f),canvas);
        }

        private static Material ProxyMaterial(string id)
        {
            switch (id)
            {
                case "Timber": return timber;
                case "Steel": return steel;
                case "Concrete": return concrete;
                default: return canvas;
            }
        }

        private static GameObject AddBox(Transform parent,string name,Vector3 position,Vector3 size,Material material,
            Quaternion rotation=default)
        {
            return AddPrimitive(parent,PrimitiveType.Cube,name,position,size,material,rotation);
        }

        private static GameObject AddCylinder(Transform parent,string name,Vector3 position,float radius,float height,
            Material material,Quaternion rotation=default)
        {
            return AddPrimitive(parent,PrimitiveType.Cylinder,name,position,
                new Vector3(radius*2f,height*0.5f,radius*2f),material,rotation);
        }

        private static GameObject AddPrimitive(Transform parent,PrimitiveType type,string name,Vector3 position,
            Vector3 scale,Material material,Quaternion rotation=default)
        {
            GameObject go=GameObject.CreatePrimitive(type);
            go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=position;
            go.transform.localScale=scale;
            go.transform.localRotation=rotation.Equals(default(Quaternion))?Quaternion.identity:rotation;
            Collider collider=go.GetComponent<Collider>();
            if(collider) UnityEngine.Object.DestroyImmediate(collider);
            Renderer renderer=go.GetComponent<Renderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.receiveShadows=true;
            return go;
        }

        private static void AddTube(Transform parent,string name,IList<Vector3> points,float radius,Material material)
        {
            if(points==null || points.Count<2) throw new ArgumentException("Tube needs at least two points.",nameof(points));
            const int sides=6;
            List<Vector3> vertices=new List<Vector3>(points.Count*sides);
            List<Vector2> uvs=new List<Vector2>(points.Count*sides);
            List<int> triangles=new List<int>((points.Count-1)*sides*6);
            for(int i=0;i<points.Count;i++)
            {
                Vector3 tangent=(i==0?points[1]-points[0]:i==points.Count-1?points[i]-points[i-1]:points[i+1]-points[i-1]).normalized;
                Vector3 reference=Mathf.Abs(Vector3.Dot(tangent,Vector3.up))>0.92f?Vector3.right:Vector3.up;
                Vector3 normal=Vector3.Cross(tangent,reference).normalized;
                Vector3 binormal=Vector3.Cross(tangent,normal).normalized;
                for(int side=0;side<sides;side++)
                {
                    float angle=side/(float)sides*Mathf.PI*2f;
                    Vector3 radial=normal*Mathf.Cos(angle)+binormal*Mathf.Sin(angle);
                    vertices.Add(points[i]+radial*radius);
                    uvs.Add(new Vector2(side/(float)sides,i/(float)(points.Count-1)));
                }
            }
            for(int i=0;i<points.Count-1;i++)
            for(int side=0;side<sides;side++)
            {
                int a=i*sides+side;
                int b=i*sides+(side+1)%sides;
                int c=(i+1)*sides+side;
                int d=(i+1)*sides+(side+1)%sides;
                triangles.Add(a);triangles.Add(c);triangles.Add(b);
                triangles.Add(b);triangles.Add(c);triangles.Add(d);
            }
            Mesh mesh=new Mesh{name=name+" mesh"};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uvs);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string meshPath=MeshRoot+"/RB_PropTube_"+Guid.NewGuid().ToString("N")+".asset";
            AssetDatabase.CreateAsset(mesh,meshPath);
            GameObject go=new GameObject(name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            MeshRenderer renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.receiveShadows=true;
        }

        private static Vector3[] Circle(Vector3 centre,float radiusX,float radiusZ,int segments)
        {
            Vector3[] points=new Vector3[segments+1];
            for(int i=0;i<=segments;i++)
            {
                float a=i/(float)segments*Mathf.PI*2f;
                points[i]=centre+new Vector3(Mathf.Cos(a)*radiusX,0f,Mathf.Sin(a)*radiusZ);
            }
            return points;
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            string parent=Path.GetDirectoryName(path).Replace("\\","/");
            string leaf=Path.GetFileName(path);
            if(!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,leaf);
        }
    }
}
#endif
