using System.Collections.Generic;
using DeadEarth.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class CharacterArchetypeCatalogTests
    {
        [Test]
        public void ExpansionCatalogContainsThirtyFourUniqueCompleteDesigns()
        {
            TextAsset asset = Resources.Load<TextAsset>(CharacterArchetypeCatalog.ResourceKey);
            Assert.IsNotNull(asset, "Expansion20 resource must be included in Resources.");
            CharacterArchetypeCatalogData catalog = JsonUtility.FromJson<CharacterArchetypeCatalogData>(asset.text);
            Assert.IsNotNull(catalog);
            Assert.AreEqual(34, catalog.entries.Length);

            var ids = new HashSet<string>();
            var paths = new HashSet<string>();
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                Assert.IsTrue(ids.Add(entry.id), "Duplicate character id: " + entry.id);
                Assert.IsTrue(paths.Add(entry.prefabPath), "Duplicate prefab path: " + entry.prefabPath);
                Assert.IsNotEmpty(entry.displayNameEn);
                Assert.IsNotEmpty(entry.displayNameFa);
                Assert.IsNotEmpty(entry.narrative);
                Assert.IsNotEmpty(entry.generationPrompt);
                Assert.IsNotEmpty(entry.backstory);
                Assert.IsNotEmpty(entry.motivation);
                Assert.IsNotEmpty(entry.secret);
                Assert.IsNotEmpty(entry.characterArc);
                Assert.IsNotEmpty(entry.voiceProfile);
                Assert.IsNotEmpty(entry.combatBehavior);
                Assert.IsNotEmpty(entry.hair);
                Assert.IsNotEmpty(entry.facialHair);
                Assert.IsNotEmpty(entry.face);
                Assert.IsNotEmpty(entry.teeth);
                Assert.IsNotEmpty(entry.wardrobe);
                Assert.IsNotEmpty(entry.gear);
                Assert.IsNotEmpty(entry.silhouette);
                if (entry.faction == "BLACKTIDE" || entry.faction == "SURVIVORS")
                {
                    Assert.IsNotEmpty(entry.skinEnhancerDirective);
                    StringAssert.Contains("Skin Enhancer", entry.generationPrompt);
                }
            }
        }

        [Test]
        public void ExpansionCatalogHasExpectedFactionDistributionAndValidDefinitions()
        {
            TextAsset asset = Resources.Load<TextAsset>(CharacterArchetypeCatalog.ResourceKey);
            Assert.IsNotNull(asset);
            CharacterArchetypeCatalogData catalog = JsonUtility.FromJson<CharacterArchetypeCatalogData>(asset.text);
            Assert.IsEmpty(CharacterArchetypeCatalog.Validate(catalog));

            int blacktide = 0, survivors = 0, infected = 0;
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry.faction == "BLACKTIDE") blacktide++;
                else if (entry.faction == "SURVIVORS") survivors++;
                else if (entry.faction == "INFECTED") infected++;
            }
            Assert.AreEqual(20, blacktide);
            Assert.AreEqual(7, survivors);
            Assert.AreEqual(7, infected);
        }

        [Test]
        public void CatalogRejectsDuplicateIdsAndPrefabPaths()
        {
            var entry = new CharacterArchetypeDefinition
            {
                id = "test-a", displayNameEn = "A", displayNameFa = "آ",
                faction = "BLACKTIDE", alignment = "hostile", role = "Scout",
                baseModelKey = "Scout", prefabPath = "Assets/_Project/Art/Characters/Expansion20/test/test.prefab",
                hair = "hair", facialHair = "none", face = "face", teeth = "teeth",
                wardrobe = "wardrobe", gear = "gear", silhouette = "silhouette",
                narrative = "story", assetState = "pending", generationPrompt = "complete prompt with Skin Enhancer",
                skinEnhancerDirective = "preserve pores"
            };
            var catalog = new CharacterArchetypeCatalogData
            {
                entries = new[] { entry, entry }
            };
            List<string> errors = CharacterArchetypeCatalog.Validate(catalog);
            Assert.IsTrue(errors.Exists(x => x.Contains("duplicate character id")));
            Assert.IsTrue(errors.Exists(x => x.Contains("Duplicate prefab path")));
        }
    }
}