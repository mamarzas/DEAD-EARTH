using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using DeadEarth.Characters;

namespace DeadEarth.EditorTools
{
    [Serializable]
    public sealed class EnemyCharacterProductionManifest
    {
        public int schemaVersion;
        public string unityVersion;
        public string renderPipeline;
        public EnemyCharacterProductionEntry[] entries = Array.Empty<EnemyCharacterProductionEntry>();
        public EnemyCharacterProductionProfile[] profiles;
    }

    [Serializable]
    public sealed class EnemyCharacterProductionEntry
    {
        public string id;
        public string faction;
        public string profile;
        public string sourceModelPath;
        public string prefabPath;
        public string productionStatus;
        public string[] requiredAcceptanceEvidence;
        public EnemyCharacterApprovalEvidence acceptanceEvidence;
    }

    [Serializable]
    public sealed class EnemyCharacterProductionProfile
    {
        public string id;
        public string rig;
        public float[] heightMeters;
        public int maxBones;
        public int maxSkinInfluences;
        public int maxMaterialSlots;
        public int maxTextureResolution;
        public EnemyCharacterLodBudget[] lods;
        public string[] requiredAnimationClips;
        public string[] pbrMaps;
    }

    [Serializable]
    public sealed class EnemyCharacterLodBudget
    {
        public string name;
        public int maxTriangles;
        public float screenRelativeTransitionHeight;
    }

    [Serializable]
    public sealed class EnemyCharacterApprovalEvidence
    {
        public string sourceGlbSha256;
        public string unityEditorReport;
        public string chapter01PlayModeReport;
        public string androidDeviceReport;
    }

    [Serializable]
    public sealed class EnemyCharacterProductionAuditRecord
    {
        public string id;
        public string productionStatus;
        public bool sourceImported;
        public bool prefabPresent;
        public bool technicallyApproved;
        public string[] errors;
        public string[] warnings;
    }

    [Serializable]
    public sealed class EnemyCharacterProductionAuditReport
    {
        public string generatedAtUtc;
        public string unityVersion;
        public int definitions;
        public int sourcesImported;
        public int prefabsPresent;
        public int technicallyApproved;
        public int runtimeApproved;
        public List<string> errors = new List<string>();
        public List<string> warnings = new List<string>();
        public List<EnemyCharacterProductionAuditRecord> entries = new List<EnemyCharacterProductionAuditRecord>();
        public bool passed;
    }

    /// <summary>
    /// Read-only production gate for the 34-character art roster.
    /// It never fabricates placeholders, rewrites model import settings or
    /// mutates authored source meshes. Asset creation and import remain explicit.
    /// </summary>
    public static class EnemyCharacterProductionPipeline
    {
        const string CatalogPath = "Assets/Resources/CharacterArchetypes/Expansion20.json";
        const string ManifestPath = "Assets/Resources/CharacterArchetypes/ProductionManifestV1.json";
        const string ReportPath = "Documentation/Production/Reports/EnemyCharacterProductionAudit.json";

        [MenuItem("DEAD-EARTH/Characters/Run Enemy Character Production Audit")]
        public static void RunFromMenu()
        {
            EnemyCharacterProductionAuditReport report = RunAudit();
            if (!EditorDestructiveOperationGuard.Confirm(
                "Write the current enemy production audit snapshot. This replaces the generated JSON report only; model sources, prefabs, manifest entries and approvals are not modified.",
                ReportPath))
                return;
            WriteReport(report);
            Debug.Log("DEAD-EARTH enemy production audit: " +
                      report.definitions + " definitions, " + report.sourcesImported +
                      " sources, " + report.prefabsPresent + " prefabs, " +
                      report.technicallyApproved + " technical approvals, " +
                      report.runtimeApproved + " runtime approvals.");
            foreach (string error in report.errors) Debug.LogError(error);
            foreach (string warning in report.warnings) Debug.LogWarning(warning);

            EditorUtility.DisplayDialog(
                "DEAD-EARTH Enemy Production Audit",
                "Definitions: " + report.definitions +
                "\nLocal sources: " + report.sourcesImported +
                "\nPrefabs: " + report.prefabsPresent +
                "\nTechnical approvals: " + report.technicallyApproved +
                "\nRuntime approvals: " + report.runtimeApproved +
                "\nErrors: " + report.errors.Count +
                "\nWarnings: " + report.warnings.Count +
                "\n\nReport: " + ReportPath,
                report.passed ? "Audit passed" : "Production work pending");
        }

        public static EnemyCharacterProductionAuditReport RunAudit()
        {
            var report = new EnemyCharacterProductionAuditReport
            {
                generatedAtUtc = DateTime.UtcNow.ToString("o"),
                unityVersion = Application.unityVersion
            };

            TextAsset catalogAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(CatalogPath);
            TextAsset manifestAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (catalogAsset == null) report.errors.Add("Missing archetype catalog: " + CatalogPath);
            if (manifestAsset == null) report.errors.Add("Missing production manifest: " + ManifestPath);
            if (catalogAsset == null || manifestAsset == null) return report;

            CharacterArchetypeCatalogData catalog = JsonUtility.FromJson<CharacterArchetypeCatalogData>(catalogAsset.text);
            EnemyCharacterProductionManifest manifest = JsonUtility.FromJson<EnemyCharacterProductionManifest>(manifestAsset.text);
            List<string> definitionErrors = CharacterArchetypeCatalog.Validate(catalog);
            foreach (string error in definitionErrors) report.errors.Add("[Catalog] " + error);

            if (manifest == null || manifest.schemaVersion != 1 || manifest.entries == null)
            {
                report.errors.Add("Production manifest is invalid or has an unsupported schema.");
                return report;
            }

            report.definitions = manifest.entries.Length;
            if (catalog == null || catalog.entries == null || manifest.entries.Length != catalog.entries.Length)
                report.errors.Add("Production manifest and archetype catalog entry counts differ.");

            var definitionsById = new Dictionary<string, CharacterArchetypeDefinition>(StringComparer.Ordinal);
            if (catalog != null && catalog.entries != null)
            {
                foreach (CharacterArchetypeDefinition definition in catalog.entries)
                {
                    if (definition == null || string.IsNullOrEmpty(definition.id)) continue;
                    if (!definitionsById.ContainsKey(definition.id)) definitionsById.Add(definition.id, definition);
                }
            }

            foreach (EnemyCharacterProductionEntry entry in manifest.entries)
            {
                if (entry == null) { report.errors.Add("Manifest contains a null entry."); continue; }
                var item = new EnemyCharacterProductionAuditRecord
                {
                    id = entry.id,
                    productionStatus = entry.productionStatus,
                    errors = Array.Empty<string>(),
                    warnings = Array.Empty<string>()
                };
                var localErrors = new List<string>();
                var localWarnings = new List<string>();

                CharacterArchetypeDefinition definition;
                if (string.IsNullOrEmpty(entry.id) || !definitionsById.TryGetValue(entry.id, out definition))
                    localErrors.Add("No matching archetype definition exists for manifest entry '" + entry.id + "'.");
                else if (!string.Equals(entry.prefabPath, definition.prefabPath, StringComparison.Ordinal))
                    localErrors.Add("Prefab path differs from the canonical archetype catalog.");

                if (string.IsNullOrEmpty(entry.sourceModelPath) ||
                    !entry.sourceModelPath.StartsWith("Assets/_Project/Art/Characters/Expansion20/", StringComparison.Ordinal) ||
                    entry.sourceModelPath.Contains(".."))
                    localErrors.Add("Source model path escapes the canonical character asset boundary.");

                if (string.IsNullOrEmpty(entry.prefabPath) ||
                    !entry.prefabPath.StartsWith("Assets/_Project/Art/Characters/Expansion20/", StringComparison.Ordinal) ||
                    entry.prefabPath.Contains(".."))
                    localErrors.Add("Prefab path escapes the canonical character asset boundary.");

                GameObject source = string.IsNullOrEmpty(entry.sourceModelPath)
                    ? null : AssetDatabase.LoadAssetAtPath<GameObject>(entry.sourceModelPath);
                GameObject prefab = string.IsNullOrEmpty(entry.prefabPath)
                    ? null : AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath);

                item.sourceImported = source != null;
                item.prefabPresent = prefab != null;
                if (item.sourceImported) report.sourcesImported++;
                if (item.prefabPresent) report.prefabsPresent++;
                else if (entry.productionStatus == "prefab_built" ||
                         entry.productionStatus == "technical_approved" ||
                         entry.productionStatus == "runtime_approved")
                    localErrors.Add("Manifest claims a built/approved prefab, but it is missing.");

                if (entry.productionStatus == "candidate_external_unreviewed")
                    localWarnings.Add("External model candidate is not a local project asset and is not counted as integrated.");
                else if (!item.sourceImported)
                    localWarnings.Add("Source GLB is not imported yet: " + entry.sourceModelPath);

                if (entry.productionStatus == "source_imported" ||
                    entry.productionStatus == "prefab_built" ||
                    entry.productionStatus == "technical_approved" ||
                    entry.productionStatus == "runtime_approved")
                {
                    GameObject auditTarget = prefab != null ? prefab : source;
                    if (auditTarget == null)
                        localErrors.Add("Production status requires a locally imported model, but no model object is loaded.");
                    else
                    {
                        EnemyCharacterProductionProfile profile = FindProfile(manifest, entry.profile);
                        if (profile == null)
                            localErrors.Add("Unknown production profile: " + entry.profile);
                        else
                            AuditModel(auditTarget, profile, entry.productionStatus, localErrors, localWarnings);
                    }
                }

                if (entry.productionStatus == "technical_approved" || entry.productionStatus == "runtime_approved")
                {
                    if (prefab == null) localErrors.Add("Technical approval requires a prefab at the canonical prefab path.");
                    if (localErrors.Count == 0) item.technicallyApproved = true;
                }
                if (item.technicallyApproved) report.technicallyApproved++;

                if (entry.productionStatus == "runtime_approved")
                {
                    if (entry.acceptanceEvidence == null ||
                        string.IsNullOrEmpty(entry.acceptanceEvidence.sourceGlbSha256) ||
                        string.IsNullOrEmpty(entry.acceptanceEvidence.unityEditorReport) ||
                        string.IsNullOrEmpty(entry.acceptanceEvidence.chapter01PlayModeReport) ||
                        string.IsNullOrEmpty(entry.acceptanceEvidence.androidDeviceReport))
                        localErrors.Add("Runtime approval is missing source hash, Editor, Chapter 01 PlayMode or Android device evidence.");
                    else if (localErrors.Count == 0)
                        report.runtimeApproved++;
                }

                item.errors = localErrors.ToArray();
                item.warnings = localWarnings.ToArray();
                foreach (string error in localErrors) report.errors.Add("[" + entry.id + "] " + error);
                foreach (string warning in localWarnings) report.warnings.Add("[" + entry.id + "] " + warning);
                report.entries.Add(item);
            }

            report.passed = report.errors.Count == 0;
            return report;
        }

        static EnemyCharacterProductionProfile FindProfile(EnemyCharacterProductionManifest manifest, string id)
        {
            if (manifest.profiles == null) return null;
            foreach (EnemyCharacterProductionProfile profile in manifest.profiles)
                if (profile != null && profile.id == id) return profile;
            return null;
        }

        static void AuditModel(GameObject root, EnemyCharacterProductionProfile profile, string stage,
            List<string> errors, List<string> warnings)
        {
            Animator animator = root.GetComponentInChildren<Animator>(true);
            if (animator == null) errors.Add("Animator is missing.");
            else if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                errors.Add("Animator Avatar must be a valid Humanoid Avatar; do not bypass this gate.");

            SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0) errors.Add("No SkinnedMeshRenderer exists in the imported character.");

            var clips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (animator != null && animator.runtimeAnimatorController != null)
                foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    if (clip != null) clips.Add(clip.name);
            string modelPath = AssetDatabase.GetAssetPath(root);
            if (!string.IsNullOrEmpty(modelPath))
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                    if (asset is AnimationClip clip) clips.Add(clip.name);

            if (stage != "source_imported" && profile.requiredAnimationClips != null)
                foreach (string required in profile.requiredAnimationClips)
                    if (!ContainsClip(clips, required))
                        errors.Add("Required animation clip is missing: " + required);

            var uniqueMaterials = new HashSet<int>();
            bool hasBounds = false;
            Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null) { errors.Add(renderer.name + ": shared mesh is missing."); continue; }
                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) errors.Add(renderer.name + ": UV0 is missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Normal)) errors.Add(renderer.name + ": normals are missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Tangent)) errors.Add(renderer.name + ": tangents are missing.");
                if (mesh.bindposes == null || mesh.bindposes.Length == 0) errors.Add(renderer.name + ": bind poses are missing.");
                if (renderer.bones == null || renderer.bones.Length == 0) errors.Add(renderer.name + ": bone references are missing.");
                if (mesh.bindposes != null && renderer.bones != null && mesh.bindposes.Length != renderer.bones.Length)
                    errors.Add(renderer.name + ": bind-pose count differs from bone count.");

#pragma warning disable  obsolete
                BoneWeight[] weights = mesh.boneWeights;
#pragma warning restore obsolete
                if (weights != null)
                {
                    foreach (BoneWeight weight in weights)
                    {
                        int influences = (weight.weight0 > 0.0001f ? 1 : 0) +
                                         (weight.weight1 > 0.0001f ? 1 : 0) +
                                         (weight.weight2 > 0.0001f ? 1 : 0) +
                                         (weight.weight3 > 0.0001f ? 1 : 0);
                        if (influences > profile.maxSkinInfluences)
                        {
                            errors.Add(renderer.name + ": vertex exceeds the skin influence budget.");
                            break;
                        }
                    }
                }

                Bounds rendererBounds = renderer.bounds;
                if (rendererBounds.size.sqrMagnitude > 0.0001f)
                {
                    if (!hasBounds) { combinedBounds = rendererBounds; hasBounds = true; }
                    else combinedBounds.Encapsulate(rendererBounds);
                }
                Material[] materials = renderer.sharedMaterials;
                if (materials == null || materials.Length < mesh.subMeshCount)
                    errors.Add(renderer.name + ": material slots are fewer than mesh submeshes.");
                if (materials != null)
                    foreach (Material material in materials)
                    {
                        if (material == null || material.shader == null) { errors.Add(renderer.name + ": material/shader is missing."); continue; }
                        uniqueMaterials.Add(material.GetInstanceID());
                        if (!HasTexture(material, "_BaseMap", "_MainTex")) errors.Add(material.name + ": BaseColor texture missing.");
                        if (!HasTexture(material, "_BumpMap", "_NormalMap")) errors.Add(material.name + ": Normal texture missing.");
                        if (!HasTexture(material, "_MetallicGlossMap", "_MetallicMap")) errors.Add(material.name + ": Metallic/Roughness texture missing.");
                        if (!HasTexture(material, "_OcclusionMap")) errors.Add(material.name + ": Occlusion texture missing.");
                        AuditTextureSize(material, profile.maxTextureResolution, errors);
                    }
            }

            if (uniqueMaterials.Count > profile.maxMaterialSlots)
                errors.Add("Character uses " + uniqueMaterials.Count + " unique materials; budget is " + profile.maxMaterialSlots + ".");

            if (hasBounds && profile.heightMeters != null && profile.heightMeters.Length == 2)
            {
                float height = combinedBounds.size.y;
                if (height < profile.heightMeters[0] || height > profile.heightMeters[1])
                    errors.Add("Character height is " + height.ToString("F2") + " m; profile range is " +
                               profile.heightMeters[0].ToString("F2") + "–" + profile.heightMeters[1].ToString("F2") + " m.");
            }

            if (stage == "technical_approved" || stage == "runtime_approved")
                AuditLods(root, profile, errors);

            if (animator != null && animator.avatar != null && animator.avatar.isHuman)
            {
                HumanBodyBones[] requiredBones =
                {
                    HumanBodyBones.Hips, HumanBodyBones.Head,
                    HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
                    HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
                    HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
                };
                foreach (HumanBodyBones bone in requiredBones)
                    if (animator.GetBoneTransform(bone) == null)
                        errors.Add("Required Humanoid bone is not mapped: " + bone);
            }
            if (profile.maxBones > 0)
            {
                int boneCount = 0;
                foreach (SkinnedMeshRenderer renderer in renderers)
                    if (renderer.bones != null) boneCount = Math.Max(boneCount, renderer.bones.Length);
                if (boneCount > profile.maxBones)
                    errors.Add("Skeleton has " + boneCount + " bones; budget is " + profile.maxBones + ".");
            }
        }

        static void AuditLods(GameObject root, EnemyCharacterProductionProfile profile, List<string> errors)
        {
            LODGroup group = root.GetComponentInChildren<LODGroup>(true);
            if (group == null) { errors.Add("Technical approval requires a four-level LODGroup."); return; }
            LOD[] lods = group.GetLODs();
            if (profile.lods == null || lods.Length != profile.lods.Length)
            {
                errors.Add("LODGroup level count differs from the production profile.");
                return;
            }

            for (int i = 0; i < lods.Length; i++)
            {
                int triangles = 0;
                foreach (Renderer renderer in lods[i].renderers)
                {
                    if (renderer == null) continue;
                    if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                        triangles += CountTriangles(skinned.sharedMesh);
                    else if (renderer is MeshRenderer)
                    {
                        MeshFilter filter = renderer.GetComponent<MeshFilter>();
                        if (filter != null && filter.sharedMesh != null) triangles += CountTriangles(filter.sharedMesh);
                    }
                }
                if (triangles > profile.lods[i].maxTriangles)
                    errors.Add(profile.lods[i].name + " exceeds triangle budget: " + triangles + " > " + profile.lods[i].maxTriangles + ".");
                if (Mathf.Abs(lods[i].screenRelativeTransitionHeight - profile.lods[i].screenRelativeTransitionHeight) > 0.02f)
                    errors.Add(profile.lods[i].name + " screen-relative transition height differs from the profile.");
            }
        }

        static int CountTriangles(Mesh mesh)
        {
            int total = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
                if (mesh.GetTopology(i) == MeshTopology.Triangles)
                    total += (int)(mesh.GetIndexCount(i) / 3);
            return total;
        }

        static void AuditTextureSize(Material material, int maximum, List<string> errors)
        {
            string[] maps = { "_BaseMap", "_MainTex", "_BumpMap", "_NormalMap", "_MetallicGlossMap", "_MetallicMap", "_OcclusionMap" };
            foreach (string property in maps)
            {
                if (!material.HasProperty(property)) continue;
                Texture2D texture = material.GetTexture(property) as Texture2D;
                if (texture != null && (texture.width > maximum || texture.height > maximum))
                    errors.Add(material.name + ": " + property + " exceeds " + maximum + " px (" +
                               texture.width + "x" + texture.height + ").");
            }
        }

        static bool HasTexture(Material material, params string[] properties)
        {
            foreach (string property in properties)
                if (material.HasProperty(property) && material.GetTexture(property) != null)
                    return true;
            return false;
        }

        static bool ContainsClip(HashSet<string> clips, string required)
        {
            foreach (string clip in clips)
                if (clip.IndexOf(required, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static void WriteReport(EnemyCharacterProductionAuditReport report)
        {
            string absolute = Path.GetFullPath(ReportPath);
            string directory = Path.GetDirectoryName(absolute);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(absolute, JsonUtility.ToJson(report, true));
            AssetDatabase.Refresh();
        }
    }
}
