using NUnit.Framework;
using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class AjaxVisualQualityProfileTests
    {
        private GameObject root;
        private Texture2D texture;
        private Material material;
        private AnisotropicFiltering previousAnisotropicFiltering;

        [TearDown]
        public void TearDown()
        {
            if (root)
                Object.DestroyImmediate(root);
            if (material)
                Object.DestroyImmediate(material);
            if (texture)
                Object.DestroyImmediate(texture);
            QualitySettings.anisotropicFiltering = previousAnisotropicFiltering;
        }

        [SetUp]
        public void SetUp()
        {
            previousAnisotropicFiltering = QualitySettings.anisotropicFiltering;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            root = new GameObject("AjaxVisualQualityTest");
            texture = new Texture2D(16, 16, TextureFormat.RGBA32, true);
            Shader shader = Shader.Find("Unlit/Texture");
            if (!shader)
                Assert.Ignore("The built-in Unlit/Texture shader is unavailable in this test environment.");

            material = new Material(shader);
            material.SetTexture("_MainTex", texture);
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        [Test]
        public void LowQualityUsesBilinearAndTwoTimesAnisotropy()
        {
            AjaxVisualQualityProfile.Apply(root, 0);

            Assert.AreEqual(FilterMode.Bilinear, texture.filterMode);
            Assert.AreEqual(2, texture.anisoLevel);
            Assert.AreEqual(0f, texture.mipMapBias, 0.0001f);
        }

        [Test]
        public void BalancedQualityUsesTrilinearAndFourTimesAnisotropy()
        {
            AjaxVisualQualityProfile.Apply(root, 1);

            Assert.AreEqual(FilterMode.Trilinear, texture.filterMode);
            Assert.AreEqual(4, texture.anisoLevel);
        }

        [Test]
        public void HighQualityUsesTrilinearAndEightTimesAnisotropy()
        {
            AjaxVisualQualityProfile.Apply(root, 2);

            Assert.AreEqual(FilterMode.Trilinear, texture.filterMode);
            Assert.AreEqual(8, texture.anisoLevel);
        }

        [Test]
        public void SamplingProfileDoesNotModifyGlobalQualitySettings()
        {
            int textureLimit = QualitySettings.globalTextureMipmapLimit;
            AnisotropicFiltering filtering = QualitySettings.anisotropicFiltering;

            AjaxVisualQualityProfile.Apply(root, 2);

            Assert.AreEqual(textureLimit, QualitySettings.globalTextureMipmapLimit);
            Assert.AreEqual(filtering, QualitySettings.anisotropicFiltering);
        }

        [Test]
        public void SamplingProfileDoesNotAlterSourcePixelsOrMaterialColour()
        {
            Color sourcePixel = new Color(0.31f, 0.42f, 0.53f, 1f);
            texture.SetPixel(0, 0, sourcePixel);
            texture.Apply(false, false);
            Color materialColour = material.HasProperty("_Color")
                ? material.GetColor("_Color")
                : Color.white;

            AjaxVisualQualityProfile.Apply(root, 2);

            Color sampledPixel = texture.GetPixel(0, 0);
            Assert.AreEqual(sourcePixel.r, sampledPixel.r, 0.0001f);
            Assert.AreEqual(sourcePixel.g, sampledPixel.g, 0.0001f);
            Assert.AreEqual(sourcePixel.b, sampledPixel.b, 0.0001f);
            if (material.HasProperty("_Color"))
                Assert.AreEqual(materialColour, material.GetColor("_Color"));
            Assert.AreSame(texture, material.GetTexture("_MainTex"));
        }

        [Test]
        public void SkinningPolicyPreservesAutomaticInfluenceQualityAndDisablesOffscreenUpdates()
        {
            SkinnedMeshRenderer skinned = root.AddComponent<SkinnedMeshRenderer>();
            skinned.quality = SkinQuality.Bone1;
            skinned.updateWhenOffscreen = true;
            skinned.skinnedMotionVectors = false;

            AjaxVisualQualityProfile.Apply(root, 0);

            Assert.AreEqual(SkinQuality.Auto, skinned.quality);
            Assert.IsFalse(skinned.updateWhenOffscreen);
            Assert.IsFalse(skinned.skinnedMotionVectors);

            AjaxVisualQualityProfile.Apply(root, 2);
            Assert.IsTrue(skinned.skinnedMotionVectors);
        }

        [Test]
        public void MissingVisualRootIsSafe()
        {
            Assert.DoesNotThrow(() => AjaxVisualQualityProfile.Apply(null, 2));
        }
    }
}
