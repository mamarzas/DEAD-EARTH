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

            Assert.AreEqual(1, coordinator.StoredIntelCount);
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

            Assert.LessOrEqual(coordinator.StoredIntelCount, 96);
        }


        [Test]
        public void CommanderObservationReachesSquadAndCommandPeersButNotOtherOrdinaryMembers()
        {
            EnemyCombatBrain source = CreateBrain("command-source");
            EnemyCombatBrain squadMember = CreateBrain("command-squad-member");
            EnemyCombatBrain commandPeer = CreateBrain("command-peer");
            EnemyCombatBrain ordinaryPeer = CreateBrain("ordinary-peer");

            coordinator.Register(source, "coast-alpha", "redbay-command", true, false);
            coordinator.Register(squadMember, "coast-alpha", "redbay-command", false, false);
            coordinator.Register(commandPeer, "forest-bravo", "redbay-command", true, false);
            coordinator.Register(ordinaryPeer, "forest-bravo", "redbay-command", false, false);

            coordinator.PublishObservation(source, new Vector3(2f, 0f, 3f), 0.9f, EnemyEvidenceKind.Visual);

            Assert.AreEqual(1, coordinator.PendingIntelCountFor(squadMember));
            Assert.AreEqual(1, coordinator.PendingIntelCountFor(commandPeer));
            Assert.AreEqual(0, coordinator.PendingIntelCountFor(ordinaryPeer));
        }

        [Test]
        public void OnlyACommanderCanRelayAReceivedSquadReport()
        {
            EnemyCombatBrain ordinary = CreateBrain("ordinary-relay-source");
            EnemyCombatBrain commander = CreateBrain("commander-relay-source");
            EnemyCombatBrain peer = CreateBrain("commander-peer");

            coordinator.Register(ordinary, "squad-one", "redbay-command", false, false);
            coordinator.Register(commander, "squad-two", "redbay-command", true, false);
            coordinator.Register(peer, "squad-three", "redbay-command", true, false);

            var report = new EnemyIntelReport(Vector3.one, 0.8f, 991, "origin-scout",
                Time.time, Time.time, Time.time + 5f, EnemyEvidenceKind.Visual, false);

            coordinator.PublishCommandRelay(ordinary, report);
            Assert.AreEqual(0, coordinator.PendingIntelCountFor(peer));

            coordinator.PublishCommandRelay(commander, report);
            Assert.AreEqual(1, coordinator.PendingIntelCountFor(peer));
        }

        [Test]
        public void ExistingOwnerCannotMoveItsClaimIntoAnotherOwnersReservedRadius()
        {
            var first = CreateBrain();
            var second = CreateBrain();
            coordinator.Register(first);
            coordinator.Register(second);
            Vector3 firstPosition = Vector3.zero;
            Vector3 secondPosition = new Vector3(5f, 0f, 0f);

            Assert.IsTrue(coordinator.TryReserveTacticalPosition(second, secondPosition));
            Assert.IsTrue(coordinator.TryReserveTacticalPosition(first, firstPosition));
            Assert.IsFalse(coordinator.TryReserveTacticalPosition(first, secondPosition));
            Assert.IsTrue(coordinator.OwnsTacticalPosition(first, firstPosition));
        }

        [Test]
        public void SharedTacticalReservationIsReleasedWhenCoordinatorDisables()
        {
            EnemyCombatBrain owner = CreateBrain("reservation-disable");
            coordinator.Register(owner, "reservation-squad", false);
            Vector3 position = new Vector3(3f, 0f, 7f);
            Assert.IsTrue(coordinator.TryReserveTacticalPosition(owner, position));
            Assert.IsTrue(coordinator.OwnsTacticalPosition(owner, position));
            coordinator.enabled = false;
            Assert.IsFalse(coordinator.OwnsTacticalPosition(owner, position));
        }

        [Test]
        public void UnregisterReleasesSharedTacticalReservation()
        {
            EnemyCombatBrain owner = CreateBrain("reservation-unregister");
            coordinator.Register(owner, "reservation-squad", false);
            Vector3 position = new Vector3(-4f, 0f, 2f);
            Assert.IsTrue(coordinator.TryReserveTacticalPosition(owner, position));
            coordinator.Unregister(owner);
            Assert.IsFalse(coordinator.OwnsTacticalPosition(owner, position));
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