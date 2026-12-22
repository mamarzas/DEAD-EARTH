using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using DeadEarth.Combat;

namespace DeadEarth.Tests
{
    public sealed class EnemySquadCoordinatorTests
    {
        private GameObject coordinatorObject;
        private EnemySquadCoordinator coordinator;
        private readonly List<GameObject> actors = new List<GameObject>();
        private readonly List<EnemyCombatBrain> brains = new List<EnemyCombatBrain>();

        [SetUp]
        public void SetUp()
        {
            coordinatorObject = new GameObject("Squad coordinator test host");
            coordinator = coordinatorObject.AddComponent<EnemySquadCoordinator>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < actors.Count; i++)
                if (actors[i]) Object.DestroyImmediate(actors[i]);
            actors.Clear();
            brains.Clear();
            if (coordinatorObject) Object.DestroyImmediate(coordinatorObject);
        }

        [Test]
        public void RepeatedReportsFromOneObserverAreCoalescedPerRecipient()
        {
            EnemyCombatBrain source = CreateBrain("squad.alpha");
            EnemyCombatBrain recipient = CreateBrain("squad.bravo");
            coordinator.Register(source, "redbay.alpha", false);
            coordinator.Register(recipient, "redbay.bravo", false);

            for (int i = 0; i < 40; i++)
                coordinator.PublishObservation(source, new Vector3(i, 0f, i * 0.5f), 0.9f);

            Assert.AreEqual(1, coordinator.PendingIntelCount);
        }

        [Test]
        public void SquadIntelQueueRemainsBoundedUnderGroupWidePublication()
        {
            for (int i = 0; i < 14; i++)
            {
                EnemyCombatBrain brain = CreateBrain("enemy-" + i);
                coordinator.Register(brain, "redbay.group-" + i, false);
            }

            for (int i = 0; i < brains.Count; i++)
                coordinator.PublishObservation(brains[i],
                    new Vector3(i * 0.5f, 0f, 4f), 0.7f + (i % 3) * 0.1f);

            Assert.LessOrEqual(coordinator.PendingIntelCount, 96);
        }

        private EnemyCombatBrain CreateBrain(string name)
        {
            var actor = new GameObject(name);
            actors.Add(actor);
            EnemyCombatBrain brain = actor.AddComponent<EnemyCombatBrain>();
            brains.Add(brain);
            return brain;
        }
    }
}