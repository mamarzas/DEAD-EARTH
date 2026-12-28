#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Creates shared, deterministic skin microdetail assets and non-destructive URP
    /// SSS material variants. Only materials with an explicit skin/flesh/epidermis
    /// name are considered; cloth, rubber, boots, hair, eyes and gear are never guessed.
    /// The original imported material and source model remain unchanged.
    /// </summary>
    public static class CharacterSkinSurfaceAssetBuilder
    {
        private const string Root = "Assets/Generated/CharacterSkinSSS";
        private const string TextureRoot = Root + "/Textures";
        private const string MaterialRoot = Root + "/Materials";
        private const string PoreNormalPath = TextureRoot + "/DE_Skin_PoreMicroNormal_512.asset";
        private const string DetailMaskPath = TextureRoot + "/DE_Skin_ToneRoughnessBlemish_512.asset";
        private const string ThicknessFallbackPath = TextureRoot + "/DE_Skin_ThinTissueFallback_1.asset";
        private const int TextureSize = 512;
        private const int PorePeriodX = 72;
        private const int PorePeriodY = 68;

        private static Texture2D poreNormal;
        private static Texture2D detailMask;
        private static Texture2D thicknessFallback;

        [MenuItem("DEAD-EARTH/Characters/Generate Shared Skin SSS Microdetail Assets")]
        public static void GenerateSharedAssetsMenu()
        {
            EnsureSharedTextures();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Skin SSS] Generated shared tileable 512px pore-normal and tone/roughness/blemish maps. No character or source material was modified.");
        }

        [MenuItem("DEAD-EARTH/Characters/Create Skin SSS Variants From Selected Materials")]
        private static void CreateSelectedMaterialVariants()
        {
            Material[] selected = Selection.GetFiltered<Material>(SelectionMode.Assets);
            if (selected == null || selected.Length == 0)
            {
                Debug.LogWarning("[Skin SSS] Select one or more imported skin materials in the Project window.");
                return;
            }

            var targetPaths = new System.Collections.Generic.List<string>();
            int explicitSkinCount = 0;
            foreach (Material material in selected)
            {
                if (!IsExplicitSkinMaterial(material))
                    continue;

                explicitSkinCount++;
                string sourcePath = AssetDatabase.GetAssetPath(material);
                string stableId = Hash128.Compute(sourcePath + "|" + material.name)
                    .ToString().Substring(0, 10);
                targetPaths.Add(MaterialRoot + "/" + Sanitize(material.name) +
                    "_SkinSSS_" + stableId + ".mat");
            }

            if (explicitSkinCount == 0)
            {
                Debug.LogWarning("[Skin SSS] No selected material has an explicit skin/flesh/epidermis name. No material was modified.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Create derived URP SkinSSS material assets from the selected, explicitly named skin materials. Source materials and character prefabs will remain unchanged.",
                targetPaths.ToArray()))
                return;

            Shader shader = Shader.Find("DeadEarth/Character/SkinSSS");
            if (!shader)
            {
                Debug.LogError("[Skin SSS] Shader DeadEarth/Character/SkinSSS was not found.");
                return;
            }

            EnsureSharedTextures();
            int createdOrUpdated = 0;
            foreach (Material material in selected)
            {
                if (!IsExplicitSkinMaterial(material))
                    continue;
                if (CreateOrUpdateVariant(material, shader))
                    createdOrUpdated++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Skin SSS] " + createdOrUpdated +
                " derived material variant(s) created/updated. Assign these variants only to the intended skin slots after visual review.");
        }

        [MenuItem("DEAD-EARTH/Characters/Create Skin SSS Variants From Selected Materials", true)]
        private static bool ValidateSelectedMaterialVariants()
        {
            return Selection.GetFiltered<Material>(SelectionMode.Assets).Length > 0;
        }

        [MenuItem("DEAD-EARTH/Characters/Apply Skin SSS To Existing Character Prefabs")]
        private static void ApplySkinSssToExistingPrefabs()
        {
            CharacterArchetypeCatalogData catalog = CharacterArchetypeCatalog.Load();
            var validationErrors = CharacterArchetypeCatalog.Validate(catalog);
            if (validationErrors.Count > 0)
            {
                foreach (string error in validationErrors)
                    Debug.LogError("[Skin SSS Catalog] " + error);
                return;
            }

            var prefabPaths = new System.Collections.Generic.List<string>();
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.prefabPath))
                    continue;

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath);
                if (!prefab)
                    continue;

                SkinnedMeshRenderer[] renderers =
                    prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                bool hasExplicitSkinSlot = false;
                for (int r = 0; r < renderers.Length && !hasExplicitSkinSlot; r++)
                {
                    if (!renderers[r]) continue;
                    Material[] materials = renderers[r].sharedMaterials;
                    if (materials == null) continue;
                    for (int m = 0; m < materials.Length; m++)
                    {
                        if (IsExplicitSkinMaterial(materials[m]) &&
                            materials[m].shader.name != "DeadEarth/Character/SkinSSS")
                        {
                            hasExplicitSkinSlot = true;
                            break;
                        }
                    }
                }

                if (hasExplicitSkinSlot)
                    prefabPaths.Add(entry.prefabPath);
            }

            if (prefabPaths.Count == 0)
            {
                Debug.Log("[Skin SSS] No existing character prefab contains a non-SSS material explicitly named skin/flesh/epidermis. No prefab was changed. Import source models or select known skin materials manually.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Update only existing character prefab renderer slots whose source material names explicitly identify skin/flesh/epidermis. Derived materials are created separately; original imported materials and source meshes are preserved.",
                prefabPaths.ToArray()))
                return;

            Shader skinShader = Shader.Find("DeadEarth/Character/SkinSSS");
            if (!skinShader)
            {
                Debug.LogError("[Skin SSS] Shader DeadEarth/Character/SkinSSS was not found.");
                return;
            }

            EnsureSharedTextures();
            int updatedPrefabs = 0;
            int convertedSlots = 0;
            int failedPrefabs = 0;

            foreach (string prefabPath in prefabPaths)
            {
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(prefabPath);
                    if (!root)
                    {
                        failedPrefabs++;
                        Debug.LogError("[Skin SSS] Could not load prefab contents: " + prefabPath);
                        continue;
                    }

                    int converted = ApplyRecognizedSkinMaterials(root);
                    if (converted <= 0)
                        continue;

                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    if (!saved)
                        throw new InvalidOperationException("Unity did not save the updated prefab.");

                    updatedPrefabs++;
                    convertedSlots += converted;
                }
                catch (Exception exception)
                {
                    failedPrefabs++;
                    Debug.LogError("[Skin SSS] Failed prefab " + prefabPath + ": " + exception);
                }
                finally
                {
                    if (root)
                        PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Skin SSS] Updated " + updatedPrefabs + " prefab(s), converted " +
                convertedSlots + " explicit skin material slot(s), failures " + failedPrefabs +
                ". Unknown materials and source GLB assets were left untouched.");
        }

        [MenuItem("DEAD-EARTH/Characters/Apply Skin SSS To Existing Character Prefabs", true)]
        private static bool ValidateApplySkinSssToExistingPrefabs()
        {
            return AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/Resources/CharacterArchetypes/ProductionManifestV1.json") != null;
        }

        /// <summary>
        /// Applies variants only to clearly named skin materials on an imported character
        /// instance. It preserves every renderer slot and the four-slot character budget.
        /// </summary>
        public static int ApplyRecognizedSkinMaterials(GameObject characterRoot)
        {
            if (!characterRoot)
                return 0;

            Shader skinShader = Shader.Find("DeadEarth/Character/SkinSSS");
            if (!skinShader)
            {
                Debug.LogWarning("[Skin SSS] Skin shader is not available; the imported character was left unchanged.", characterRoot);
                return 0;
            }

            SkinnedMeshRenderer[] renderers =
                characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            bool hasCandidate = false;
            for (int r = 0; r < renderers.Length && !hasCandidate; r++)
            {
                Material[] materials = renderers[r] ? renderers[r].sharedMaterials : null;
                if (materials == null) continue;
                for (int m = 0; m < materials.Length; m++)
                    hasCandidate |= IsExplicitSkinMaterial(materials[m]);
            }

            if (!hasCandidate)
                return 0;

            EnsureSharedTextures();
            EnsureFolder(MaterialRoot);

            int converted = 0;
            for (int r = 0; r < renderers.Length; r++)
            {
                SkinnedMeshRenderer renderer = renderers[r];
                if (!renderer) continue;

                Material[] materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0) continue;

                bool changed = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (!IsExplicitSkinMaterial(source))
                        continue;

                    Material variant = CreateOrUpdateVariant(source, skinShader);
                    if (!variant) continue;

                    materials[m] = variant;
                    changed = true;
                    converted++;
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                    EditorUtility.SetDirty(renderer);
                }
            }

            if (converted > 0)
                Debug.Log("[Skin SSS] Assigned " + converted +
                    " derived skin material variant(s) to " + characterRoot.name +
                    ". Original imported materials and source mesh assets remain untouched.", characterRoot);

            return converted;
        }

        private static bool IsExplicitSkinMaterial(Material material)
        {
            if (!material || !material.shader)
                return false;

            string key = material.name.ToLowerInvariant()
                .Replace("-", "_")
                .Replace(" ", "_");

            return key.Contains("skin") ||
                   key.Contains("flesh") ||
                   key.Contains("epidermis");
        }

        private static Material CreateOrUpdateVariant(Material source, Shader skinShader)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string stableId = Hash128.Compute(
                sourcePath + "|" + source.name).ToString().Substring(0, 10);
            string variantName = Sanitize(source.name) + "_SkinSSS_" + stableId;
            string variantPath = MaterialRoot + "/" + variantName + ".mat";

            Material variant = AssetDatabase.LoadAssetAtPath<Material>(variantPath);
            if (!variant)
            {
                variant = new Material(skinShader)
                {
                    name = variantName,
                    enableInstancing = true
                };
                AssetDatabase.CreateAsset(variant, variantPath);
            }
            else if (variant.shader != skinShader)
            {
                variant.shader = skinShader;
            }

            CopyTexture(source, variant, "_BaseMap", "_MainTex", "_BaseMap", "_BaseColorMap", "_BaseColorTexture");
            CopyTexture(source, variant, "_BumpMap", "_BumpMap", "_NormalMap", "_NormalTexture");
            bool hasMetallicGlossMap = CopyTexture(
                source, variant, "_MetallicGlossMap", "_MetallicGlossMap", "_MetallicMap");
            CopyTexture(source, variant, "_OcclusionMap", "_OcclusionMap", "_OcclusionTexture");
            CopyTexture(source, variant, "_ThicknessMap",
                "_ThicknessMap", "_Thickness", "_ThicknessTexture", "_SubsurfaceMask");

            // A missing metal/smoothness map must not turn skin into a metallic mirror.
            // Skin defaults to dielectric response and conservative smoothness.
            variant.SetFloat("_UseMetallicMap", hasMetallicGlossMap ? 1f : 0f);

            CopyColor(source, variant, "_BaseColor", "_Color", "_BaseColorFactor");
            CopyFloat(source, variant, "_BumpScale", 1f);
            CopyFloat(source, variant, "_Metallic", 0f);
            CopyFloat(source, variant, "_Smoothness", 0.34f);
            CopyFloat(source, variant, "_Glossiness", 0.34f);
            CopyFloat(source, variant, "_OcclusionStrength", 1f);

            if (!variant.GetTexture("_ThicknessMap"))
                variant.SetTexture("_ThicknessMap", thicknessFallback);

            variant.SetTexture("_SkinMicroNormalMap", poreNormal);
            variant.SetFloat("_SkinMicroNormalStrength", 0.13f);
            variant.SetTexture("_SkinRoughnessMap", detailMask);
            variant.SetTexture("_SkinDetailMaskMap", detailMask);
            variant.SetFloat("_SkinRoughnessStrength", 0.22f);
            variant.SetFloat("_SkinToneVariationStrength", 0.18f);
            variant.SetFloat("_SkinBlemishStrength", 0.12f);
            variant.SetFloat("_ThicknessStrength", 0.55f);
            variant.SetColor("_ScatterColor", new Color(.78f,.34f,.25f,1f));
            variant.SetFloat("_ScatterStrength", 0.19f);
            variant.SetFloat("_ScatterPower", 2.8f);
            variant.SetFloat("_ScatterDistortion", 0.24f);
            variant.SetFloat("_ScatterWrap", 0.18f);
            variant.SetFloat("_SkinWarmth", 0.62f);
            variant.SetFloat("_SkinWetness", 0f);
            variant.SetFloat("_WetSmoothnessBoost", 0.11f);

            EditorUtility.SetDirty(variant);
            return variant;
        }

        private static bool CopyTexture(
            Material source, Material destination, string destinationProperty,
            params string[] sourceProperties)
        {
            if (!destination.HasProperty(destinationProperty))
                return false;

            for (int i = 0; i < sourceProperties.Length; i++)
            {
                string property = sourceProperties[i];
                if (!source.HasProperty(property))
                    continue;

                Texture texture = source.GetTexture(property);
                if (!texture) continue;

                destination.SetTexture(destinationProperty, texture);
                destination.SetTextureScale(destinationProperty, source.GetTextureScale(property));
                destination.SetTextureOffset(destinationProperty, source.GetTextureOffset(property));
                return true;
            }

            return false;
        }

        private static void CopyColor(
            Material source, Material destination, string destinationProperty,
            params string[] sourceProperties)
        {
            if (!destination.HasProperty(destinationProperty))
                return;

            for (int i = 0; i < sourceProperties.Length; i++)
            {
                string property = sourceProperties[i];
                if (!source.HasProperty(property)) continue;
                destination.SetColor(destinationProperty, source.GetColor(property));
                return;
            }
        }

        private static void CopyFloat(
            Material source, Material destination, string property, float fallback)
        {
            if (!destination.HasProperty(property))
                return;

            float value = source.HasProperty(property) ? source.GetFloat(property) : fallback;
            destination.SetFloat(property, IsFinite(value) ? value : fallback);
        }

        private static void EnsureSharedTextures()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder(Root);
            EnsureFolder(TextureRoot);
            EnsureFolder(MaterialRoot);

            poreNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(PoreNormalPath);
            if (!poreNormal)
            {
                poreNormal = BuildPoreNormal();
                AssetDatabase.CreateAsset(poreNormal, PoreNormalPath);
            }

            detailMask = AssetDatabase.LoadAssetAtPath<Texture2D>(DetailMaskPath);
            if (!detailMask)
            {
                detailMask = BuildDetailMask();
                AssetDatabase.CreateAsset(detailMask, DetailMaskPath);
            }

            thicknessFallback = AssetDatabase.LoadAssetAtPath<Texture2D>(ThicknessFallbackPath);
            if (!thicknessFallback)
            {
                thicknessFallback = new Texture2D(1, 1, TextureFormat.RGBA32, false, true)
                {
                    name = "DE Skin | Neutral Thin Tissue Fallback",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                thicknessFallback.SetPixel(0, 0, new Color(.35f,.35f,.35f,1f));
                thicknessFallback.Apply(false, false);
                AssetDatabase.CreateAsset(thicknessFallback, ThicknessFallbackPath);
            }
        }

        private static Texture2D BuildPoreNormal()
        {
            var height = new float[TextureSize * TextureSize];
            var pixels = new Color32[height.Length];
            float texel = 1f / TextureSize;

            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float u = (x + .5f) * texel;
                float v = (y + .5f) * texel;
                height[y * TextureSize + x] = EvaluateSkinHeight(u, v);
            }

            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                int index = y * TextureSize + x;
                int left = y * TextureSize + (x + TextureSize - 1) % TextureSize;
                int right = y * TextureSize + (x + 1) % TextureSize;
                int down = ((y + TextureSize - 1) % TextureSize) * TextureSize + x;
                int up = ((y + 1) % TextureSize) * TextureSize + x;

                float dx = (height[right] - height[left]) * 12f;
                float dy = (height[up] - height[down]) * 12f;
                Vector3 normal = new Vector3(-dx, -dy, 1f).normalized;
                pixels[index] = new Color32(
                    ToByte(normal.x * .5f + .5f),
                    ToByte(normal.y * .5f + .5f),
                    ToByte(normal.z * .5f + .5f),
                    255);
            }

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, true)
            {
                name = "DE Skin | Tileable Pore Micro Normal 512",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static float EvaluateSkinHeight(float u, float v)
        {
            float broad = PeriodicValueNoise(u, v, 9, 11, 101);
            float fine = PeriodicValueNoise(u, v, 37, 43, 211);
            float pores = EvaluatePoreField(u, v);
            return 0.5f + (broad - .5f) * .0045f +
                (fine - .5f) * .0025f - pores * .022f;
        }

        private static float EvaluatePoreField(float u, float v)
        {
            float px = u * PorePeriodX;
            float py = v * PorePeriodY;
            int cellX = Mathf.FloorToInt(px);
            int cellY = Mathf.FloorToInt(py);
            float nearestSquared = 1f;

            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int cx = cellX + ox;
                int cy = cellY + oy;
                uint seed = (uint)(PositiveMod(cx, PorePeriodX) * 73856093 ^
                                   PositiveMod(cy, PorePeriodY) * 19349663 ^ 31337);
                float centerX = cx + .22f + Hash01(seed, 17) * .56f;
                float centerY = cy + .22f + Hash01(seed, 43) * .56f;
                float dx = px - centerX;
                float dy = py - centerY;
                nearestSquared = Mathf.Min(nearestSquared, dx * dx + dy * dy);
            }

            // Shallow, slightly irregular depressions; never a black pinhole pattern.
            return Mathf.Exp(-nearestSquared * 42f);
        }

        private static Texture2D BuildDetailMask()
        {
            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float u = (x + .5f) / TextureSize;
                float v = (y + .5f) / TextureSize;
                float broad = PeriodicValueNoise(u, v, 11, 13, 809);
                float micro = PeriodicValueNoise(u, v, 59, 67, 911);

                float roughness = Mathf.Clamp(
                    .51f + (broad - .5f) * .13f + (micro - .5f) * .045f,
                    .34f, .72f);

                float rednessField = PeriodicValueNoise(u, v, 17, 19, 1201);
                float redness = Mathf.Clamp01((rednessField - .54f) * 1.15f) * .34f;

                float blemish = EvaluateBlemishField(u, v);
                pixels[y * TextureSize + x] = new Color32(
                    ToByte(roughness),
                    ToByte(redness),
                    ToByte(blemish * .55f),
                    255);
            }

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, true)
            {
                name = "DE Skin | Tone Roughness Blemish Mask 512",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static float EvaluateBlemishField(float u, float v)
        {
            const int periodX = 23;
            const int periodY = 21;
            float px = u * periodX;
            float py = v * periodY;
            int cellX = Mathf.FloorToInt(px);
            int cellY = Mathf.FloorToInt(py);
            float nearestSquared = 1f;

            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int cx = cellX + ox;
                int cy = cellY + oy;
                uint seed = (uint)(PositiveMod(cx, periodX) * 83492791 ^
                                   PositiveMod(cy, periodY) * 297121507 ^ 8191);
                float centerX = cx + .18f + Hash01(seed, 7) * .64f;
                float centerY = cy + .18f + Hash01(seed, 29) * .64f;
                float dx = px - centerX;
                float dy = py - centerY;
                nearestSquared = Mathf.Min(nearestSquared, dx * dx + dy * dy);
            }

            return Mathf.Exp(-nearestSquared * 54f);
        }

        private static float PeriodicValueNoise(
            float u, float v, int periodX, int periodY, uint seed)
        {
            float x = Mathf.Repeat(u, 1f) * periodX;
            float y = Mathf.Repeat(v, 1f) * periodY;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = Fade(x - x0);
            float ty = Fade(y - y0);

            float a = Hash01((uint)(PositiveMod(x0, periodX) * 73856093 ^
                                    PositiveMod(y0, periodY) * 19349663) ^ seed, 1);
            float b = Hash01((uint)(PositiveMod(x0 + 1, periodX) * 73856093 ^
                                    PositiveMod(y0, periodY) * 19349663) ^ seed, 1);
            float c = Hash01((uint)(PositiveMod(x0, periodX) * 73856093 ^
                                    PositiveMod(y0 + 1, periodY) * 19349663) ^ seed, 1);
            float d = Hash01((uint)(PositiveMod(x0 + 1, periodX) * 73856093 ^
                                    PositiveMod(y0 + 1, periodY) * 19349663) ^ seed, 1);

            float ab = Mathf.Lerp(a, b, tx);
            float cd = Mathf.Lerp(c, d, tx);
            return Mathf.Lerp(ab, cd, ty);
        }

        private static float Fade(float t) =>
            t * t * t * (t * (t * 6f - 15f) + 10f);

        private static uint Mix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                value ^= value >> 16;
                return value;
            }
        }

        private static float Hash01(uint value, uint salt) =>
            (Mix(value ^ (salt * 0x9e3779b9u)) & 0x00FFFFFFu) / 16777215f;

        private static int PositiveMod(int value, int modulus)
        {
            int result = value % modulus;
            return result < 0 ? result + modulus : result;
        }

        private static byte ToByte(float value) =>
            (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * 255f), 0, 255);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "SkinMaterial";
            foreach (char invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');
            return value.Replace('/', '_').Replace('\\', '_');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif