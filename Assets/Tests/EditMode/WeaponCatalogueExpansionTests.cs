using NUnit.Framework;
using UnityEngine;
using DeadEarth.Combat;
using DeadEarth.Progression;

namespace DeadEarth.Tests
{
    public sealed class WeaponCatalogueExpansionTests
    {
        [TestCase("ViperSMG", "02-03")]
        [TestCase("Breach12", "03-01")]
        [TestCase("SentinelAR", "03-02")]
        [TestCase("Longwatch", "04-01")]
        public void AddedPrimaryWeaponsAreDiscoverableAndMissionGated(string id, string missionId)
        {
            WeaponDefinition weapon = WeaponProgression.Find(id);
            Assert.IsNotNull(weapon, "Weapon must be included in Resources/Weapons.");
            Assert.AreEqual(WeaponSlot.Primary, weapon.Slot);
            Assert.AreEqual(missionId, weapon.UnlockAfterMissionId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(weapon.VisualModelName));
            GameObject visual = Resources.Load<GameObject>(
                "Models/Imported/Weapons/" + weapon.VisualModelName);
            Assert.IsNotNull(visual,
                id + " must resolve its imported weapon visual through the runtime Resources path.");
            Assert.Greater(weapon.MagazineSize, 0);
            Assert.Greater(weapon.Range, 0f);
            Assert.Greater(weapon.Damage, 0f);
        }

        [TestCase("K9", "slide")]
        [TestCase("AR4", "bolt")]
        [TestCase("SentinelAR", "bolt")]
        [TestCase("ViperSMG", "charging_handle")]
        [TestCase("Breach12", "bolt")]
        [TestCase("Longwatch", "bolt")]
        public void ProductionWeaponVisualsResolveWithMuzzleAndMechanicalParts(string id, string movingPart)
        {
            WeaponDefinition definition = Resources.Load<WeaponDefinition>("Weapons/" + id);
            Assert.IsNotNull(definition, "WeaponDefinition must retain its stable Resources ID.");
            Assert.AreEqual(id, definition.Id, "Gameplay identity must remain unchanged.");
            Assert.AreEqual(id, definition.VisualModelName, "Visual mapping must use the stable weapon ID.");

            GameObject visual = Resources.Load<GameObject>("Models/Imported/Weapons/" + definition.VisualModelName);
            Assert.IsNotNull(visual, id + " must resolve its imported 2K runtime GLB.");
            bool hasMuzzle = false;
            bool hasMovingPart = false;
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Muzzle") hasMuzzle = true;
                if (child.name == movingPart) hasMovingPart = true;
            }
            Assert.IsTrue(hasMuzzle, id + " must expose a geometry-derived Muzzle transform.");
            Assert.IsTrue(hasMovingPart, id + " must preserve its separate mechanical part node: " + movingPart);
        }

        [TestCase("CombatKnife")]
        [TestCase("FragGrenade")]
        [TestCase("SmokeGrenade")]
        [TestCase("FlashGrenade")]
        public void CombatItemVisualsResolveThroughFieldModelLibrary(string itemId)
        {
            GameObject visual = Resources.Load<GameObject>("Models/Imported/CombatItems/" + itemId);
            Assert.IsNotNull(visual, itemId + " must resolve through its dedicated Resources path.");

            using (var models = new DeadEarth.World.FieldModels())
            {
                GameObject instance = models.Spawn(itemId);
                Assert.IsNotNull(instance, itemId + " must resolve through FieldModels.Spawn.");
                Assert.Greater(instance.GetComponentsInChildren<Transform>(true).Length, 1);
                models.Despawn(instance);
            }
        }

    }
}
