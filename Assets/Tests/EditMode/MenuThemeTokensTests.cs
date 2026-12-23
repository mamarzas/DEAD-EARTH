using NUnit.Framework;
using UnityEngine;
using DeadEarth.UI;

namespace DeadEarth.Tests
{
    public sealed class MenuThemeTokensTests
    {
        [Test]
        public void PrimaryTextPaletteRemainsReadableOnFieldConsoleSurfaces()
        {
            Assert.GreaterOrEqual(
                MenuThemeTokens.ContrastRatio(MenuThemeTokens.Bone, MenuThemeTokens.Ink),
                7f);
            Assert.GreaterOrEqual(
                MenuThemeTokens.ContrastRatio(MenuThemeTokens.Bone, MenuThemeTokens.Panel),
                7f);
        }

        [Test]
        public void PaletteMatchesTheApprovedDeadEarthTokens()
        {
            Assert.AreEqual(new Color32(16, 27, 34, 255), MenuThemeTokens.Ink);
            Assert.AreEqual(new Color32(22, 36, 42, 255), MenuThemeTokens.Panel);
            Assert.AreEqual(new Color32(41, 56, 61, 255), MenuThemeTokens.Slate);
            Assert.AreEqual(new Color32(89, 99, 77, 255), MenuThemeTokens.Olive);
            Assert.AreEqual(new Color32(154, 150, 127, 255), MenuThemeTokens.Canvas);
            Assert.AreEqual(new Color32(229, 224, 210, 255), MenuThemeTokens.Bone);
            Assert.AreEqual(new Color32(216, 121, 66, 255), MenuThemeTokens.RescueOrange);
            Assert.AreEqual(new Color32(198, 91, 77, 255), MenuThemeTokens.Threat);
            Assert.AreEqual(new Color32(120, 169, 164, 255), MenuThemeTokens.Signal);
        }

        [Test]
        public void RequiredSemanticGlyphsAreAvailable()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Campaign));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Personnel));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Archive));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Evidence));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Compass));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Radio));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Medical));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Ammo));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Objective));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Interact));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Confirm));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Warning));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Save));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Resume));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MenuGlyphKind), MenuGlyphKind.Back));
        }
    }
}