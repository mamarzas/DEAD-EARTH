using NUnit.Framework;
using UnityEngine;
using DeadEarth.Survival;

namespace DeadEarth.Tests
{
    public sealed class AdaptiveLootDirectorTests
    {
        GameObject host;
        AdaptiveLootDirector director;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Adaptive loot test host");
            director = host.AddComponent<AdaptiveLootDirector>();
            director.Configure(0.35f, 0.6f);
        }

        [TearDown]
        public void TearDown()
        {
            if (host) Object.DestroyImmediate(host);
        }

        [Test]
        public void SameCacheAndMissionProduceSameManifest()
        {
            LootEntry[] first = director.Roll("test.cache.alpha", SupplyArchetype.Mixed, null, null, null);
            LootEntry[] second = director.Roll("test.cache.alpha", SupplyArchetype.Mixed, null, null, null);

            Assert.AreEqual(first.Length, second.Length);
            for (int i = 0; i < first.Length; i++)
            {
                Assert.AreEqual(first[i].itemId, second[i].itemId);
                Assert.AreEqual(first[i].quantity, second[i].quantity);
                Assert.Greater(first[i].quantity, 0);
                Assert.IsNotEmpty(first[i].itemId);
            }
        }

        [Test]
        public void SpecializedCachesOnlyRollTheirSupplyFamily()
        {
            LootEntry[] medical = director.Roll("test.cache.medical", SupplyArchetype.Medical, null, null, null);
            LootEntry[] rations = director.Roll("test.cache.rations", SupplyArchetype.Rations, null, null, null);
            LootEntry[] ammo = director.Roll("test.cache.ammo", SupplyArchetype.Ammunition, null, null, null);

            foreach (LootEntry entry in medical)
                Assert.That(entry.itemId, Is.EqualTo("field-medkit").Or.EqualTo("bandage"));
            foreach (LootEntry entry in rations)
                Assert.That(entry.itemId, Is.EqualTo("water-ration").Or.EqualTo("food-ration"));
            foreach (LootEntry entry in ammo)
                Assert.AreEqual("ammo-current", entry.itemId);
        }
    }
}
