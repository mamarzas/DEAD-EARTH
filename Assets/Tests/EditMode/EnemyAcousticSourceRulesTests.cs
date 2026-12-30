using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyAcousticSourceRulesTests
    {
        [Test]
        public void PlayerRootAndWeaponDescendantAreRecognized()
        {
            var player = new GameObject("PlayerActor");
            var weapon = new GameObject("WeaponSource");
            try
            {
                player.SetActive(false);
                player.AddComponent<ThirdPersonExplorer>();
                weapon.transform.SetParent(player.transform, false);

                Assert.IsTrue(EnemyAcousticSourceRules.IsPlayerSource(player.transform));
                Assert.IsTrue(EnemyAcousticSourceRules.IsPlayerSource(weapon.transform));
            }
            finally
            {
                Object.DestroyImmediate(weapon);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void WorldInteractableAndUnknownSourcesAreNotPlayerOwned()
        {
            var worldProp = new GameObject("WorldInteractable");
            try
            {
                Assert.IsFalse(EnemyAcousticSourceRules.IsPlayerSource(worldProp.transform));
                Assert.IsFalse(EnemyAcousticSourceRules.IsPlayerSource(null));
            }
            finally
            {
                Object.DestroyImmediate(worldProp);
            }
        }
    }
}
