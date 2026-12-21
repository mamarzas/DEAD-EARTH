using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using DeadEarth.Characters;

namespace DeadEarth.EditorTools
{
    public sealed class CharacterModelCompatibilityReport
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> MissingModels = new List<string>();
        public int CheckedModels;
        public int CompatibleModels;

        public bool Passed => Errors.Count == 0 && MissingModels.Count == 0;
    }

    /// <summary>
    /// Audits imported expansion prefabs against the Unity Humanoid, skinning,
    /// geometry, material and preservation requirements. This tool never edits
    /// importer settings, remaps bones, re-compresses meshes or rewrites assets.
    /// </summary>
    public static class CharacterModelCompatibilityAudit
    {
        static readonly HumanBodyBones[] RequiredHumanoidBones =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightFoot
        };

        [MenuItem("DEAD-EARTH/Characters/Run 20-Character Model Compatibility Audit")]
        public static void RunFromMenu()
        {
            CharacterArchetypeCatalogData catalog = CharacterArchetypeCatalog.Load();
            CharacterModelCompatibilityReport report = Run(catalog);
            Log(report);
            EditorUtility.DisplayDialog(
                "DEAD-EARTH Character Audit",
                "Definitions checked: " + (catalog != null && catalog.entries != null ? catalog.entries.Length : 0) +
                "\nModels checked: " + report.CheckedModels +
                "\nCompatible models: " + report.CompatibleModels +
                "\nMissing models: " + report.MissingModels.Count +
                "\nErrors: " + report.Errors.Count +
                "\nWarnings: " + report.Warnings.Count +
                "\n\nFull report is in the Unity Console.",
                report.Passed ? "Audit passed" : "Review required");
        }

        public static CharacterModelCompatibilityReport Run(CharacterArchetypeCatalogData catalog)
        {
            var report = new CharacterModelCompatibilityReport();
            List<string> definitionErrors = CharacterArchetypeCatalog.Validate(catalog);
            foreach (string error in definitionErrors)
                report.Errors.Add("[Catalog] " + error);

            if (catalog == null || catalog.entries == null)
                return report;

            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry == null) continue;
                AuditEntry(entry, report);
            }
            return report;
        }

        static void AuditEntry(CharacterArchetypeDefinition entry, CharacterModelCompatibilityReport report)
        {
            string label = string.IsNullOrEmpty(entry.id) ? "(unnamed character)" : entry.id;
            if (string.IsNullOrEmpty(entry.prefabPath))
            {
                report.MissingModels.Add(label + ": no prefab path declared.");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath);
            if (prefab == null)
            {
                report.MissingModels.Add(label + ": " + entry.prefabPath);
                return;
            }

            report.CheckedModels++;
            var localErrors = new List<string>();
            var localWarnings = new List<string>();
            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(entry.prefabPath);
                if (root == null)
                {
                    localErrors.Add("Prefab contents could not be loaded.");
                }
                else
                {
                Vector3 scale = root.transform.lossyScale;
                if (scale.x <= 0.0001f || scale.y <= 0.0001f || scale.z <= 0.0001f)
                    localErrors.Add("Root transform has a zero or negative scale.");

                Animator animator = root.GetComponentInChildren<Animator>(true);
                if (animator == null)
                {
                    localErrors.Add("No Animator component exists in the character hierarchy.");
                }
                else if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                {
                    localErrors.Add("Animator Avatar is missing, invalid, or not Humanoid.");
                }
                else
                {
                    foreach (HumanBodyBones bone in RequiredHumanoidBones)
                    {
                        if (animator.GetBoneTransform(bone) == null)
                            localErrors.Add("Required Humanoid bone is not mapped: " + bone);
                    }
                }

                SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (renderers.Length == 0)
                    localErrors.Add("No SkinnedMeshRenderer found; this is not a skinned character prefab.");

                bool hasBounds = false;
                Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
                var inspectedImporters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (SkinnedMeshRenderer renderer in renderers)
                {
                    if (renderer.sharedMesh == null)
                    {
                        localErrors.Add("SkinnedMeshRenderer has no mesh: " + HierarchyPath(renderer.transform, root.transform));
                        continue;
                    }

                    Mesh mesh = renderer.sharedMesh;
                    string meshLabel = HierarchyPath(renderer.transform, root.transform);
                    if (mesh.vertexCount < 5000)
                        localWarnings.Add(meshLabel + ": mesh has only " + mesh.vertexCount + " vertices; inspect close-up realism before approval.");
                    if (mesh.subMeshCount == 0)
                        localErrors.Add(meshLabel + ": mesh has no submeshes.");
                    if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                        localErrors.Add(meshLabel + ": UV0 is missing.");
                    if (!mesh.HasVertexAttribute(VertexAttribute.Normal))
                        localWarnings.Add(meshLabel + ": imported normals are missing; inspect shading and tangent-space maps.");
                    if (!mesh.HasVertexAttribute(VertexAttribute.Tangent))
                        localWarnings.Add(meshLabel + ": tangents are missing; normal maps may not shade correctly.");
                    if (mesh.bindposes == null || mesh.bindposes.Length == 0)
                        localErrors.Add(meshLabel + ": skin bind poses are missing.");
                    if (renderer.bones == null || renderer.bones.Length == 0)
                        localErrors.Add(meshLabel + ": SkinnedMeshRenderer has no bone references.");
                    else
                    {
                        for (int i = 0; i < renderer.bones.Length; i++)
                        {
                            Transform boneTransform = renderer.bones[i];
                            if (boneTransform == null)
                                localErrors.Add(meshLabel + ": bone reference " + i + " is null.");
                            else if (!boneTransform.IsChildOf(root.transform) && boneTransform != root.transform)
                                localErrors.Add(meshLabel + ": bone reference is outside the prefab hierarchy: " + boneTransform.name);
                        }
                    }
                    if (mesh.bindposes != null && renderer.bones != null &&
                        mesh.bindposes.Length != renderer.bones.Length)
                        localErrors.Add(meshLabel + ": bind-pose count (" + mesh.bindposes.Length +
                                        ") does not match bone count (" + renderer.bones.Length + ").");
                    if (renderer.rootBone == null)
                        localWarnings.Add(meshLabel + ": rootBone is unset; verify skinning root and bounds in Unity.");

                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        if (mesh.GetTopology(sub) != MeshTopology.Triangles)
                            localErrors.Add(meshLabel + ": submesh " + sub + " is not triangle topology.");
                        if (mesh.GetIndexCount(sub) == 0)
                            localErrors.Add(meshLabel + ": submesh " + sub + " contains no indices.");
                    }

                    Material[] materials = renderer.sharedMaterials;
                    if (materials == null || materials.Length < mesh.subMeshCount)
                        localErrors.Add(meshLabel + ": material slots (" + (materials == null ? 0 : materials.Length) +
                                        ") are fewer than submeshes (" + mesh.subMeshCount + ").");

                    if (materials != null)
                    {
                        for (int m = 0; m < materials.Length; m++)
                        {
                            Material material = materials[m];
                            if (material == null)
                            {
                                localErrors.Add(meshLabel + ": material slot " + m + " is empty.");
                                continue;
                            }
                            if (material.shader == null)
                                localErrors.Add(meshLabel + ": material has no shader: " + material.name);
                            else
                            {
                                if (!HasTexture(material, "_BaseMap", "_MainTex", "_BaseColorMap"))
                                    localWarnings.Add(material.name + ": no recognizable base-colour texture slot is assigned.");
                                if (!HasTexture(material, "_BumpMap", "_NormalMap"))
                                    localWarnings.Add(material.name + ": no recognizable normal map is assigned.");
                                if (!HasTexture(material, "_MetallicGlossMap", "_MetallicMap", "_RoughnessMap"))
                                    localWarnings.Add(material.name + ": no recognizable metallic/roughness texture is assigned; verify shader workflow.");
                            }
                        }
                    }

                    if (mesh.blendShapeCount == 0)
                        localWarnings.Add(meshLabel + ": no blend shapes; face variation must use modular meshes or another explicit system.");

                    Bounds bounds = renderer.bounds;
                    if (bounds.size.sqrMagnitude > 0.0001f)
                    {
                        if (!hasBounds) { combinedBounds = bounds; hasBounds = true; }
                        else combinedBounds.Encapsulate(bounds);
                    }

                    string meshPath = AssetDatabase.GetAssetPath(mesh);
                    if (!string.IsNullOrEmpty(meshPath) && inspectedImporters.Add(meshPath))
                    {
                        ModelImporter importer = AssetImporter.GetAtPath(meshPath) as ModelImporter;
                        if (importer != null)
                        {
                            if (importer.animationType != ModelImporterAnimationType.Human)
                                localErrors.Add(meshPath + ": ModelImporter animation type is not Humanoid.");
                            if (importer.meshCompression != ModelImporterMeshCompression.Off)
                                localErrors.Add(meshPath + ": mesh compression is enabled; full-geometry preservation requires Off.");
                            if (importer.globalScale <= 0.0001f)
                                localErrors.Add(meshPath + ": ModelImporter globalScale is zero or negative.");
                            if (!importer.importAnimation)
                                localWarnings.Add(meshPath + ": animation import is disabled; confirm shared animation clips are supplied separately.");
                        }
                    }
                }

                if (hasBounds)
                {
                    float height = combinedBounds.size.y;
                    if (height < 1.3f || height > 2.3f)
                        localWarnings.Add("Approximate character height is " + height.ToString("F2") +
                                          " m; expected human scale is roughly 1.3–2.3 m. Check source units and import scale.");
                }
                else if (renderers.Length > 0)
                    localErrors.Add("No valid skinned-renderer bounds could be measured.");
                }
            }
            catch (Exception exception)
            {
                localErrors.Add("Audit exception: " + exception.GetType().Name + ": " + exception.Message);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }

            if (localErrors.Count == 0) report.CompatibleModels++;
            foreach (string error in localErrors) report.Errors.Add("[" + label + "] " + error);
            foreach (string warning in localWarnings) report.Warnings.Add("[" + label + "] " + warning);
        }

        static bool HasTexture(Material material, params string[] properties)
        {
            foreach (string property in properties)
                if (material.HasProperty(property) && material.GetTexture(property) != null)
                    return true;
            return false;
        }

        static string HierarchyPath(Transform item, Transform root)
        {
            string path = item.name;
            while (item.parent != null && item.parent != root)
            {
                item = item.parent;
                path = item.name + "/" + path;
            }
            return root.name + "/" + path;
        }

        static void Log(CharacterModelCompatibilityReport report)
        {
            Debug.Log("DEAD-EARTH 32-character model audit: " + report.CheckedModels +
                      " checked, " + report.CompatibleModels + " compatible, " +
                      report.MissingModels.Count + " missing, " + report.Errors.Count +
                      " errors, " + report.Warnings.Count + " warnings.");
            foreach (string missing in report.MissingModels) Debug.LogWarning("[MODEL PENDING] " + missing);
            foreach (string error in report.Errors) Debug.LogError(error);
            foreach (string warning in report.Warnings) Debug.LogWarning(warning);
        }
    }
}