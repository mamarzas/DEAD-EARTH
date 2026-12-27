#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Story;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Installs the authored Chapter 01 story landmarks into the canonical 1 km Red Bay world.
    /// Source geometry, PBR materials, prefab LODs and collision are built in Editor time only.
    /// </summary>
    public static class RedBayChapter01MapIntegration
    {
        private const string PrefabRoot = "Assets/Generated/RedBayChapter01Hero/Prefabs";
        private const string DefinitionRoot = "Assets/Generated/RedBayChapter01Hero/Definitions";
        private const string DefinitionPath = DefinitionRoot + "/EchoTrace_RedBay_SignalAnomaly.asset";
        private const string GroupName = "RED BAY | Chapter 01 Hero Assets";
        private const string EchoTracePrefabName = "DE_RB_EchoTraceRecorder_PF";
        private const string EchoTraceDefinitionId = "echo.redbay.signal-anomaly";

        private sealed class Placement
        {
            public string Id;
            public float X;
            public float Z;
            public float Yaw;
            public bool ExcludeTerrain;
            public float ExclusionWidth;
            public float ExclusionDepth;
        }

        private static readonly Placement[] Placements =
        {
            new Placement
            {
                Id = "DE_RB_HoldingAnnex",
                X = 8f, Z = 164f, Yaw = 0f,
                ExcludeTerrain = true, ExclusionWidth = 23f, ExclusionDepth = 14f
            },
            new Placement
            {
                Id = "DE_RB_RiverCaveMouth",
                X = 0f, Z = 224f, Yaw = 0f,
                ExcludeTerrain = false
            }
        };

        /// <summary>
        /// Builds story prefabs and installs them once under the world root.
        /// The terrain sampler is supplied by RedBayOpenWorldBuilder so every placement
        /// uses the exact same height function as the surrounding terrain.
        /// </summary>
        public static List<NavMeshBuildSource> BuildAndInstall(
            Transform worldRoot,
            TerrainData terrainData,
            Func<TerrainData, float, float, Vector3> sampleTerrain,
            List<Bounds> terrainExclusions)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            if (!terrainData) throw new ArgumentNullException(nameof(terrainData));
            if (sampleTerrain == null) throw new ArgumentNullException(nameof(sampleTerrain));
            if (terrainExclusions == null) throw new ArgumentNullException(nameof(terrainExclusions));

            RedBayChapter01HeroAssetBuilder.BuildAll();
            EchoTraceDefinition definition = EnsureEchoTraceDefinition();
            ConfigureEchoTracePrefab(definition);

            Transform oldGroup = worldRoot.Find(GroupName);
            if (oldGroup) UnityEngine.Object.DestroyImmediate(oldGroup.gameObject);

            GameObject groupObject = new GameObject(GroupName);
            groupObject.transform.SetParent(worldRoot, false);
            Transform group = groupObject.transform;

            var navSources = new List<NavMeshBuildSource>(256);
            foreach (Placement placement in Placements)
            {
                string prefabPath = PrefabRoot + "/" + placement.Id + "_PF.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab)
                    throw new InvalidOperationException("Required Chapter 01 hero prefab is missing: " + prefabPath);

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, worldRoot.gameObject.scene) as GameObject;
                if (!instance)
                    throw new InvalidOperationException("Could not instantiate Chapter 01 hero prefab: " + placement.Id);

                instance.name = "HERO | " + placement.Id + "_PF";
                instance.transform.SetParent(group, false);
                Vector3 ground = sampleTerrain(terrainData, placement.X, placement.Z);
                instance.transform.localPosition = ground;
                instance.transform.localRotation = Quaternion.Euler(0f, placement.Yaw, 0f);
                instance.transform.localScale = Vector3.one;

                MarkStatic(instance.transform);
                CollectMeshNavigationSources(instance.transform, navSources, placement.Id);

                if (placement.ExcludeTerrain)
                {
                    // The annex owns its own walkable foundation; remove the terrain beneath
                    // its shell and detention cage to prevent stacked NavMesh surfaces.
                    terrainExclusions.Add(new Bounds(
                        new Vector3(placement.X + 2.25f, 0f, placement.Z + .45f),
                        new Vector3(placement.ExclusionWidth, 240f, placement.ExclusionDepth)));
                }
            }

            // The recorder is a small handheld object; placing it directly on the ground
            // would make it visually disappear in the 1 km landscape. The weathered field
            // bench gives the evidence a believable forensic recovery context.
            Vector3 recorderGround = sampleTerrain(terrainData, 2f, 176f);
            GameObject benchObject = new GameObject("STORY | Echo Trace Field Workbench");
            benchObject.transform.SetParent(group, false);
            benchObject.transform.localPosition = recorderGround;
            BuildEchoTraceWorkbench(benchObject.transform);
            CollectMeshNavigationSources(benchObject.transform, navSources, "EchoTraceWorkbench");

            string recorderPath = PrefabRoot + "/" + EchoTracePrefabName + ".prefab";
            GameObject recorderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(recorderPath);
            if (!recorderPrefab)
                throw new InvalidOperationException("Echo Trace recorder prefab is missing: " + recorderPath);

            GameObject recorder = PrefabUtility.InstantiatePrefab(recorderPrefab, worldRoot.gameObject.scene) as GameObject;
            if (!recorder)
                throw new InvalidOperationException("Could not instantiate the Echo Trace recorder prefab.");

            recorder.name = "HERO | " + EchoTracePrefabName;
            recorder.transform.SetParent(group, false);
            recorder.transform.localPosition = recorderGround + Vector3.up * .84f;
            recorder.transform.localRotation = Quaternion.identity;
            recorder.transform.localScale = Vector3.one;
            MarkStatic(recorder.transform);

            AssetDatabase.SaveAssets();
            Debug.Log("[Red Bay Chapter 01 Integration] Installed Holding Annex, walk-through river cave, and persistent Echo Trace recorder/workbench. Hero mesh sources were registered before the full-world NavMesh bake.");
            return navSources;
        }

        private static EchoTraceDefinition EnsureEchoTraceDefinition()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/RedBayChapter01Hero");
            EnsureFolder(DefinitionRoot);

            EchoTraceDefinition definition = AssetDatabase.LoadAssetAtPath<EchoTraceDefinition>(DefinitionPath);
            if (!definition)
            {
                definition = ScriptableObject.CreateInstance<EchoTraceDefinition>();
                definition.name = "EchoTrace_RedBay_SignalAnomaly";
                definition.ConfigureRuntimeFallback(
                    EchoTraceDefinitionId,
                    "Red Bay Signal Anomaly",
                    "dlg.archive.01");
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }
            else
            {
                definition.ConfigureRuntimeFallback(
                    EchoTraceDefinitionId,
                    "Red Bay Signal Anomaly",
                    "dlg.archive.01");
                EditorUtility.SetDirty(definition);
            }

            return definition;
        }

        private static void ConfigureEchoTracePrefab(EchoTraceDefinition definition)
        {
            string path = PrefabRoot + "/" + EchoTracePrefabName + ".prefab";
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (!contents)
                throw new InvalidOperationException("Could not load Echo Trace recorder prefab contents: " + path);

            try
            {
                BoxCollider collider = contents.GetComponent<BoxCollider>();
                if (!collider) collider = contents.AddComponent<BoxCollider>();
                // The authored antenna raises the total object height to 235 mm.
                // Keep the pickup collider centred on the physical chassis/antenna envelope.
                collider.center = new Vector3(0f, .1175f, 0f);
                collider.size = new Vector3(.12f, .235f, .05f);

                EchoTraceInteractable interactable = contents.GetComponent<EchoTraceInteractable>();
                if (!interactable) interactable = contents.AddComponent<EchoTraceInteractable>();

                var serialized = new SerializedObject(interactable);
                SerializedProperty definitionProperty = serialized.FindProperty("definition");
                SerializedProperty objectiveProperty = serialized.FindProperty("objectiveId");
                SerializedProperty missionProperty = serialized.FindProperty("requiredMissionId");
                if (definitionProperty == null || objectiveProperty == null || missionProperty == null)
                    throw new InvalidOperationException("EchoTraceInteractable is missing its definition/objective binding fields.");

                definitionProperty.objectReferenceValue = definition;
                objectiveProperty.stringValue = "forest.trace";
                missionProperty.stringValue = "01-02";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void BuildEchoTraceWorkbench(Transform parent)
        {
            Material timber = RedBayRealismAssetBuilder.GetSurfaceMaterial("WeatheredTimber");
            Material oxide = RedBayRealismAssetBuilder.GetSurfaceMaterial("OxideSteel");
            if (!timber || !oxide)
                throw new InvalidOperationException("Red Bay WeatheredTimber/OxideSteel PBR materials must exist before hero integration.");

            AddBox(parent, "Workbench | salt-worn timber top",
                new Vector3(0f, .79f, 0f), new Vector3(1.20f, .10f, .76f), timber);
            AddBox(parent, "Workbench | steel drawer housing",
                new Vector3(0f, .61f, -.02f), new Vector3(.72f, .22f, .60f), oxide);
            AddBox(parent, "Workbench | drawer face",
                new Vector3(0f, .61f, -.335f), new Vector3(.68f, .15f, .025f), timber);
            AddBox(parent, "Workbench | drawer pull",
                new Vector3(0f, .62f, -.36f), new Vector3(.16f, .025f, .035f), oxide);

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                AddBox(parent, "Workbench | leg " + x + "_" + z,
                    new Vector3(x * .51f, .38f, z * .29f),
                    new Vector3(.065f, .72f, .065f), oxide);
            }

            AddBox(parent, "Workbench | rear stretcher",
                new Vector3(0f, .24f, .27f), new Vector3(.98f, .075f, .055f), oxide);
            AddBox(parent, "Workbench | field document tin",
                new Vector3(-.34f, .89f, .07f), new Vector3(.28f, .09f, .32f), oxide);
            AddBox(parent, "Workbench | faded evidence label",
                new Vector3(.36f, .846f, -.26f), new Vector3(.28f, .018f, .12f), timber);
            MarkStatic(parent);
        }

        private static void CollectMeshNavigationSources(
            Transform root,
            List<NavMeshBuildSource> sources,
            string ownerId)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                if (IsLod1(filter.transform, root)) continue;
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer) continue;

                bool walkableFoundation =
                    ownerId == "DE_RB_HoldingAnnex" &&
                    (filter.gameObject.name == "RaisedConcreteFoundation" ||
                     filter.gameObject.name == "CageConcretePad");

                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = filter.sharedMesh,
                    transform = filter.transform.localToWorldMatrix,
                    area = walkableFoundation ? 0 : 1
                });
            }
        }

        private static bool IsLod1(Transform value, Transform root)
        {
            Transform current = value;
            while (current && current != root)
            {
                if (current.name.StartsWith("LOD1_", StringComparison.Ordinal) ||
                    current.name.StartsWith("LOD1 |", StringComparison.Ordinal))
                    return true;
                current = current.parent;
            }
            return false;
        }

        private static void MarkStatic(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        private static void AddBox(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
