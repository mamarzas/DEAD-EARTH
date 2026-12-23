using NUnit.Framework;
using DeadEarth.UI;

namespace DeadEarth.Tests
{
    public sealed class InventoryIconAtlasTests
    {
        private static readonly string[] ExpectedIds =
        {
            "AmmoCrate", "FieldCase", "FuelDrum", "Sandbag", "Generator",
            "RelayTerminal", "RadioMast", "WaterJerrycan", "MedicalCase", "FieldStretcher",
            "RoadFlare", "QuarantineSign", "EvidenceLocker", "CoastalBeacon", "RadioHandset",
            "Compass", "AccessCard", "Respirator", "BatteryPack", "FieldMap"
        };

        [Test]
        public void AtlasExposesTheCanonicalTwentyEquipmentIconsInStableOrder()
        {
            CollectionAssert.AreEqual(ExpectedIds, InventoryIconAtlas.AvailableIds);
        }

        [Test]
        public void EveryAtlasEntryCreatesAReadableSprite()
        {
            foreach (string id in ExpectedIds)
                Assert.IsNotNull(InventoryIconAtlas.Load(id), "Missing inventory sprite: " + id);
        }

        [Test]
        public void GameplayItemIdsResolveToSemanticallyAppropriateIcons()
        {
            Assert.AreEqual("WaterJerrycan", InventoryIconAtlas.ResolveItemIconId("water-ration"));
            Assert.AreEqual("FieldCase", InventoryIconAtlas.ResolveItemIconId("food-ration"));
            Assert.AreEqual("MedicalCase", InventoryIconAtlas.ResolveItemIconId("field-medkit"));
            Assert.AreEqual("MedicalCase", InventoryIconAtlas.ResolveItemIconId("bandage"));
            Assert.AreEqual("BatteryPack", InventoryIconAtlas.ResolveItemIconId("energy-bar"));
            Assert.AreEqual("RoadFlare", InventoryIconAtlas.ResolveItemIconId("road-flare"));
            Assert.AreEqual("AmmoCrate", InventoryIconAtlas.ResolveItemIconId("rifle-ammo"));
            Assert.AreEqual("RadioHandset", InventoryIconAtlas.ResolveItemIconId("radio-part"));
            Assert.AreEqual("FieldCase", InventoryIconAtlas.ResolveItemIconId("unclassified-salvage"));
        }

        [Test]
        public void UnknownAtlasKeysDoNotReturnAnArbitrarySprite()
        {
            Assert.IsNull(InventoryIconAtlas.Load("not-an-authored-icon"));
            Assert.IsNull(InventoryIconAtlas.Load(null));
            Assert.AreEqual("FieldCase", InventoryIconAtlas.ResolveItemIconId(null));
        }
    }
}