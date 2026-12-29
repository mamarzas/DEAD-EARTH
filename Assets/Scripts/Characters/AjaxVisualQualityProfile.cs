using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Per-character texture sampling and skinning profile for Ajax.
    /// This changes runtime sampler state only; it never edits source textures,
    /// material colours, UVs, meshes, or shared project QualitySettings.
    /// </summary>
    public static class AjaxVisualQualityProfile
    {
        public const int LowAnisotropy = 2;
        public const int BalancedAnisotropy = 4;
        public const int HighAnisotropy = 8;
        private static bool warnedAnisotropyDisabled;
        private static bool warnedAnisotropyForced;
        private static bool warnedMissingMipmaps;

        public static void Apply(GameObject visualRoot, int qualityLevel)
        {
            if (!visualRoot)
                return;

            int anisotropy = qualityLevel <= 0
                ? LowAnisotropy
                : qualityLevel == 1
                    ? BalancedAnisotropy
                    : HighAnisotropy;

            FilterMode filter = qualityLevel <= 0
                ? FilterMode.Bilinear
                : FilterMode.Trilinear;

            bool cinematicSkinning = qualityLevel >= 2;
            AnisotropicFiltering globalAnisotropy = QualitySettings.anisotropicFiltering;
            if (globalAnisotropy == AnisotropicFiltering.Disable && !warnedAnisotropyDisabled)
            {
                Debug.LogWarning(
                    "[Ajax Visual Quality] Global anisotropic filtering is Disabled. " +
                    "Ajax per-texture 2x/4x/8x levels are stored but the GPU will not use them. " +
                    "Set the project Quality level to Per Texture to enable this profile.");
                warnedAnisotropyDisabled = true;
            }
            else if (globalAnisotropy == AnisotropicFiltering.ForceEnable && !warnedAnisotropyForced)
            {
                Debug.LogWarning(
                    "[Ajax Visual Quality] Global anisotropic filtering is Forced On. " +
                    "Unity overrides per-texture values from 1x to 9x; Ajax tier-specific anisotropy is not preserved.");
                warnedAnisotropyForced = true;
            }

            var processedTextures = new HashSet<int>();

            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                if (!renderer)
                    continue;

                SkinnedMeshRenderer skinned = renderer as SkinnedMeshRenderer;
                if (skinned)
                {
                    // Keep the imported per-vertex influence count. Do not silently
                    // downgrade Ajax shoulder, knee, or hand deformation on mobile.
                    skinned.quality = SkinQuality.Auto;
                    skinned.updateWhenOffscreen = false;
                    skinned.skinnedMotionVectors = cinematicSkinning;
                }

                Material[] materials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (!material)
                        continue;

                    string[] properties = material.GetTexturePropertyNames();
                    for (int propertyIndex = 0; propertyIndex < properties.Length; propertyIndex++)
                    {
                        Texture2D texture = material.GetTexture(properties[propertyIndex]) as Texture2D;
                        if (!texture || !processedTextures.Add(texture.GetInstanceID()))
                            continue;

                        // Anisotropy is particularly important for oblique views of
                        // Ajax's camouflage, carrier webbing, pouches and boot detail.
                        texture.filterMode = filter;
                        texture.anisoLevel = Mathf.Clamp(anisotropy, 1, 16);
                        texture.mipMapBias = 0f;
                        if (texture.mipmapCount <= 1 && !warnedMissingMipmaps)
                        {
                            Debug.LogWarning(
                                "[Ajax Visual Quality] At least one Ajax texture has no mip chain. " +
                                "Trilinear filtering cannot provide cross-mip transitions until its importer generates mipmaps.");
                            warnedMissingMipmaps = true;
                        }
                    }
                }
            }
        }
    }
}
