using NUnit.Framework;
using UnityEngine;
using DeadEarth.Inventory;

namespace DeadEarth.Tests
{
    public sealed class InventoryServiceTests
    {
        GameObject host;
        InventoryService inventory;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Inventory test host");
            inventory = host.AddComponent<InventoryService>();
            inventory.RegisterDefinition("field-medkit", 3);
            inventory.RegisterDefinition("water-ration", 5);
        }

        [TearDown]
        public void TearDown()
        {
            if (host) Object.DestroyImmediate(host);
        }

        [Test]
        public void AddStacksItemsAndRemoveConsumesOnlyRequestedAmount()
        {
            Assert.IsTrue(inventory.Add("field-medkit", 4));
            Assert.AreEqual(4, inventory.Count("field-medkit"));
            Assert.AreEqual(2, inventory.Slots.Count);

            Assert.IsTrue(inventory.Remove("field-medkit", 2));
            Assert.AreEqual(2, inventory.Count("field-medkit"));
            Assert.IsFalse(inventory.Remove("field-medkit", 3));
        }

        [Test]
        public void CapacityCheckRejectsUnknownItemsAndOverflowRequests()
        {
            Assert.IsFalse(inventory.CanAdd("missing-item", 1));
            Assert.IsFalse(inventory.CanAdd("field-medkit", int.MaxValue));
            Assert.IsTrue(inventory.CanAdd("field-medkit", 4));
        }

        [Test]
        public void BatchAddIsAtomicAndRaisesOneChangeEvent()
        {
            inventory.RegisterDefinition("battery-cell", 2);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsFalse(inventory.AddBatch(
                new[] { "water-ration", "missing-item" }, new[] { 2, 1 }));
            Assert.AreEqual(0, inventory.Count("water-ration"));
            Assert.AreEqual(0, changes);

            Assert.IsTrue(inventory.AddBatch(
                new[] { "water-ration", "battery-cell", "water-ration" },
                new[] { 2, 2, 3 }));
            Assert.AreEqual(5, inventory.Count("water-ration"));
            Assert.AreEqual(2, inventory.Count("battery-cell"));
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void CaptureAndRestoreKeepRegisteredItemsOnly()
        {
            Assert.IsTrue(inventory.Add("water-ration", 4));
            inventory.Capture(out string[] ids, out int[] quantities);

            var restoredHost = new GameObject("Restored inventory test host");
            try
            {
                var restored = restoredHost.AddComponent<InventoryService>();
                restored.RegisterDefinition("water-ration", 5);
                restored.Restore(ids, quantities);

                Assert.AreEqual(4, restored.Count("water-ration"));
                Assert.AreEqual(0, restored.Count("field-medkit"));
            }
            finally
            {
                Object.DestroyImmediate(restoredHost);
            }
        }
    }
}