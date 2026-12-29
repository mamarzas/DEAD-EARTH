// DEAD-EARTH generated asset batch.
// Run from Unity: DEAD-EARTH > Production > Build Red Bay Asset Batch.
// This creates assets only; it does not edit scenes, missions, saves or Ajax.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    public static class DeadEarthAssetBatchBuilder
    {
        private const int SampleRate = 48000;
        private const int IconCell = 256;
        private const int AtlasColumns = 5;
        private const int AtlasRows = 4;
        private const string Root = "Assets/Generated/DEAD_EARTH_AssetBatch";
        private const string PrefabRoot = Root + "/Prefabs/RedBay";
        private const string MaterialRoot = Root + "/Materials";
        private const string IconRoot = "Assets/Resources/Art/Inventory";
        private const string MusicRoot = "Assets/Resources/Audio/Music";
        private const string SfxRoot = "Assets/Resources/Audio/SFX/Generated";

        private static readonly string[] IconNames =
        {
            "AmmoCrate","FieldCase","FuelDrum","Sandbag","Generator",
            "RelayTerminal","RadioMast","WaterJerrycan","MedicalCase","FieldStretcher",
            "RoadFlare","QuarantineSign","EvidenceLocker","CoastalBeacon","RadioHandset",
            "Compass","AccessCard","Respirator","BatteryPack","FieldMap"
        };

        private static readonly Color32 Ink = new Color32(16,27,34,255);
        private static readonly Color32 Panel = new Color32(22,36,42,255);
        private static readonly Color32 Slate = new Color32(41,56,61,255);
        private static readonly Color32 Olive = new Color32(89,99,77,255);
        private static readonly Color32 Canvas = new Color32(154,150,127,255);
        private static readonly Color32 Bone = new Color32(229,224,210,255);
        private static readonly Color32 Orange = new Color32(216,121,66,255);
        private static readonly Color32 Teal = new Color32(120,169,164,255);
        private static readonly Color32 Rust = new Color32(124,74,52,255);
        private static readonly Color32 Rubber = new Color32(8,14,17,255);

        private static readonly Dictionary<string, Material> Materials =
            new Dictionary<string, Material>(StringComparer.Ordinal);

        [MenuItem("DEAD-EARTH/Production/Build Red Bay Asset Batch")]
        public static void BuildAll()
        {
            if (!EditorDestructiveOperationGuard.Confirm(
                "Build the Red Bay asset batch: create or refresh inventory atlas and catalogue, prop prefabs/materials, two music cues and six SFX files. Existing files at these generated/resource paths may be replaced.",
                Root, PrefabRoot, MaterialRoot, IconRoot, MusicRoot, SfxRoot,
                "Assets/Resources/Audio/SFX"))
                return;

            EnsureFolder("Assets/Generated");
            EnsureFolder(Root);
            EnsureFolder(PrefabRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(IconRoot);
            EnsureFolder(MusicRoot);
            EnsureFolder("Assets/Resources/Audio/SFX");
            EnsureFolder(SfxRoot);

            BuildMaterials();
            BuildIconAtlas();
            BuildAudio();
            BuildPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureAudioImporters();

            Debug.Log(
                "DEAD-EARTH asset batch created: 20 inventory/evidence icons, " +
                "16 modular Red Bay prop prefabs, 2 scheduled non-looping score cues and 6 one-shot SFX. " +
                "No scenes, missions, saves or Ajax assets were modified.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\","/");
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent))
                AssetDatabase.CreateFolder(parent, leaf);
        }

        private static Material GetMaterial(string key, Color color, float metallic, float smoothness)
        {
            if (Materials.TryGetValue(key, out Material cached) && cached) return cached;
            string path = MaterialRoot + "/" + key + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                Materials[key] = material;
                return material; // Preserve any artist edits to generated material assets.
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            material = new Material(shader) { name = key };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            Materials[key] = material;
            return material;
        }

        private static void BuildMaterials()
        {
            GetMaterial("MAT_Blacktide_FadedOlive", new Color32(59,70,58,255), .32f, .22f);
            GetMaterial("MAT_Oxidised_Gunmetal", new Color32(32,42,45,255), .72f, .42f);
            GetMaterial("MAT_Worn_Field_Canvas", new Color32(138,128,106,255), 0f, .08f);
            GetMaterial("MAT_Black_Rubber", new Color32(10,14,15,255), .02f, .04f);
            GetMaterial("MAT_Coastal_Rust", new Color32(124,67,43,255), .48f, .16f);
            GetMaterial("MAT_Rescue_Orange", new Color32(192,96,55,255), .12f, .28f);
            GetMaterial("MAT_Faded_Stencil", new Color32(185,177,154,255), .08f, .18f);
            GetMaterial("MAT_Signal_Teal", new Color32(63,135,130,255), .24f, .5f);
            GetMaterial("MAT_Smoked_Glass", new Color32(18,42,45,255), .35f, .72f);
            GetMaterial("MAT_Weathered_Concrete", new Color32(105,111,103,255), .03f, .06f);
        }

        private static GameObject Part(
            Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 dimensions, Material material,
            Quaternion rotation = default)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation.Equals(default(Quaternion)) ? Quaternion.identity : rotation;
            part.transform.localScale = type == PrimitiveType.Cylinder
                ? new Vector3(dimensions.x * 2f, dimensions.y * .5f, dimensions.z * 2f)
                : dimensions;

            Collider collider = part.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            return part;
        }

        private static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Material m) =>
            Part(p,n,PrimitiveType.Cube,pos,size,m);

        private static GameObject Cylinder(Transform p, string n, Vector3 pos, float radius,
            float height, Material m, Quaternion rotation = default) =>
            Part(p,n,PrimitiveType.Cylinder,pos,new Vector3(radius,height,radius),m,rotation);

        private static GameObject Rod(Transform p, string n, Vector3 a, Vector3 b,
            float radius, Material m)
        {
            Vector3 delta = b-a;
            GameObject rod = Cylinder(p,n,(a+b)*.5f,radius,delta.magnitude,m,
                Quaternion.FromToRotation(Vector3.up,delta.normalized));
            return rod;
        }

        private static void SavePrefab(string name, Vector3 colliderCenter, Vector3 colliderSize,
            Action<Transform> build)
        {
            string path = PrefabRoot + "/DE_" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return; // Never overwrite an artist-adjusted prefab.
            GameObject root = new GameObject("DE_" + name);
            try
            {
                build(root.transform);
                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.center = colliderCenter;
                collider.size = colliderSize;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildPrefabs()
        {
            Material olive=Materials["MAT_Blacktide_FadedOlive"];
            Material metal=Materials["MAT_Oxidised_Gunmetal"];
            Material canvas=Materials["MAT_Worn_Field_Canvas"];
            Material rubber=Materials["MAT_Black_Rubber"];
            Material rust=Materials["MAT_Coastal_Rust"];
            Material orange=Materials["MAT_Rescue_Orange"];
            Material bone=Materials["MAT_Faded_Stencil"];
            Material teal=Materials["MAT_Signal_Teal"];
            Material glass=Materials["MAT_Smoked_Glass"];
            Material concrete=Materials["MAT_Weathered_Concrete"];

            SavePrefab("AmmoCrate",new Vector3(0,.36f,0),new Vector3(1.12f,.78f,.76f),p =>
            {
                Box(p,"Crate_Body",new Vector3(0,.36f,0),new Vector3(1.05f,.68f,.72f),olive);
                foreach(float z in new[]{.12f,.60f}) Box(p,"Steel_Rail",new Vector3(0,z,-.352f),new Vector3(1.08f,.035f,.065f),metal);
                foreach(float x in new[]{-.42f,.42f}) Box(p,"Corner_Strap",new Vector3(x,.37f,0),new Vector3(.055f,.72f,.74f),metal);
                Box(p,"Stencil_Plate",new Vector3(0,.47f,-.374f),new Vector3(.38f,.012f,.16f),bone);
                foreach(float x in new[]{-.42f,.42f}) foreach(float z in new[]{.08f,.64f})
                    Cylinder(p,"Rivet",new Vector3(x,z,-.386f),.018f,.012f,orange,Quaternion.Euler(90,0,0));
            });

            SavePrefab("FieldCase",new Vector3(0,.26f,0),new Vector3(.86f,.58f,.52f),p =>
            {
                Box(p,"Case_Shell",new Vector3(0,.23f,0),new Vector3(.78f,.46f,.48f),canvas);
                Box(p,"Recessed_Lid",new Vector3(0,.49f,0),new Vector3(.76f,.09f,.46f),olive);
                foreach(float x in new[]{-.25f,.25f})
                {
                    Box(p,"Latch",new Vector3(x,.30f,-.249f),new Vector3(.09f,.13f,.025f),metal);
                    Cylinder(p,"Latch_Pivot",new Vector3(x,.32f,-.27f),.018f,.025f,orange,Quaternion.Euler(90,0,0));
                }
                Box(p,"Handle",new Vector3(0,.54f,-.28f),new Vector3(.22f,.045f,.045f),rubber);
            });

            SavePrefab("FuelDrum",new Vector3(0,.48f,0),new Vector3(.66f,.98f,.66f),p =>
            {
                Cylinder(p,"Drum_Shell",new Vector3(0,.48f,0),.29f,.92f,olive);
                Cylinder(p,"Upper_Rolled_Hoop",new Vector3(0,.78f,0),.302f,.035f,metal);
                Cylinder(p,"Lower_Rolled_Hoop",new Vector3(0,.18f,0),.302f,.035f,metal);
                Cylinder(p,"Top_Bung",new Vector3(0,.95f,.105f),.055f,.025f,metal);
                Cylinder(p,"Safety_Bung",new Vector3(-.12f,.95f,-.08f),.032f,.025f,orange);
            });

            SavePrefab("SandbagBarricade",new Vector3(0,.40f,0),new Vector3(2.2f,.9f,.62f),p =>
            {
                for(int row=0;row<3;row++) for(int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*.49f+(row%2==0?0:.22f);
                    Box(p,"Filled_Sandbag",new Vector3(x,.15f+row*.27f,0),new Vector3(.53f,.27f,.43f),canvas);
                }
            });

            SavePrefab("ConcreteBarrier",new Vector3(0,.39f,0),new Vector3(2.2f,.84f,.78f),p =>
            {
                Box(p,"Barrier_Foot",new Vector3(0,.18f,0),new Vector3(2.1f,.36f,.72f),concrete);
                Box(p,"Barrier_Crown",new Vector3(0,.56f,0),new Vector3(1.44f,.42f,.50f),concrete);
                foreach(float x in new[]{-.55f,.55f})
                    Box(p,"Reflective_Warning_Panel",new Vector3(x,.45f,-.258f),new Vector3(.28f,.12f,.018f),orange);
            });

            SavePrefab("RazorWireFence",new Vector3(0,.72f,0),new Vector3(2.3f,1.5f,.2f),p =>
            {
                foreach(float x in new[]{-1f,0f,1f})
                    Rod(p,"Fence_Post",new Vector3(x,0,0),new Vector3(x,1.42f,0),.035f,metal);
                foreach(float y in new[]{.48f,.92f,1.34f})
                    Rod(p,"Tension_Rail",new Vector3(-1.08f,y,0),new Vector3(1.08f,y,0),.018f,metal);
                for(int i=0;i<31;i++)
                {
                    float x=-1.02f+i*.068f; float y=.65f+.22f*Mathf.Sin(i*.62f);
                    Rod(p,"Barbed_Strand",new Vector3(x,y,0),new Vector3(x+.065f,y+.045f,0),.009f,rust);
                    if(i%3==0) Rod(p,"Razor_Barb",new Vector3(x,y,0),new Vector3(x-.07f,y+.09f,0),.008f,metal);
                }
            });

            SavePrefab("DieselGenerator",new Vector3(0,.39f,0),new Vector3(1.12f,.84f,.72f),p =>
            {
                Box(p,"Generator_Chassis",new Vector3(0,.39f,0),new Vector3(1.05f,.68f,.62f),olive);
                Box(p,"Front_Grille_Recess",new Vector3(0,.42f,-.32f),new Vector3(.58f,.40f,.018f),rubber);
                for(int i=0;i<9;i++) Box(p,"Cooling_Slat",new Vector3(-.25f+i*.062f,.42f,-.34f),new Vector3(.018f,.33f,.012f),metal);
                Box(p,"Control_Panel",new Vector3(.34f,.43f,-.325f),new Vector3(.23f,.28f,.022f),metal);
                foreach(Vector3 pos in new[]{new Vector3(.29f,.49f,-.344f),new Vector3(.39f,.49f,-.344f),new Vector3(.29f,.36f,-.344f)})
                    Cylinder(p,"Control_Lamp",pos,.028f,.018f,teal,Quaternion.Euler(90,0,0));
                Cylinder(p,"Exhaust_Stack",new Vector3(-.38f,.79f,.10f),.055f,.26f,metal);
            });

            SavePrefab("RelayTerminal",new Vector3(0,.82f,0),new Vector3(.78f,1.72f,.60f),p =>
            {
                Box(p,"Terminal_Pedestal",new Vector3(0,.15f,0),new Vector3(.72f,.30f,.55f),metal);
                Box(p,"Terminal_Housing",new Vector3(0,.86f,0),new Vector3(.64f,1.25f,.42f),olive);
                Box(p,"Display_Bezel",new Vector3(0,1.05f,-.218f),new Vector3(.48f,.36f,.025f),rubber);
                Box(p,"Display_Glass",new Vector3(0,1.05f,-.235f),new Vector3(.41f,.29f,.012f),glass);
                for(int i=0;i<3;i++) Box(p,"Telemetry_Bar",new Vector3(-.12f+i*.12f,1.05f,-.246f),new Vector3(.035f,.12f,.008f),teal);
                for(int i=0;i<4;i++) Cylinder(p,"Keypad_Key",new Vector3(-.15f+(i%2)*.10f,.73f-(i/2)*.09f,-.23f),.025f,.018f,orange,Quaternion.Euler(90,0,0));
            });

            SavePrefab("RadioMast",new Vector3(0,1.2f,0),new Vector3(1.25f,2.5f,1.25f),p =>
            {
                Cylinder(p,"Mast_Base",new Vector3(0,.12f,0),.34f,.22f,metal);
                Rod(p,"Mast_Lower",new Vector3(0,.22f,0),new Vector3(0,1.75f,0),.035f,metal);
                foreach(float y in new[]{.42f,.88f,1.34f}) Cylinder(p,"Mast_Collar",new Vector3(0,y,0),.05f,.025f,orange);
                for(int i=0;i<4;i++)
                {
                    float a=i*Mathf.PI*.5f;
                    Rod(p,"Guy_Wire",new Vector3(0,1.65f,0),new Vector3(.58f*Mathf.Cos(a),.08f,.58f*Mathf.Sin(a)),.009f,rust);
                }
                Rod(p,"Antenna_Whip",new Vector3(0,1.70f,0),new Vector3(0,2.4f,0),.012f,metal);
            });

            SavePrefab("WaterJerrycan",new Vector3(0,.35f,0),new Vector3(.45f,.78f,.33f),p =>
            {
                Box(p,"Can_Body",new Vector3(0,.27f,0),new Vector3(.39f,.54f,.27f),olive);
                Box(p,"Can_Shoulder",new Vector3(0,.55f,0),new Vector3(.30f,.16f,.25f),olive);
                Box(p,"Carry_Handle",new Vector3(0,.69f,0),new Vector3(.18f,.07f,.09f),rubber);
                Cylinder(p,"Cap",new Vector3(0,.57f,-.11f),.045f,.04f,metal,Quaternion.Euler(90,0,0));
                Box(p,"Water_Stencil",new Vector3(0,.28f,-.139f),new Vector3(.18f,.09f,.01f),bone);
            });

            SavePrefab("MedicalCase",new Vector3(0,.23f,0),new Vector3(.70f,.52f,.48f),p =>
            {
                Box(p,"Medical_Shell",new Vector3(0,.20f,0),new Vector3(.64f,.40f,.42f),bone);
                Box(p,"Medical_Lid",new Vector3(0,.43f,0),new Vector3(.62f,.08f,.40f),canvas);
                Box(p,"Rescue_Cross_V",new Vector3(0,.27f,-.214f),new Vector3(.07f,.20f,.012f),orange);
                Box(p,"Rescue_Cross_H",new Vector3(0,.27f,-.218f),new Vector3(.20f,.07f,.012f),orange);
                foreach(float x in new[]{-.2f,.2f}) Box(p,"Case_Latch",new Vector3(x,.39f,-.218f),new Vector3(.07f,.08f,.018f),metal);
            });

            SavePrefab("FieldStretcher",new Vector3(0,.36f,0),new Vector3(2.1f,.72f,.72f),p =>
            {
                Box(p,"Canvas_Bed",new Vector3(0,.49f,0),new Vector3(1.82f,.055f,.58f),canvas);
                foreach(float x in new[]{-.82f,.82f})
                {
                    Rod(p,"Stretcher_Leg",new Vector3(x,.05f,0),new Vector3(x,.48f,0),.025f,metal);
                    Rod(p,"Cross_Brace",new Vector3(x-.14f,.16f,0),new Vector3(x+.14f,.34f,0),.018f,metal);
                    Box(p,"Carry_Handle",new Vector3(x,.47f,0),new Vector3(.18f,.08f,.11f),rubber);
                }
                Rod(p,"Stretcher_Rail",new Vector3(-.98f,.47f,0),new Vector3(.98f,.47f,0),.028f,metal);
            });

            SavePrefab("RoadFlare",new Vector3(0,.22f,0),new Vector3(.14f,.50f,.14f),p =>
            {
                Cylinder(p,"Flare_Body",new Vector3(0,.20f,0),.045f,.42f,orange);
                Cylinder(p,"Flare_Cap",new Vector3(0,.42f,0),.048f,.06f,metal);
                Cylinder(p,"Ignition_Collar",new Vector3(0,.12f,0),.05f,.05f,bone);
            });

            SavePrefab("QuarantineSign",new Vector3(0,.65f,0),new Vector3(1.3f,1.35f,.2f),p =>
            {
                Rod(p,"Sign_Post",new Vector3(0,.02f,0),new Vector3(0,1.25f,0),.035f,metal);
                Box(p,"Sign_Plate",new Vector3(0,.95f,-.025f),new Vector3(1.18f,.68f,.08f),metal);
                Box(p,"Sign_Inset",new Vector3(0,.95f,-.071f),new Vector3(1.08f,.58f,.012f),canvas);
                Box(p,"Hazard_Stripe",new Vector3(0,.72f,-.082f),new Vector3(.96f,.07f,.01f),orange);
                foreach(float x in new[]{-.22f,0f,.22f})
                    Box(p,"Three_Impulse_Mark",new Vector3(x,1.03f,-.09f),new Vector3(.055f,.19f,.012f),teal);
            });

            SavePrefab("EvidenceLocker",new Vector3(0,.72f,0),new Vector3(.98f,1.5f,.70f),p =>
            {
                Box(p,"Locker_Carcass",new Vector3(0,.72f,0),new Vector3(.90f,1.42f,.62f),olive);
                Box(p,"Door_Inset",new Vector3(0,.74f,-.32f),new Vector3(.74f,1.18f,.018f),metal);
                Box(p,"Evidence_Window",new Vector3(0,1.03f,-.337f),new Vector3(.42f,.34f,.012f),glass);
                foreach(float y in new[]{.36f,.48f}) Box(p,"Shelf_Line",new Vector3(0,y,-.35f),new Vector3(.57f,.018f,.012f),bone);
                Cylinder(p,"Locker_Handle",new Vector3(.27f,.68f,-.37f),.04f,.04f,orange,Quaternion.Euler(90,0,0));
            });

            SavePrefab("CoastalBeacon",new Vector3(0,.60f,0),new Vector3(.62f,1.35f,.62f),p =>
            {
                Cylinder(p,"Concrete_Footing",new Vector3(0,.09f,0),.27f,.18f,canvas);
                Box(p,"Beacon_Body",new Vector3(0,.65f,0),new Vector3(.34f,1f,.34f),rust);
                Box(p,"Reflector_Panel",new Vector3(0,.74f,-.18f),new Vector3(.23f,.30f,.018f),bone);
                Cylinder(p,"Beacon_Cap",new Vector3(0,1.19f,0),.20f,.10f,metal);
                Cylinder(p,"Signal_Lens",new Vector3(0,1.0f,-.19f),.075f,.03f,teal,Quaternion.Euler(90,0,0));
            });
        }

        private static void BuildIconAtlas()
        {
            string path=IconRoot+"/DEAD_EARTH_InventoryAtlas.png";
            if(!File.Exists(path))
            {
                int width=IconCell*AtlasColumns, height=IconCell*AtlasRows;
                // sRGB texture: these are UI colors, not linear data maps.
                Texture2D texture=new Texture2D(width,height,TextureFormat.RGBA32,false,false);
                texture.name="DEAD_EARTH_InventoryAtlas";
                Color32[] pixels=new Color32[width*height];
                for(int i=0;i<pixels.Length;i++) pixels[i]=new Color32(0,0,0,0);

                for(int i=0;i<IconNames.Length;i++)
                {
                    int ox=(i%AtlasColumns)*IconCell;
                    int oy=(i/AtlasColumns)*IconCell;
                    DrawRect(pixels,width,ox+12,oy+12,IconCell-24,IconCell-24,Panel,true,10);
                    DrawRect(pixels,width,ox+20,oy+20,IconCell-40,IconCell-40,Slate,false,3);
                    DrawLine(pixels,width,ox+34,oy+48,ox+84,oy+48,Orange,5);
                    DrawLine(pixels,width,ox+172,oy+208,ox+222,oy+208,Teal,5);
                    DrawSymbol(pixels,width,ox,oy,i);
                }

                texture.SetPixels32(pixels);
                texture.Apply(false,false);
                File.WriteAllBytes(path,texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            // Recreate only a missing data map; preserve a hand-edited mapping.
            string jsonPath=IconRoot+"/InventoryIconAtlas.json";
            if(!File.Exists(jsonPath))
            {
                string[] json=new string[IconNames.Length];
                for(int i=0;i<IconNames.Length;i++)
                {
                    int x=(i%AtlasColumns)*IconCell;
                    int y=(i/AtlasColumns)*IconCell;
                    json[i]="    { \"id\": \""+IconNames[i]+"\", \"x\": "+x+", \"y\": "+y+", \"width\": 256, \"height\": 256 }";
                }
                File.WriteAllText(jsonPath,
                    "{\n  \"revision\": 1,\n  \"columns\": 5,\n  \"rows\": 4,\n  \"cellSize\": 256,\n  \"origin\": \"bottom-left\",\n  \"icons\": [\n"+string.Join(",\n",json)+"\n  ]\n}\n");
            }
        }

        private static void Set(Color32[] px,int width,int x,int y,Color32 c)
        {
            if(x<0||y<0||x>=width||y>=width*4/5) return;
            px[y*width+x]=c;
        }

        private static void DrawRect(Color32[] px,int width,int x,int y,int w,int h,Color32 c,bool filled,int thickness)
        {
            int height=width*AtlasRows/AtlasColumns;
            for(int yy=Mathf.Max(0,y);yy<Mathf.Min(height,y+h);yy++)
            for(int xx=Mathf.Max(0,x);xx<Mathf.Min(width,x+w);xx++)
            {
                bool edge=xx<x+thickness||xx>=x+w-thickness||yy<y+thickness||yy>=y+h-thickness;
                if(filled||edge) px[yy*width+xx]=c;
            }
        }

        private static void DrawLine(Color32[] px,int width,int x0,int y0,int x1,int y1,Color32 c,int thickness)
        {
            int dx=Mathf.Abs(x1-x0), sx=x0<x1?1:-1;
            int dy=-Mathf.Abs(y1-y0), sy=y0<y1?1:-1;
            int err=dx+dy;
            while(true)
            {
                for(int yy=-thickness/2;yy<=thickness/2;yy++)
                for(int xx=-thickness/2;xx<=thickness/2;xx++)
                {
                    int x=x0+xx,y=y0+yy;
                    if(x>=0&&y>=0&&x<width&&y<width*AtlasRows/AtlasColumns) px[y*width+x]=c;
                }
                if(x0==x1&&y0==y1) break;
                int e2=2*err;
                if(e2>=dy){err+=dy;x0+=sx;}
                if(e2<=dx){err+=dx;y0+=sy;}
            }
        }

        private static void DrawCircle(Color32[] px,int width,int cx,int cy,int radius,Color32 c,int thickness)
        {
            int r2=radius*radius, inner=Mathf.Max(0,radius-thickness);
            int i2=inner*inner;
            for(int y=-radius;y<=radius;y++) for(int x=-radius;x<=radius;x++)
            {
                int d=x*x+y*y;
                if(d<=r2&&d>=i2) Set(px,width,cx+x,cy+y,c);
            }
        }

        private static void DrawSymbol(Color32[] px,int width,int ox,int oy,int i)
        {
            int cx=ox+128, cy=oy+128;
            switch(i)
            {
                case 0: DrawRect(px,width,cx-68,cy-45,136,92,Olive,true,10); DrawLine(px,width,cx-68,cy-5,cx+68,cy-5,Orange,10); DrawLine(px,width,cx-28,cy-45,cx-28,cy+47,Bone,7); DrawLine(px,width,cx+28,cy-45,cx+28,cy+47,Bone,7); break;
                case 1: DrawRect(px,width,cx-70,cy-36,140,80,Canvas,true,10); DrawRect(px,width,cx-28,cy+44,56,25,Orange,false,8); DrawRect(px,width,cx-30,cy-10,60,24,Teal,false,6); break;
                case 2: DrawRect(px,width,cx-48,cy-72,96,144,Olive,true,12); DrawLine(px,width,cx-48,cy-42,cx+48,cy-42,Orange,9); DrawLine(px,width,cx-48,cy+42,cx+48,cy+42,Bone,8); DrawCircle(px,width,cx+18,cy+60,12,Teal,7); break;
                case 3: for(int row=0;row<3;row++)for(int col=0;col<3;col++)DrawRect(px,width,cx-68+col*45+(row%2)*20,cy-52+row*42,55,36,Canvas,false,8); break;
                case 4: DrawRect(px,width,cx-75,cy-48,150,96,Olive,true,10); for(int k=0;k<5;k++)DrawLine(px,width,cx-42+k*19,cy-25,cx-42+k*19,cy+25,Bone,6); DrawRect(px,width,cx+30,cy-26,32,52,Orange,false,7); break;
                case 5: DrawRect(px,width,cx-60,cy-68,120,136,Olive,true,10); DrawRect(px,width,cx-43,cy+2,86,42,Teal,false,7); for(int k=0;k<3;k++)DrawLine(px,width,cx-24+k*24,cy+10,cx-24+k*24,cy+35,Teal,6); break;
                case 6: DrawLine(px,width,cx,cy-72,cx,cy+72,Bone,8); DrawLine(px,width,cx,cy+58,cx-58,cy-65,Teal,6); DrawLine(px,width,cx,cy+58,cx+58,cy-65,Teal,6); DrawLine(px,width,cx-40,cy-10,cx+40,cy-10,Orange,7); DrawCircle(px,width,cx,cy+72,15,Orange,6); break;
                case 7: DrawRect(px,width,cx-48,cy-64,96,120,Olive,true,12); DrawRect(px,width,cx-26,cy+48,52,28,Teal,false,7); DrawCircle(px,width,cx+42,cy+35,12,Orange,6); break;
                case 8: DrawRect(px,width,cx-70,cy-40,140,80,Bone,true,10); DrawRect(px,width,cx-12,cy-28,24,56,Orange,true,4); DrawRect(px,width,cx-30,cy-10,60,20,Orange,true,4); break;
                case 9: DrawLine(px,width,cx-72,cy+35,cx+72,cy+35,Bone,12); DrawLine(px,width,cx-72,cy-35,cx+72,cy-35,Bone,12); DrawLine(px,width,cx-62,cy-60,cx-62,cy+60,Teal,8); DrawLine(px,width,cx+62,cy-60,cx+62,cy+60,Teal,8); DrawLine(px,width,cx-55,cy-35,cx-30,cy-70,Orange,7); DrawLine(px,width,cx+55,cy-35,cx+30,cy-70,Orange,7); break;
                case 10: DrawLine(px,width,cx,cy-65,cx,cy+55,Orange,18); DrawCircle(px,width,cx,cy+67,20,Orange,10); DrawLine(px,width,cx-28,cy-65,cx+28,cy-65,Bone,8); break;
                case 11: DrawLine(px,width,cx-60,cy-48,cx,cy+68,Orange,10); DrawLine(px,width,cx,cy+68,cx+60,cy-48,Orange,10); DrawLine(px,width,cx+60,cy-48,cx-60,cy-48,Orange,10); DrawLine(px,width,cx,cy+25,cx,cy-10,Bone,8); DrawCircle(px,width,cx,cy-29,5,Bone,5); break;
                case 12: DrawRect(px,width,cx-58,cy-74,116,148,Olive,true,10); DrawRect(px,width,cx-40,cy-45,80,45,Teal,false,6); DrawLine(px,width,cx-36,cy-2,cx+36,cy-2,Bone,7); DrawLine(px,width,cx-36,cy+27,cx+36,cy+27,Bone,7); DrawCircle(px,width,cx+42,cy-25,9,Orange,6); break;
                case 13: DrawRect(px,width,cx-28,cy-62,56,112,Rust,true,10); DrawCircle(px,width,cx,cy+62,52,Teal,8); DrawCircle(px,width,cx,cy+62,20,Orange,8); break;
                case 14: DrawRect(px,width,cx-55,cy-58,110,116,Slate,false,12); DrawCircle(px,width,cx,cy+5,28,Orange,8); DrawLine(px,width,cx,cy+60,cx,cy+82,Teal,8); break;
                case 15: DrawCircle(px,width,cx,cy,70,Bone,8); DrawCircle(px,width,cx,cy,52,Teal,5); DrawLine(px,width,cx,cy+55,cx+26,cy-18,Orange,12); DrawLine(px,width,cx+26,cy-18,cx,cy,Orange,8); break;
                case 16: DrawRect(px,width,cx-72,cy-42,144,84,Slate,true,10); DrawRect(px,width,cx-52,cy-22,48,42,Teal,false,6); DrawLine(px,width,cx+12,cy+18,cx+52,cy+18,Bone,7); DrawLine(px,width,cx+12,cy-8,cx+52,cy-8,Orange,7); break;
                case 17: DrawCircle(px,width,cx,cy,64,Bone,10); DrawCircle(px,width,cx-42,cy,25,Teal,8); DrawCircle(px,width,cx+42,cy,25,Teal,8); DrawLine(px,width,cx-25,cy-42,cx+25,cy-42,Orange,8); break;
                case 18: DrawRect(px,width,cx-45,cy-65,90,130,Slate,true,10); DrawRect(px,width,cx-18,cy+65,36,14,Orange,true,3); DrawLine(px,width,cx+14,cy+38,cx-18,cy-2,Teal,12); DrawLine(px,width,cx-18,cy-2,cx+10,cy-2,Teal,12); DrawLine(px,width,cx+10,cy-2,cx-10,cy-48,Teal,12); break;
                case 19: DrawRect(px,width,cx-70,cy-68,140,136,Canvas,true,9); DrawLine(px,width,cx-52,cy+32,cx+52,cy+32,Slate,6); DrawLine(px,width,cx-52,cy+5,cx+25,cy+5,Slate,6); DrawLine(px,width,cx-52,cy-42,cx+48,cy+42,Olive,8); DrawCircle(px,width,cx+30,cy+28,12,Orange,6); break;
            }
        }

        private static void BuildAudio()
        {
            WriteMusic("Three_Impulses",false);
            WriteMusic("Blacktide_Pressure",true);
            WriteSfx("DE_ThreeImpulse_Signal",0);
            WriteSfx("DE_EchoTrace_Pulse",1);
            WriteSfx("DE_Relay_PowerOn",2);
            WriteSfx("DE_Evidence_Seal",3);
            WriteSfx("DE_Quarantine_Gate",4);
            WriteSfx("DE_Radio_CarrierLost",5);
        }

        private static float QuantizeFrequency(float frequency,int durationSeconds) =>
            Mathf.Round(frequency*durationSeconds)/durationSeconds;

        private static void WriteMusic(string fileName,bool pressure)
        {
            string path=MusicRoot+"/"+fileName+".wav";
            string oggPath=MusicRoot+"/"+fileName+".ogg";
            if(File.Exists(oggPath)||File.Exists(path)) return; // Never overwrite a supplied or hand-edited music file.
            const int duration=48;
            int frames=SampleRate*duration;
            using(FileStream stream=new FileStream(path,FileMode.Create,FileAccess.Write))
            using(BinaryWriter writer=new BinaryWriter(stream))
            {
                WriteWavHeader(writer,frames,2,SampleRate);
                // Distinct emergency fallbacks: Blacktide = F# Phrygian; Three Impulses = D Dorian.
                float[] frequencies=pressure
                    ? new[]{46.25f,92.5f,98f,110f,138.59f,164.81f}
                    : new[]{36.71f,55f,73.42f,82.41f,110f,146.83f};
                float[] gains=pressure
                    ? new[]{.21f,.13f,.11f,.075f,.045f,.035f}
                    : new[]{.19f,.11f,.09f,.07f,.045f,.035f};
                float[] knockAt={1.2f,1.42f,1.73f};
                float[] knockFreq=pressure?new[]{480f,390f,610f}:new[]{640f,520f,720f};
                for(int i=0;i<frames;i++)
                {
                    float t=(float)i/SampleRate;
                    float sample=0f;
                    for(int k=0;k<frequencies.Length;k++)
                    {
                        float f=QuantizeFrequency(frequencies[k],duration);
                        float slow=.58f+.16f*Mathf.Sin(2*Mathf.PI*t/24f+k*.7f)+
                            .07f*Mathf.Sin(2*Mathf.PI*t/12f+k*1.1f);
                        sample+=gains[k]*slow*(
                            Mathf.Sin(2*Mathf.PI*f*t+k*.3f)+
                            .24f*Mathf.Sin(2*Mathf.PI*2*f*t+k*.9f)+
                            .09f*Mathf.Sin(2*Mathf.PI*3*f*t+k*.4f));
                    }
                    float shimmer=Mathf.Sin(2*Mathf.PI*4f*t/duration);
                    sample+=(pressure ? .03f : .045f)*shimmer*shimmer*
                        Mathf.Sin(2*Mathf.PI*QuantizeFrequency(pressure?369.99f:329.63f,duration)*t);
                    float wind=.35f*Mathf.Sin(2*Mathf.PI*17f*t/duration)+
                        .22f*Mathf.Sin(2*Mathf.PI*23f*t/duration+1.3f)+
                        .12f*Mathf.Sin(2*Mathf.PI*31f*t/duration+2.1f);
                    sample+=wind*(pressure ? .075f : .055f)*(.72f+.28f*Mathf.Sin(2*Mathf.PI*3f*t/duration)*Mathf.Sin(2*Mathf.PI*3f*t/duration));
                    float phase=t%16f;
                    for(int k=0;k<3;k++)
                    {
                        float dt=phase-knockAt[k];
                        if(dt>=0f&&dt<.85f)
                        {
                            float f=QuantizeFrequency(knockFreq[k],duration);
                            float ring=Mathf.Sin(2*Mathf.PI*f*dt)+
                                .38f*Mathf.Sin(2*Mathf.PI*QuantizeFrequency(f*2.71f,duration)*dt+.3f);
                            sample+=ring*Mathf.Exp(-dt*(5.2f+k*.4f))*(pressure ? .035f : .045f);
                        }
                    }
                    float trem=.9f+.1f*Mathf.Sin(2*Mathf.PI*3f*t/duration);
                    sample*=trem;
                    // Procedural emergency fallback must never start or stop at full level.
                    // Match the authored one-shot policy with a 10 s intro and 9 s outro.
                    float fadeIn=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/10f));
                    // The previous expression used (duration - t) and therefore
                    // inverted the outro: it muted the cue for most of its body and
                    // faded it UP at the end. Progress must run from 0 to 1 over the
                    // final nine seconds so every generated score terminates at silence.
                    float fadeOut=Mathf.SmoothStep(
                        0f,1f,Mathf.Clamp01((t-(duration-9f))/9f));
                    sample*=fadeIn*(1f-fadeOut);
                    float side=.018f*Mathf.Sin(2*Mathf.PI*5f*t/duration+1.1f);
                    float left=Mathf.Clamp((sample+side)*.72f,-.95f,.95f);
                    float right=Mathf.Clamp((sample-side)*.72f,-.95f,.95f);
                    // SmoothStep approaches zero asymptotically. Quantized PCM needs
                    // explicit boundary silence to guarantee click-safe file edges.
                    if (i == 0 || i == frames - 1)
                    {
                        left = 0f;
                        right = 0f;
                    }
                    writer.Write((short)(left*32767f));
                    writer.Write((short)(right*32767f));
                }
            }
        }

        private static void WriteSfx(string name,int kind)
        {
            string path=SfxRoot+"/"+name+".wav";
            string oggPath=SfxRoot+"/"+name+".ogg";
            if(File.Exists(oggPath)||File.Exists(path)) return;
            float duration=kind==4?3.1f:kind==2?2.8f:kind==0?2.3f:kind==1?1.9f:kind==3?1.25f:1.55f;
            int frames=Mathf.CeilToInt(duration*SampleRate);
            float[] threeAt={.12f,.42f,.86f}, threeFreq={610f,490f,720f}, threeAmp={.8f,.64f,.74f};
            float[] relayAt={.34f,.61f,1.06f};
            float[] evidenceAt={.08f,.19f,.42f}, evidenceFreq={1180f,720f,430f}, evidenceAmp={.32f,.2f,.1f};
            float[] gateAt={.22f,.44f,2.38f,2.62f}, gateFreq={170f,112f,88f,64f};
            using(FileStream stream=new FileStream(path,FileMode.Create,FileAccess.Write))
            using(BinaryWriter writer=new BinaryWriter(stream))
            {
                WriteWavHeader(writer,frames,1,SampleRate);
                for(int i=0;i<frames;i++)
                {
                    float t=(float)i/SampleRate;
                    float y=0f;
                    if(kind==0)
                    {
                        for(int k=0;k<3;k++){float dt=t-threeAt[k];if(dt>=0){y+=threeAmp[k]*(Mathf.Sin(2*Mathf.PI*threeFreq[k]*dt)*Mathf.Exp(-dt*7f)+.28f*Mathf.Sin(2*Mathf.PI*threeFreq[k]*2.4f*dt)*Mathf.Exp(-dt*12f)+.18f*Mathf.Sin(2*Mathf.PI*72f*dt)*Mathf.Exp(-dt*15f));}}
                    }
                    else if(kind==1)
                    {
                        float swell=Mathf.Sin(Mathf.Clamp01(t/duration)*Mathf.PI*.5f); 
                        y=.38f*Mathf.Sin(2*Mathf.PI*(170f*t+420f*t*t))*Mathf.Exp(-t*2.4f)+
                            .12f*Noise(i,31)*swell*swell*Mathf.Exp(-t*1.7f)+.22f*Mathf.Sin(2*Mathf.PI*48f*t)*Mathf.Exp(-t*3f);
                    }
                    else if(kind==2)
                    {
                        float rise=Mathf.Clamp01(t/1.3f);
                        y=.22f*Mathf.Sin(2*Mathf.PI*(44f+18f*rise)*t)+.09f*Mathf.Sin(2*Mathf.PI*(88f+36f*rise)*t);
                        y*=.25f+.75f*rise;y+=.035f*Noise(i,33);
                        for(int k=0;k<relayAt.Length;k++){float dt=t-relayAt[k];if(dt>=0)y+=.25f*Mathf.Sin(2*Mathf.PI*950f*dt)*Mathf.Exp(-dt*65f);}
                        y+=.07f*Mathf.Sin(2*Mathf.PI*(380f+220f*t)*t)*Mathf.Clamp01((t-1.1f)/.4f)*Mathf.Exp(-Mathf.Max(t-2f,0f)*2f);
                    }
                    else if(kind==3)
                    {
                        y=.22f*Noise(i,35)*Mathf.Exp(-t*18f)+.32f*Mathf.Sin(2*Mathf.PI*145f*t)*Mathf.Exp(-t*9f);
                        for(int k=0;k<3;k++){float dt=t-evidenceAt[k];if(dt>=0)y+=evidenceAmp[k]*Mathf.Sin(2*Mathf.PI*evidenceFreq[k]*dt)*Mathf.Exp(-dt*34f);}
                    }
                    else if(kind==4)
                    {
                        float move=Mathf.Clamp01(t/.6f)*Mathf.Clamp01((3f-t)/.8f);
                        y=.19f*Noise(i,37)*move+.11f*Mathf.Sin(2*Mathf.PI*(31f+9f*Mathf.Sin(2*Mathf.PI*t/3f))*t)*move+
                            .09f*Mathf.Sin(2*Mathf.PI*(74f+15f*t)*t)*move;
                        for(int k=0;k<4;k++){float dt=t-gateAt[k];if(dt>=0)y+=.3f*Mathf.Sin(2*Mathf.PI*gateFreq[k]*dt)*Mathf.Exp(-dt*8f);}
                    }
                    else
                    {
                        float gate=Mathf.Clamp01(t/.05f)*Mathf.Clamp01((duration-t)/.12f);
                        y=(.22f*Noise(i,39)+.08f*Mathf.Sin(2*Mathf.PI*(1250f-760f*t)*t))*gate+
                            .12f*Mathf.Sin(2*Mathf.PI*58f*t)*Mathf.Exp(-t*5f);
                    }
                    float attackSeconds=kind==4 ? .020f : kind==2 ? .012f :
                        (kind==1||kind==5) ? .010f : kind==0 ? .008f : .006f;
                    float releaseSeconds=kind==4 ? .30f : kind==2 ? .28f :
                        kind==5 ? .18f : kind==1 ? .16f : kind==0 ? .15f : .14f;
                    float attack=Mathf.Clamp01(t/attackSeconds);
                    float release=Mathf.Clamp01((duration-t)/releaseSeconds);
                    float envelope=attack*attack*release*release;
                    float sample=Mathf.Clamp(y*envelope*.82f,-.95f,.95f);
                    writer.Write((short)(sample*32767f));
                }
            }
        }

        private static float Noise(int index,int seed)
        {
            float x=Mathf.Sin((index+seed*7919)*12.9898f)*43758.5453f;
            return (x-Mathf.Floor(x))*2f-1f;
        }

        private static void WriteWavHeader(BinaryWriter writer,int frames,short channels,int sampleRate)
        {
            int dataSize=frames*channels*2;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36+dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);writer.Write((short)1);writer.Write(channels);
            writer.Write(sampleRate);writer.Write(sampleRate*channels*2);
            writer.Write((short)(channels*2));writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);
        }

        private static string ExistingAudioPath(string folder,string name)
        {
            string ogg=folder+"/"+name+".ogg";
            if(File.Exists(ogg)) return ogg;
            return folder+"/"+name+".wav";
        }

        private static void ConfigureAudioImporters()
        {
            ConfigureImporter(ExistingAudioPath(MusicRoot,"Three_Impulses"),true);
            ConfigureImporter(ExistingAudioPath(MusicRoot,"Blacktide_Pressure"),true);
            foreach(string name in new[]{
                "DE_ThreeImpulse_Signal","DE_EchoTrace_Pulse","DE_Relay_PowerOn",
                "DE_Evidence_Seal","DE_Quarantine_Gate","DE_Radio_CarrierLost"})
                ConfigureGeneratedSfxImporter(ExistingAudioPath(SfxRoot,name));
        }

        // The six authored Red Bay generated clips are stereo, not mono.
        // Keep their authored stereo image when the general asset batch is rerun.
        private static void ConfigureGeneratedSfxImporter(string path)
        {
            AudioImporter importer=AssetImporter.GetAtPath(path) as AudioImporter;
            if(!importer)return;
            AudioImporterSampleSettings settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat=AudioCompressionFormat.Vorbis;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;
            settings.quality=.82f;
            importer.defaultSampleSettings=settings;
            importer.forceToMono=false;
            importer.loadInBackground=false;
            importer.preloadAudioData=true;
            importer.SaveAndReimport();
        }

        private static void ConfigureImporter(string path,bool music)
        {
            AudioImporter importer=AssetImporter.GetAtPath(path) as AudioImporter;
            if(!importer)return;
            AudioImporterSampleSettings settings=importer.defaultSampleSettings;
            settings.loadType=music ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat=AudioCompressionFormat.Vorbis;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;
            settings.quality=music ? .72f : .78f;
            importer.defaultSampleSettings=settings;
            importer.forceToMono=!music;
            importer.loadInBackground=!music;
            importer.preloadAudioData=true;
            importer.SaveAndReimport();
        }
    }
}