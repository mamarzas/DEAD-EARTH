#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using DeadEarth.Characters;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports four allow-listed Ara3D human FBX candidates into a quarantined, non-Resources
    /// area. This tool never updates the canonical character catalogue, production manifest,
    /// runtime Resources, campaign scenes, saves, or active Ajax assets.
    /// </summary>
    public static class Ara3DCharacterCandidateImporter
    {
        private const string SourceRoot = "AssetStaging/CharacterRigSources/Ara3DGen";
        private const string SourceManifestPath = SourceRoot + "/ARA3D-ACQUIRED-MANIFEST.v1.json";
        private const string ProductionManifestPath = "Assets/Resources/CharacterArchetypes/ProductionManifestV1.json";
        private const string ReportPath = "Library/DEAD-EARTH/Reports/Ara3DCharacterCandidateUnityImport.json";
        private const string CandidateRoot = "Assets/_Project/Art/Characters/Expansion20";

        private static readonly Identity[] AllowList =
        {
            new Identity("bt-01-scout", "BT_Scout", "combat_humanoid"),
            new Identity("bt-02-rifleman", "BT_Rifleman", "combat_humanoid"),
            new Identity("bt-03-lookout", "BT_Lookout", "combat_humanoid"),
            new Identity("sv-07-radio-amateur", "SV_RadioAmateur", "civilian_humanoid")
        };

        [Serializable] private sealed class Batch
        {
            public int schemaVersion;
            public string manifestId;
            public Generator generator;
            public string project;
            public string targetPipeline;
            public int candidateCount;
            public int productionApprovedCount;
            public Candidate[] assets;
        }
        [Serializable] private sealed class Generator
        {
            public string sourceCommit;
            public string codeLicense;
            public string characterDataLicense;
        }
        [Serializable] private sealed class Candidate
        {
            public string archetypeId;
            public string faction;
            public string role;
            public string baseModelKey;
            public string status;
            public bool productionApproval;
            public SourceFile fbx;
            public SourceFile glb;
            public Medium medium;
            public HighSource highSource;
        }
        [Serializable] private sealed class Medium
        {
            public Metadata metadata;
        }
        [Serializable] private sealed class HighSource
        {
            public Metadata metadata;
            public SourceFile fbx;
            public SourceFile glb;
        }
        [Serializable] private sealed class Metadata
        {
            public string path;
            public string sha256;
            public int clipCount;
            public string faceModifierSha256;
        }
        [Serializable] private sealed class SourceFile
        {
            public string path;
            public long bytes;
            public string sha256;
            public string binarySignature;
        }
        [Serializable] private sealed class Identity
        {
            public string id;
            public string model;
            public string profile;
            public Identity(string id, string model, string profile)
            {
                this.id = id;
                this.model = model;
                this.profile = profile;
            }
        }
        [Serializable] private sealed class Report
        {
            public int schemaVersion = 1;
            public string generatedAtUtc;
            public string unityVersion;
            public string generatorSourceCommit;
            public string inputManifestPath;
            public int candidateCount;
            public int sourceFbxCopied;
            public int prefabsCreated;
            public int prefabsPreserved;
            public int humanoidImportsPassed;
            public int technicalGateReadyCount;
            public int productionApprovedCount;
            public bool canonicalCatalogChanged;
            public bool campaignSceneChanged;
            public bool campaignBuildSettingsChanged;
            public Entry[] candidates;
        }
        [Serializable] private sealed class Entry
        {
            public string archetypeId;
            public string characterName;
            public string faction;
            public string role;
            public string profileId;
            public string sourceFbxPath;
            public string sourceFbxSha256;
            public string importedModelPath;
            public string candidatePrefabPath;
            public bool sourceFbxCopied;
            public bool humanoidAvatarValid;
            public bool humanoidAvatarHuman;
            public int mappedAnatomyBones;
            public int skinnedMeshRendererCount;
            public int totalBoneCount;
            public int triangleCount;
            public int maxMaterialSlots;
            public int maxTextureDimension;
            public bool skinWeightsValid;
            public bool bindPoseParityValid;
            public bool pbrTextureCoverageComplete;
            public int explicitSkinMaterialSlots;
            public int skinSssVariantsAssigned;
            public bool weaponMountPresent;
            public bool weaponMountCalibrated;
            public int lodGroupCount;
            public string[] importedClipNames;
            public string[] missingRequiredStates;
            public bool candidatePrefabCreated;
            public bool candidatePrefabPreserved;
            public bool technicalGateReady;
            public bool productionApproved;
            public string status;
            public string[] issues;
            public string[] warnings;
        }
        private sealed class Facts
        {
            public bool avatarValid;
            public bool avatarHuman;
            public bool skinWeightsValid = true;
            public bool bindPoseParityValid = true;
            public bool pbrComplete = true;
            public int mappedBones;
            public int rendererCount;
            public int bones;
            public int triangles;
            public int materialSlots;
            public int maxTextureSize;
            public int explicitSkinSlots;
            public int lodGroups;
            public readonly List<AnimationClip> clips = new List<AnimationClip>();
            public readonly List<string> missingStates = new List<string>();
            public readonly List<string> issues = new List<string>();
            public readonly List<string> warnings = new List<string>();
        }

        [MenuItem("DEAD-EARTH/Characters/Import Ara3D Humanoid Candidates (Quarantined / Create Only)")]
        public static void ImportFromMenu()
        {
            Report report = ImportInternal();
            WriteReport(report);
            Debug.Log("[Ara3D Candidate Import] " + report.humanoidImportsPassed +
                " Humanoid imports, " + report.prefabsCreated + " new candidate prefabs, " +
                report.technicalGateReadyCount + " technical-ready, 0 production approvals. " + ReportPath);
            EditorUtility.DisplayDialog(
                "Ara3D Candidate Import",
                "Candidates: " + report.candidateCount +
                "\nHumanoid imports passed: " + report.humanoidImportsPassed +
                "\nCandidate prefabs created: " + report.prefabsCreated +
                "\nCandidate prefabs preserved: " + report.prefabsPreserved +
                "\nTechnical gate ready: " + report.technicalGateReadyCount +
                "\nProduction approved: " + report.productionApprovedCount +
                "\n\nCanonical catalogue and Resources were not modified.\n" + ReportPath,
                "Candidate review only");
        }

        /// <summary>Licensed Unity CI entry point; two explicit flags and create-only outputs.</summary>
        public static void ImportForCI()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Ara3D candidate import requires Unity batch mode.");
            string[] args = Environment.GetCommandLineArgs();
            if (!HasFlag(args, "-deadEarthImportAra3DHumanoidCandidates") ||
                !HasFlag(args, "-deadEarthAllowDestructiveEditorOperations"))
                throw new InvalidOperationException(
                    "Require -deadEarthImportAra3DHumanoidCandidates and -deadEarthAllowDestructiveEditorOperations.");

            Environment.SetEnvironmentVariable("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", "1");
            Report report = ImportInternal();
            WriteReport(report);
            if (report.candidates == null || report.candidates.Length != AllowList.Length ||
                report.candidates.Any(item => item == null ||
                    !item.humanoidAvatarValid || !item.humanoidAvatarHuman ||
                    item.skinnedMeshRendererCount <= 0 ||
                    (!item.candidatePrefabCreated && !item.candidatePrefabPreserved)))
                throw new InvalidOperationException(
                    "Not all four Ara3D candidates produced valid Unity Humanoid imports. See " + ReportPath);

            Debug.Log("ARA3D UNITY CANDIDATE IMPORT PASS — " + report.humanoidImportsPassed +
                " Humanoid imports; production approvals: 0. See " + ReportPath);
            EditorApplication.Exit(0);
        }

        private static bool HasFlag(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.Ordinal)) return true;
            return false;
        }

        private static Report ImportInternal()
        {
            if (!string.Equals(Application.unityVersion, "6000.7.1f1", StringComparison.Ordinal))
                throw new InvalidOperationException("Expected Unity 6000.7.1f1; got " + Application.unityVersion + ".");

            Batch batch = LoadAndValidateBatch();
            EnemyCharacterProductionManifest production = LoadProductionManifest();
            var affected = new List<string>();
            foreach (Identity identity in AllowList)
            {
                affected.Add(SourceAssetPath(identity));
                affected.Add(PrefabPath(identity));
            }
            if (!EditorDestructiveOperationGuard.Confirm(
                "Copy only the four allow-listed medium Ara3D FBX files into a quarantined non-Resources folder, import them as Humanoid, and create missing candidate prefabs. Existing files are never replaced. The catalogue, production manifest, campaign and runtime Resources remain unchanged.",
                affected.ToArray()))
                throw new InvalidOperationException("Ara3D candidate import was cancelled.");

            var entries = new List<Entry>();
            foreach (Identity identity in AllowList)
            {
                Candidate candidate = FindCandidate(batch, identity.id);
                EnemyCharacterProductionProfile profile = FindProfile(production, identity.profile);
                entries.Add(ImportOne(candidate, identity, profile));
            }

            var report = new Report
            {
                generatedAtUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion,
                generatorSourceCommit = batch.generator.sourceCommit,
                inputManifestPath = SourceManifestPath,
                candidateCount = entries.Count,
                sourceFbxCopied = entries.Count(entry => entry.sourceFbxCopied),
                prefabsCreated = entries.Count(entry => entry.candidatePrefabCreated),
                prefabsPreserved = entries.Count(entry => entry.candidatePrefabPreserved),
                humanoidImportsPassed = entries.Count(entry =>
                    entry.humanoidAvatarValid && entry.humanoidAvatarHuman && entry.skinnedMeshRendererCount > 0),
                technicalGateReadyCount = entries.Count(entry => entry.technicalGateReady),
                productionApprovedCount = 0,
                canonicalCatalogChanged = false,
                campaignSceneChanged = false,
                campaignBuildSettingsChanged = false,
                candidates = entries.ToArray()
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return report;
        }

        private static Batch LoadAndValidateBatch()
        {
            if (!File.Exists(SourceManifestPath))
                throw new FileNotFoundException("Ara3D candidate intake manifest is missing; hydrate its Git LFS branch first.", SourceManifestPath);

            Batch batch = JsonUtility.FromJson<Batch>(File.ReadAllText(SourceManifestPath, Encoding.UTF8));
            if (batch == null || batch.schemaVersion != 1 ||
                batch.manifestId != "dead-earth-ara3d-human-candidate-batch-v1")
                throw new InvalidOperationException("Ara3D batch manifest identity/schema is invalid.");
            if (batch.project != "DEAD-EARTH" ||
                batch.targetPipeline != "Unity 6000.7.1f1 / URP 17.7.0 / Android")
                throw new InvalidOperationException("Ara3D batch belongs to another project or target.");
            if (batch.generator == null ||
                batch.generator.sourceCommit != "82fbaaa689d6b94fea5c05fda8edea6372c523be" ||
                batch.generator.codeLicense != "MIT" ||
                batch.generator.characterDataLicense != "CC0-1.0 MakeHuman-derived data")
                throw new InvalidOperationException("Pinned Ara3D source or license provenance mismatch.");
            if (batch.candidateCount != 4 || batch.productionApprovedCount != 0 ||
                batch.assets == null || batch.assets.Length != 4)
                throw new InvalidOperationException("Intake must contain exactly four candidates and zero production approvals.");

            foreach (string file in new[]
            {
                SourceRoot + "/NOTICE-DEAD-EARTH.md",
                SourceRoot + "/LICENSE-Ara3DGen-MIT.txt",
                SourceRoot + "/ASSETS-LICENSE-MakeHuman-CMU-100STYLE.txt"
            })
                if (!File.Exists(file) || new FileInfo(file).Length == 0)
                    throw new FileNotFoundException("Required source license/provenance file is missing.", file);

            foreach (Identity identity in AllowList)
            {
                Candidate candidate = FindCandidate(batch, identity.id);
                if (candidate.baseModelKey != identity.model ||
                    candidate.status != "quarantined_candidate_not_unity_imported" ||
                    candidate.productionApproval)
                    throw new InvalidOperationException("Candidate identity/status is not allow-listed: " + identity.id);

                VerifyFile(candidate.fbx, true);
                VerifyFile(candidate.glb, false);
                VerifyFile(candidate.highSource != null ? candidate.highSource.fbx : null, true);
                VerifyFile(candidate.highSource != null ? candidate.highSource.glb : null, false);
                if (candidate.medium == null || candidate.medium.metadata == null ||
                    candidate.highSource.metadata == null ||
                    candidate.medium.metadata.clipCount < 30 ||
                    string.IsNullOrWhiteSpace(candidate.medium.metadata.faceModifierSha256) ||
                    candidate.medium.metadata.faceModifierSha256 != candidate.highSource.metadata.faceModifierSha256)
                    throw new InvalidOperationException("Medium/high deterministic face or clip provenance mismatch: " + identity.id);

                VerifyMetadata(candidate.medium.metadata);
                VerifyMetadata(candidate.highSource.metadata);
            }
            return batch;
        }

        private static void VerifyFile(SourceFile file, bool isFbx)
        {
            if (file == null || string.IsNullOrWhiteSpace(file.path) ||
                file.bytes <= 0 || !IsSha256(file.sha256))
                throw new InvalidOperationException("Ara3D file record is incomplete.");
            string path = SafeSourcePath(file.path);
            FileInfo info = new FileInfo(path);
            if (!info.Exists || info.Length != file.bytes ||
                !string.Equals(Sha256(path), file.sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Ara3D binary size/SHA-256 mismatch: " + path);
            if (isFbx)
            {
                byte[] signature = new byte[24];
                using (FileStream stream = File.OpenRead(path))
                    if (stream.Read(signature, 0, signature.Length) != signature.Length)
                        throw new InvalidOperationException("Ara3D FBX header is truncated: " + path);
                string header = BitConverter.ToString(signature).Replace("-", string.Empty).ToLowerInvariant();
                if (!header.StartsWith("4b617964617261204642582042696e6172792020001a00", StringComparison.Ordinal))
                    throw new InvalidOperationException("Ara3D FBX binary signature is invalid: " + path);
            }
        }

        private static void VerifyMetadata(Metadata metadata)
        {
            string path = SafeSourcePath(metadata.path);
            if (!File.Exists(path) ||
                !string.Equals(Sha256(path), metadata.sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Ara3D medium/high metadata SHA-256 mismatch: " + path);
        }

        private static string SafeSourcePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
                throw new InvalidOperationException("Candidate intake paths must be relative.");
            string root = Path.GetFullPath(SourceRoot).TrimEnd(Path.DirectorySeparatorChar) +
                          Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(Path.Combine(
                SourceRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Candidate path escapes the quarantined intake: " + relativePath);
            return full;
        }

        private static Candidate FindCandidate(Batch batch, string id)
        {
            Candidate found = null;
            foreach (Candidate candidate in batch.assets)
            {
                if (candidate == null || candidate.archetypeId != id) continue;
                if (found != null) throw new InvalidOperationException("Duplicate candidate ID: " + id);
                found = candidate;
            }
            return found ?? throw new InvalidOperationException("Missing allow-listed candidate: " + id);
        }

        private static EnemyCharacterProductionManifest LoadProductionManifest()
        {
            TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ProductionManifestPath);
            if (!asset) throw new FileNotFoundException("Canonical production manifest is missing.", ProductionManifestPath);
            return JsonUtility.FromJson<EnemyCharacterProductionManifest>(asset.text);
        }

        private static EnemyCharacterProductionProfile FindProfile(
            EnemyCharacterProductionManifest manifest, string id)
        {
            if (manifest == null || manifest.profiles == null)
                throw new InvalidOperationException("Canonical production manifest has no profile definitions.");
            foreach (EnemyCharacterProductionProfile profile in manifest.profiles)
                if (profile != null && profile.id == id) return profile;
            throw new InvalidOperationException("Canonical profile is missing: " + id);
        }

        private static Entry ImportOne(Candidate source, Identity identity, EnemyCharacterProductionProfile profile)
        {
            var entry = new Entry
            {
                archetypeId = identity.id,
                characterName = identity.model,
                faction = source.faction,
                role = source.role,
                profileId = identity.profile,
                sourceFbxPath = source.fbx.path,
                sourceFbxSha256 = source.fbx.sha256,
                importedModelPath = SourceAssetPath(identity),
                candidatePrefabPath = PrefabPath(identity),
                productionApproved = false,
                weaponMountCalibrated = false,
                status = "candidate_source_not_yet_imported",
                issues = Array.Empty<string>(),
                warnings = Array.Empty<string>()
            };

            try
            {
                EnsureFolder(CandidateFolder(identity) + "/Source");
                EnsureFolder(CandidateFolder(identity) + "/Prefabs");
                string absoluteSource = SafeSourcePath(source.fbx.path);
                string destination = Path.GetFullPath(entry.importedModelPath);

                if (!File.Exists(destination))
                {
                    File.Copy(absoluteSource, destination, false);
                    entry.sourceFbxCopied = true;
                }
                else if (!string.Equals(Sha256(destination), source.fbx.sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException("Different candidate FBX already exists; create a new version folder instead of overwriting.");
                }

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporter(entry.importedModelPath);

                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(entry.importedModelPath);
                if (!model) throw new InvalidOperationException("Unity did not import an FBX GameObject.");

                Facts facts = AuditModel(model, entry.importedModelPath, profile);
                ApplyFacts(entry, facts);
                if (!facts.avatarValid || !facts.avatarHuman || facts.rendererCount == 0)
                {
                    entry.status = "candidate_rejected_by_unity_humanoid_import";
                    entry.issues = facts.issues.ToArray();
                    entry.warnings = facts.warnings.ToArray();
                    return entry;
                }

                if (AssetDatabase.LoadAssetAtPath<GameObject>(entry.candidatePrefabPath))
                {
                    entry.candidatePrefabPreserved = true;
                    entry.warnings = facts.warnings.Concat(new[]
                    {
                        "Candidate prefab already exists and was preserved; create-only import did not replace it."
                    }).ToArray();
                }
                else
                {
                    CreateCandidatePrefab(model, identity, entry);
                    entry.candidatePrefabCreated = true;
                }

                entry.technicalGateReady = false;
                entry.status = "candidate_imported_visual_review_required";
                entry.warnings = facts.warnings.Concat(entry.warnings).ToArray();
            }
            catch (Exception exception)
            {
                entry.status = "candidate_import_failed";
                entry.issues = new[] { exception.GetType().Name + ": " + exception.Message };
            }
            return entry;
        }

        private static void ConfigureImporter(string assetPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("No ModelImporter was created for " + assetPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.globalScale = 1f;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.Import;
            importer.isReadable = true; // Candidate-only CPU inspection; never a runtime tier.
            importer.SaveAndReimport();
        }

        private static Facts AuditModel(
            GameObject model, string assetPath, EnemyCharacterProductionProfile profile)
        {
            var facts = new Facts();
            Animator animator = model.GetComponentInChildren<Animator>(true);
            facts.avatarValid = animator && animator.avatar && animator.avatar.isValid;
            facts.avatarHuman = facts.avatarValid && animator.avatar.isHuman;

            if (!animator) facts.issues.Add("No Animator component was imported.");
            else if (!facts.avatarHuman)
                facts.issues.Add("Unity did not generate a valid Humanoid Avatar; Generic fallback is forbidden.");

            if (animator && facts.avatarHuman)
            {
                ActorAnatomyRig anatomy = ActorAnatomyRig.Build(
                    animator.transform, animator, ActorSpecies.Human, profile.id);
                facts.mappedBones = anatomy != null ? anatomy.MappedBoneCount : 0;
                foreach (HumanBodyBones bone in RequiredCoreBones)
                    if (!animator.GetBoneTransform(bone))
                        facts.issues.Add("Missing required Humanoid bone: " + bone);
                if (facts.mappedBones < RequiredCoreBones.Length)
                    facts.issues.Add("ActorAnatomyRig mapped only " + facts.mappedBones + " of " +
                        RequiredCoreBones.Length + " required semantic bones.");
            }

            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            facts.rendererCount = renderers.Length;
            if (renderers.Length == 0) facts.issues.Add("No SkinnedMeshRenderer was imported.");

            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                if (!renderer || !renderer.sharedMesh)
                {
                    facts.issues.Add("A skinned renderer has no mesh.");
                    continue;
                }

                Mesh mesh = renderer.sharedMesh;
                facts.bones += renderer.bones != null ? renderer.bones.Length : 0;
                facts.materialSlots = Mathf.Max(facts.materialSlots,
                    renderer.sharedMaterials != null ? renderer.sharedMaterials.Length : 0);
                if (renderer.bones == null || renderer.bones.Length == 0 ||
                    mesh.bindposes == null || mesh.bindposes.Length != renderer.bones.Length)
                {
                    facts.bindPoseParityValid = false;
                    facts.issues.Add(mesh.name + ": bone array and bind-pose count differ.");
                }
                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                    facts.issues.Add(mesh.name + ": UV0 is missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Normal))
                    facts.issues.Add(mesh.name + ": normals are missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Tangent))
                    facts.issues.Add(mesh.name + ": tangents are missing.");

#pragma warning disable 618
                BoneWeight[] weights = mesh.boneWeights;
#pragma warning restore 618
                if (weights == null || weights.Length != mesh.vertexCount)
                {
                    facts.skinWeightsValid = false;
                    facts.issues.Add(mesh.name + ": bone weights are not readable for every vertex.");
                }
                else
                {
                    for (int vertex = 0; vertex < weights.Length; vertex++)
                    {
                        BoneWeight weight = weights[vertex];
                        float sum = weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3;
                        if (!IsFinite(sum) || sum < 0.98f || sum > 1.02f ||
                            InfluenceCount(weight) > Mathf.Max(1, profile.maxSkinInfluences))
                        {
                            facts.skinWeightsValid = false;
                            facts.issues.Add(mesh.name + ": invalid/non-normalized or >" +
                                profile.maxSkinInfluences + "-influence weights at vertex " + vertex + ".");
                            break;
                        }
                    }
                }

                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    facts.triangles += (int)(mesh.GetIndexCount(submesh) / 3u);

                if (!hasBounds) { combined = renderer.bounds; hasBounds = true; }
                else combined.Encapsulate(renderer.bounds);

                foreach (Material material in renderer.sharedMaterials ?? Array.Empty<Material>())
                {
                    if (!material)
                    {
                        facts.pbrComplete = false;
                        continue;
                    }
                    string name = material.name.ToLowerInvariant();
                    if (name.Contains("skin") || name.Contains("flesh") || name.Contains("epidermis"))
                        facts.explicitSkinSlots++;
                    bool baseMap = HasTexture(material, "_BaseMap", "_MainTex");
                    bool normalMap = HasTexture(material, "_BumpMap", "_NormalMap");
                    bool metallicMap = HasTexture(material, "_MetallicGlossMap", "_MetallicMap");
                    bool occlusionMap = HasTexture(material, "_OcclusionMap", "_OcclusionTexture");
                    facts.pbrComplete &= baseMap && normalMap && metallicMap && occlusionMap;

                    foreach (string property in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_NormalMap",
                                 "_MetallicGlossMap", "_MetallicMap", "_OcclusionMap", "_OcclusionTexture" })
                    {
                        if (!material.HasProperty(property)) continue;
                        Texture2D texture = material.GetTexture(property) as Texture2D;
                        if (texture)
                            facts.maxTextureSize = Mathf.Max(facts.maxTextureSize, Mathf.Max(texture.width, texture.height));
                    }
                }
            }

            facts.lodGroups = model.GetComponentsInChildren<LODGroup>(true).Length;
            if (hasBounds)
            {
                float height = combined.size.y;
                float minHeight = profile.heightMeters != null && profile.heightMeters.Length > 1 ? profile.heightMeters[0] : 1.4f;
                float maxHeight = profile.heightMeters != null && profile.heightMeters.Length > 1 ? profile.heightMeters[1] : 2.2f;
                if (!IsFinite(height) || height < minHeight || height > maxHeight)
                    facts.issues.Add("Imported height " + height.ToString("F3") +
                        "m is outside the profile range [" + minHeight + ", " + maxHeight + "].");
            }

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    facts.clips.Add(clip);
            }
            foreach (string required in profile.requiredAnimationClips ?? Array.Empty<string>())
                if (!TryResolveRequiredClip(facts.clips, required))
                    facts.missingStates.Add(required);

            if (facts.lodGroups == 0)
                facts.warnings.Add("No LODGroup was imported; production LOD0–LOD3 authoring is still required.");
            if (!facts.pbrComplete)
                facts.warnings.Add("One or more imported materials lack a complete BaseColor/Normal/MetallicRoughness/Occlusion texture set.");
            if (facts.missingStates.Count > 0)
                facts.warnings.Add("Missing semantic animation states: " + string.Join(", ", facts.missingStates));
            if (facts.explicitSkinSlots == 0)
                facts.warnings.Add("No explicitly named skin/flesh/epidermis material slot was found for the SkinSSS enhancer.");
            return facts;
        }

        private static readonly HumanBodyBones[] RequiredCoreBones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest,
            HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };

        private static bool TryResolveRequiredClip(List<AnimationClip> clips, string state)
        {
            string[] aliases;
            switch (state)
            {
                case "Idle": aliases = new[] { "idle" }; break;
                case "Walk": aliases = new[] { "walk" }; break;
                case "Run": aliases = new[] { "run" }; break;
                case "Look": aliases = new[] { "look_around" }; break;
                case "Investigate": aliases = new[] { "sweep" }; break;
                case "HitReact": aliases = new[] { "hit_front", "rifle_hit_front", "hit" }; break;
                case "Death": aliases = new[] { "death_backward", "death_forward" }; break;
                case "Aim": aliases = new[] { "rifle_aim" }; break;
                case "Fire": aliases = new[] { "rifle_fire", "rifle_fire_auto" }; break;
                case "Reload": aliases = new[] { "rifle_reload" }; break;
                case "Crouch": aliases = new[] { "crouch", "rifle_crouch_aim", "rifle_crouch_walk" }; break;
                case "Talk": aliases = new[] { "talk_gestures" }; break;
                case "Interact": aliases = new[] { "use_press" }; break;
                case "Flinch": aliases = new[] { "hit_front", "rifle_hit_front", "hit" }; break;
                case "Carry": aliases = new[] { "carry_idle", "carry_walk" }; break;
                // The pinned source set does not include verified shoulder-radio or listening clips.
                case "Listen":
                case "RadioCall": return false;
                default: aliases = new[] { state.ToLowerInvariant() }; break;
            }

            int matches = 0;
            foreach (AnimationClip clip in clips)
            {
                string name = NormalizeClipName(clip.name);
                if (aliases.Any(alias => string.Equals(name, alias, StringComparison.OrdinalIgnoreCase)))
                    matches++;
            }
            return matches == 1;
        }

        private static string NormalizeClipName(string value)
        {
            string name = value ?? string.Empty;
            int separator = Math.Max(name.LastIndexOf('/'), Math.Max(name.LastIndexOf('|'), name.LastIndexOf(':')));
            if (separator >= 0 && separator < name.Length - 1) name = name.Substring(separator + 1);
            return name.Trim().Replace(' ', '_').Replace('-', '_').ToLowerInvariant();
        }

        private static void CreateCandidatePrefab(
            GameObject model,
            Identity identity,
            string prefabPath,
            Entry report)
        {
            GameObject instance = UnityEngine.Object.Instantiate(model);
            try
            {
                instance.name = identity.id + "_Ara3D_Candidate";
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator) animator.applyRootMotion = false;
                EnsureWeaponMount(animator, instance.transform, report);
                report.skinSssVariantsAssigned =
                    CharacterSkinSurfaceAssetBuilder.ApplyRecognizedSkinMaterials(instance);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                if (!saved) throw new InvalidOperationException("Unity did not save the candidate-only prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void EnsureWeaponMount(Animator animator, Transform root, Entry report)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in all)
            {
                string key = ActorAnatomyRig.Normalize(item.name);
                if (key == "mount" || key == "weaponmount" || key == "riflemount" || key == "weaponr")
                {
                    report.weaponMountPresent = true;
                    return;
                }
            }

            Transform hand = animator && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (!hand)
            {
                report.warnings = report.warnings.Concat(new[]
                    { "No Humanoid RightHand was mapped; WeaponMount was not created." }).ToArray();
                return;
            }

            var mount = new GameObject("WeaponMount").transform;
            mount.SetParent(hand, false);
            mount.localPosition = Vector3.zero;
            mount.localRotation = Quaternion.identity;
            mount.localScale = Vector3.one;
            report.weaponMountPresent = true;
            report.warnings = report.warnings.Concat(new[]
                { "Neutral WeaponMount exists at RightHand origin; weapon-specific translation/rotation calibration remains unverified." }).ToArray();
        }

        private static void ApplyFacts(Entry entry, Facts facts)
        {
            entry.humanoidAvatarValid = facts.avatarValid;
            entry.humanoidAvatarHuman = facts.avatarHuman;
            entry.mappedAnatomyBones = facts.mappedBones;
            entry.skinnedMeshRendererCount = facts.rendererCount;
            entry.totalBoneCount = facts.bones;
            entry.triangleCount = facts.triangles;
            entry.maxMaterialSlots = facts.materialSlots;
            entry.maxTextureDimension = facts.maxTextureSize;
            entry.skinWeightsValid = facts.skinWeightsValid;
            entry.bindPoseParityValid = facts.bindPoseParityValid;
            entry.pbrTextureCoverageComplete = facts.pbrComplete;
            entry.explicitSkinMaterialSlots = facts.explicitSkinSlots;
            entry.lodGroupCount = facts.lodGroups;
            entry.importedClipNames = facts.clips.Select(clip => clip.name).ToArray();
            entry.missingRequiredStates = facts.missingStates.ToArray();
            entry.issues = facts.issues.ToArray();
            entry.warnings = facts.warnings.ToArray();
        }

        private static void ConfigureImporter(string assetPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Unity did not recognize the medium FBX as a ModelImporter.");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.globalScale = 1f;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.Import;
            importer.isReadable = true; // Candidate-only CPU audit; never a runtime acceptance setting.
            importer.SaveAndReimport();
        }

        private static bool TechnicalGateReady(Entry item, EnemyCharacterProductionProfile profile)
        {
            // Ara3D intake remains a candidate by design until state semantics, four LODs,
            // material budgets and a calibrated project weapon socket are independently reviewed.
            return item.humanoidAvatarValid && item.humanoidAvatarHuman &&
                   item.skinnedMeshRendererCount > 0 && item.skinWeightsValid &&
                   item.bindPoseParityValid && item.pbrTextureCoverageComplete &&
                   item.maxMaterialSlots > 0 && item.maxMaterialSlots <= profile.maxMaterialSlots &&
                   item.maxTextureDimension > 0 && item.maxTextureDimension <= profile.maxTextureResolution &&
                   item.missingRequiredStates != null && item.missingRequiredStates.Length == 0 &&
                   item.lodGroupCount >= (profile.lods != null ? profile.lods.Length : 4) &&
                   item.weaponMountPresent && item.weaponMountCalibrated;
        }

        private static Entry ImportOne(Candidate source, Identity identity, EnemyCharacterProductionProfile profile)
        {
            var entry = new Entry
            {
                archetypeId = identity.id,
                characterName = identity.model,
                faction = source.faction,
                role = source.role,
                profileId = identity.profile,
                sourceFbxPath = source.fbx.path,
                sourceFbxSha256 = source.fbx.sha256,
                importedModelPath = SourceAssetPath(identity),
                candidatePrefabPath = PrefabPath(identity),
                productionApproved = false,
                weaponMountCalibrated = false,
                status = "candidate_source_not_yet_imported",
                issues = Array.Empty<string>(),
                warnings = Array.Empty<string>()
            };
            try
            {
                EnsureFolder(CandidateFolder(identity) + "/Source");
                EnsureFolder(CandidateFolder(identity) + "/Prefabs");
                string sourceAbsolute = SafeSourcePath(source.fbx.path);
                string destinationAbsolute = Path.GetFullPath(entry.importedModelPath);
                if (!File.Exists(destinationAbsolute))
                {
                    File.Copy(sourceAbsolute, destinationAbsolute, false);
                    entry.sourceFbxCopied = true;
                }
                else if (!string.Equals(Sha256(destinationAbsolute), source.fbx.sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException("Candidate FBX path already contains different bytes; use a new version folder.");
                }

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporter(entry.importedModelPath);
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(entry.importedModelPath);
                if (!model) throw new InvalidOperationException("Unity did not import the candidate FBX GameObject.");

                Facts facts = AuditModel(model, entry.importedModelPath, profile);
                ApplyFacts(entry, facts);
                if (!facts.avatarValid || !facts.avatarHuman || facts.rendererCount == 0)
                {
                    entry.status = "candidate_rejected_by_unity_humanoid_import";
                    return entry;
                }

                if (AssetDatabase.LoadAssetAtPath<GameObject>(entry.candidatePrefabPath))
                {
                    entry.candidatePrefabPreserved = true;
                    entry.warnings = entry.warnings.Concat(new[]
                        { "Existing candidate prefab preserved; no prefab overwrite was attempted." }).ToArray();
                }
                else
                {
                    CreateCandidatePrefab(model, identity, entry.candidatePrefabPath, entry);
                    entry.candidatePrefabCreated = true;
                }

                entry.technicalGateReady = TechnicalGateReady(entry, profile);
                entry.status = entry.technicalGateReady
                    ? "candidate_technical_gate_ready_not_runtime_approved"
                    : "candidate_imported_visual_review_required";
                return entry;
            }
            catch (Exception exception)
            {
                entry.status = "candidate_import_failed";
                entry.issues = entry.issues.Concat(new[]
                    { exception.GetType().Name + ": " + exception.Message }).ToArray();
                return entry;
            }
        }

        private static Facts AuditModel(
            GameObject model, string assetPath, EnemyCharacterProductionProfile profile)
        {
            var result = new Facts();
            Animator animator = model.GetComponentInChildren<Animator>(true);
            result.avatarValid = animator && animator.avatar && animator.avatar.isValid;
            result.avatarHuman = result.avatarValid && animator.avatar.isHuman;
            if (!animator) result.issues.Add("No Animator imported from medium FBX.");
            else if (!result.avatarHuman) result.issues.Add("Unity did not create a valid Humanoid Avatar; Generic fallback is forbidden.");

            if (result.avatarHuman)
            {
                ActorAnatomyRig anatomy = ActorAnatomyRig.Build(
                    animator.transform, animator, ActorSpecies.Human, profile.id);
                result.mappedBones = anatomy != null ? anatomy.MappedBoneCount : 0;
                foreach (HumanBodyBones bone in RequiredCoreBones)
                    if (!animator.GetBoneTransform(bone))
                        result.issues.Add("Required Humanoid bone missing: " + bone);
                if (result.mappedBones < RequiredCoreBones.Length)
                    result.issues.Add("ActorAnatomyRig mapped only " + result.mappedBones + " of 17 core bones.");
            }

            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            result.rendererCount = renderers.Length;
            if (renderers.Length == 0) result.issues.Add("No SkinnedMeshRenderer imported.");
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;

            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                if (!renderer || !renderer.sharedMesh)
                {
                    result.issues.Add("SkinnedMeshRenderer has no shared mesh.");
                    continue;
                }
                Mesh mesh = renderer.sharedMesh;
                result.bones += renderer.bones != null ? renderer.bones.Length : 0;
                result.materialSlots = Mathf.Max(result.materialSlots,
                    renderer.sharedMaterials != null ? renderer.sharedMaterials.Length : 0);
                if (renderer.bones == null || renderer.bones.Length == 0 ||
                    mesh.bindposes == null || mesh.bindposes.Length != renderer.bones.Length)
                {
                    result.bindPoseParityValid = false;
                    result.issues.Add(mesh.name + ": bind-pose count differs from renderer bone count.");
                }

                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) result.issues.Add(mesh.name + ": UV0 missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Normal)) result.issues.Add(mesh.name + ": normals missing.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Tangent)) result.issues.Add(mesh.name + ": tangents missing.");

#pragma warning disable 618
                BoneWeight[] weights = mesh.boneWeights;
#pragma warning restore 618
                if (weights == null || weights.Length != mesh.vertexCount)
                {
                    result.skinWeightsValid = false;
                    result.issues.Add(mesh.name + ": bone weights unavailable for one or more vertices.");
                }
                else
                {
                    for (int vertex = 0; vertex < weights.Length; vertex++)
                    {
                        BoneWeight weight = weights[vertex];
                        float sum = weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3;
                        if (!IsFinite(sum) || sum < 0.98f || sum > 1.02f ||
                            InfluenceCount(weight) > profile.maxSkinInfluences)
                        {
                            result.skinWeightsValid = false;
                            result.issues.Add(mesh.name + ": invalid/unnormalized or over-budget weights at vertex " + vertex);
                            break;
                        }
                    }
                }

                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    result.triangles += (int)(mesh.GetIndexCount(sub) / 3u);

                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);

                foreach (Material material in renderer.sharedMaterials ?? Array.Empty<Material>())
                {
                    if (!material) { result.pbrComplete = false; continue; }
                    string name = material.name.ToLowerInvariant();
                    if (name.Contains("skin") || name.Contains("flesh") || name.Contains("epidermis"))
                        result.explicitSkinSlots++;
                    bool baseColor = HasTexture(material, "_BaseMap", "_MainTex");
                    bool normal = HasTexture(material, "_BumpMap", "_NormalMap");
                    bool metalRough = HasTexture(material, "_MetallicGlossMap", "_MetallicMap");
                    bool occlusion = HasTexture(material, "_OcclusionMap", "_OcclusionTexture");
                    result.pbrComplete &= baseColor && normal && metalRough && occlusion;

                    foreach (string property in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_NormalMap",
                                 "_MetallicGlossMap", "_MetallicMap", "_OcclusionMap", "_OcclusionTexture" })
                    {
                        if (!material.HasProperty(property)) continue;
                        Texture2D texture = material.GetTexture(property) as Texture2D;
                        if (texture)
                            result.maxTextureSize = Mathf.Max(result.maxTextureSize, Mathf.Max(texture.width, texture.height));
                    }
                }
            }

            result.lodGroups = model.GetComponentsInChildren<LODGroup>(true).Length;
            if (hasBounds)
            {
                float height = bounds.size.y;
                float min = profile.heightMeters != null && profile.heightMeters.Length > 1 ? profile.heightMeters[0] : 1.4f;
                float max = profile.heightMeters != null && profile.heightMeters.Length > 1 ? profile.heightMeters[1] : 2.2f;
                if (!IsFinite(height) || height < min || height > max)
                    result.issues.Add("Imported height " + height.ToString("F3") + "m is outside profile range.");
            }

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    result.clips.Add(clip);
            }
            foreach (string state in profile.requiredAnimationClips ?? Array.Empty<string>())
                if (!HasRequiredClip(result.clips, state))
                    result.missingStates.Add(state);

            if (result.lodGroups == 0) result.warnings.Add("No LODGroup imported; LOD0-LOD3 authoring remains required.");
            if (!result.pbrComplete) result.warnings.Add("Imported material set lacks at least one BaseColor/Normal/MetallicRoughness/Occlusion map.");
            if (result.missingStates.Count > 0) result.warnings.Add("Missing semantic animation states: " + string.Join(", ", result.missingStates));
            if (result.explicitSkinSlots == 0) result.warnings.Add("No material name explicitly identifies skin/flesh/epidermis for SkinSSS.");
            return result;
        }

        private static readonly HumanBodyBones[] RequiredCoreBones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest,
            HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };

        private static bool HasRequiredClip(List<AnimationClip> clips, string state)
        {
            string[] aliases;
            switch (state)
            {
                case "Idle": aliases = new[] { "idle" }; break;
                case "Walk": aliases = new[] { "walk" }; break;
                case "Run": aliases = new[] { "run" }; break;
                case "Look": aliases = new[] { "look_around" }; break;
                case "Investigate": aliases = new[] { "sweep" }; break;
                case "HitReact": aliases = new[] { "hit_front", "rifle_hit_front", "hit" }; break;
                case "Death": aliases = new[] { "death_backward", "death_forward" }; break;
                case "Aim": aliases = new[] { "rifle_aim" }; break;
                case "Fire": aliases = new[] { "rifle_fire", "rifle_fire_auto" }; break;
                case "Reload": aliases = new[] { "rifle_reload" }; break;
                case "Crouch": aliases = new[] { "crouch", "rifle_crouch_aim", "rifle_crouch_walk" }; break;
                case "Talk": aliases = new[] { "talk_gestures" }; break;
                case "Interact": aliases = new[] { "use_press" }; break;
                case "Flinch": aliases = new[] { "hit_front", "rifle_hit_front", "hit" }; break;
                case "Carry": aliases = new[] { "carry_idle", "carry_walk" }; break;
                case "Listen":
                case "RadioCall":
                    return false; // No verified semantic clip in the pinned export set.
                default: aliases = new[] { state.ToLowerInvariant() }; break;
            }
            int matches = 0;
            foreach (AnimationClip clip in clips)
            {
                string name = NormalizeClipName(clip.name);
                if (aliases.Any(alias => string.Equals(name, alias, StringComparison.OrdinalIgnoreCase)))
                    matches++;
            }
            return matches == 1;
        }

        private static string NormalizeClipName(string value)
        {
            string name = value ?? string.Empty;
            int separator = Math.Max(name.LastIndexOf('/'), Math.Max(name.LastIndexOf('|'), name.LastIndexOf(':')));
            if (separator >= 0 && separator < name.Length - 1) name = name.Substring(separator + 1);
            return name.Trim().Replace(' ', '_').Replace('-', '_').ToLowerInvariant();
        }

        private static void CreateCandidatePrefab(GameObject model, Identity identity, string prefabPath, Entry entry)
        {
            GameObject instance = UnityEngine.Object.Instantiate(model);
            try
            {
                instance.name = identity.id + "_Ara3D_Candidate";
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator) animator.applyRootMotion = false;

                EnsureWeaponMount(animator, instance.transform, entry);
                entry.skinSssVariantsAssigned = CharacterSkinSurfaceAssetBuilder.ApplyRecognizedSkinMaterials(instance);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                if (!prefab) throw new InvalidOperationException("Unity failed to save the candidate-only prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void EnsureWeaponMount(Animator animator, Transform root, Entry entry)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                string key = ActorAnatomyRig.Normalize(child.name);
                if (key == "mount" || key == "weaponmount" || key == "riflemount" || key == "weaponr")
                {
                    entry.weaponMountPresent = true;
                    return;
                }
            }
            Transform hand = animator && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (!hand)
            {
                entry.warnings = entry.warnings.Concat(new[] { "RightHand is unmapped; no WeaponMount was created." }).ToArray();
                return;
            }
            var mount = new GameObject("WeaponMount").transform;
            mount.SetParent(hand, false);
            mount.localPosition = Vector3.zero;
            mount.localRotation = Quaternion.identity;
            mount.localScale = Vector3.one;
            entry.weaponMountPresent = true;
            entry.warnings = entry.warnings.Concat(new[] {
                "Neutral WeaponMount created at RightHand origin; weapon-specific position/rotation calibration remains unverified."
            }).ToArray();
        }

        private static void ApplyFacts(Entry entry, Facts f)
        {
            entry.humanoidAvatarValid = f.avatarValid;
            entry.humanoidAvatarHuman = f.avatarHuman;
            entry.mappedAnatomyBones = f.mappedBones;
            entry.skinnedMeshRendererCount = f.rendererCount;
            entry.totalBoneCount = f.bones;
            entry.triangleCount = f.triangles;
            entry.maxMaterialSlots = f.materialSlots;
            entry.maxTextureDimension = f.maxTextureSize;
            entry.skinWeightsValid = f.skinWeightsValid;
            entry.bindPoseParityValid = f.bindPoseParityValid;
            entry.pbrTextureCoverageComplete = f.pbrComplete;
            entry.explicitSkinMaterialSlots = f.explicitSkinSlots;
            entry.lodGroupCount = f.lodGroups;
            entry.importedClipNames = f.clips.Select(clip => clip.name).ToArray();
            entry.missingRequiredStates = f.missingStates.ToArray();
            entry.issues = f.issues.ToArray();
            entry.warnings = f.warnings.ToArray();
        }

        private static bool HasTexture(Material material, params string[] properties)
        {
            foreach (string property in properties)
                if (material.HasProperty(property) && material.GetTexture(property)) return true;
            return false;
        }

        private static int InfluenceCount(BoneWeight w)
        {
            return (w.weight0 > 0.0001f ? 1 : 0) +
                   (w.weight1 > 0.0001f ? 1 : 0) +
                   (w.weight2 > 0.0001f ? 1 : 0) +
                   (w.weight3 > 0.0001f ? 1 : 0);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsSha256(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 64) return false;
            for (int i = 0; i < value.Length; i++) if (!Uri.IsHexDigit(value[i])) return false;
            return true;
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static string CandidateFolder(Identity identity)
        {
            return CandidateRoot + "/" + identity.id + "/Candidate/Ara3D";
        }
        private static string SourceAssetPath(Identity identity)
        {
            return CandidateFolder(identity) + "/Source/" + identity.model + ".fbx";
        }
        private static string PrefabPath(Identity identity)
        {
            return CandidateFolder(identity) + "/Prefabs/" + identity.id + "_Ara3D_Candidate.prefab";
        }
        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            if (parts.Length == 0 || parts[0] != "Assets")
                throw new InvalidOperationException("Candidate folder must be under Assets/: " + path);
            string current = "Assets";
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                    if (!AssetDatabase.IsValidFolder(next))
                        throw new IOException("Unity failed to create folder: " + next);
                }
                current = next;
            }
        }
        private static void WriteReport(Report report)
        {
            string directory = Path.GetDirectoryName(ReportPath);
            if (string.IsNullOrEmpty(directory)) throw new InvalidOperationException("Candidate report path is invalid.");
            Directory.CreateDirectory(directory);
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true) + Environment.NewLine, Encoding.UTF8);
        }
    }
}
#endif
