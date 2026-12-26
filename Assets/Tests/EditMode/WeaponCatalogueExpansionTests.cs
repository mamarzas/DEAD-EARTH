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
    }
}
