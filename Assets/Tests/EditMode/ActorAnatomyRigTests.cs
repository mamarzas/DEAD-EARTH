using NUnit.Framework;
using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class ActorAnatomyRigTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root)
                Object.DestroyImmediate(root);
        }

        [Test]
        public void GenericHumanoidNamesResolveCoreBonesAndFingerJoints()
        {
            root = new GameObject("TestActor");
            Add("Pelvis");
            Add("Spine", "Pelvis");
            Add("Chest", "Spine");
            Add("Neck", "Chest");
            Add("Head", "Neck");
            Add("LeftEye", "Head");
            Add("RightEye", "Head");

            Add("LeftUpperArm", "Chest");
            Add("LeftForeArm", "LeftUpperArm");
            Add("LeftHand", "LeftForeArm");
            Add("RightUpperArm", "Chest");
            Add("RightForeArm", "RightUpperArm");
            Add("RightHand", "RightForeArm");

            Add("LeftUpLeg", "Pelvis");
            Add("LeftLeg", "LeftUpLeg");
            Add("LeftFoot", "LeftLeg");
            Add("RightUpLeg", "Pelvis");
            Add("RightLeg", "RightUpLeg");
            Add("RightFoot", "RightLeg");
            Add("LeftIndexProximal", "LeftHand");
            Add("RightThumbDistal", "RightHand");
            Add("mixamorig:LeftHandIndex1", "LeftHand");
            Add("mixamorig:RightHandThumb3", "RightHand");

            ActorAnatomyRig rig = ActorAnatomyRig.Build(root.transform);

            Assert.AreEqual(ActorSpecies.Human, rig.Species);
            Assert.IsNotNull(rig.Get(ActorBone.Head));
            Assert.IsNotNull(rig.Get(ActorBone.LeftEye));
            Assert.IsNotNull(rig.Get(ActorBone.RightEye));
            Assert.IsNotNull(rig.Get(ActorBone.LeftLowerArm));
            Assert.IsNotNull(rig.Get(ActorBone.RightFoot));
            Assert.AreEqual(1f, rig.Completeness, 0.0001f);
            Assert.AreEqual(4, rig.FingerBones.Count);
        }

        [Test]
        public void QuadrupedFrontAndHindLegsResolveAsAnimalRig()
        {
            root = new GameObject("Wolf_Model");
            Add("Pelvis");
            Add("Spine", "Pelvis");
            Add("Chest", "Spine");
            Add("Neck", "Chest");
            Add("Head", "Neck");

            Add("FrontLeftUpperLeg", "Chest");
            Add("FrontLeftLowerLeg", "FrontLeftUpperLeg");
            Add("FrontLeftFoot", "FrontLeftLowerLeg");
            Add("FrontRightUpperLeg", "Chest");
            Add("FrontRightLowerLeg", "FrontRightUpperLeg");
            Add("FrontRightFoot", "FrontRightLowerLeg");
            Add("HindLeftUpperLeg", "Pelvis");
            Add("HindLeftLowerLeg", "HindLeftUpperLeg");
            Add("HindLeftFoot", "HindLeftLowerLeg");
            Add("HindRightUpperLeg", "Pelvis");
            Add("HindRightLowerLeg", "HindRightUpperLeg");
            Add("HindRightFoot", "HindRightLowerLeg");
            Add("TailBase", "Pelvis");
            Add("TailMid", "TailBase");
            Add("TailTip", "TailMid");
            Add("Muzzle", "Head");

            ActorAnatomyRig rig = ActorAnatomyRig.Build(root.transform);

            Assert.AreEqual(ActorSpecies.Quadruped, rig.Species);
            Assert.IsNotNull(rig.Get(ActorBone.FrontLeftThigh));
            Assert.IsNotNull(rig.Get(ActorBone.HindRightFoot));
            Assert.IsNotNull(rig.Get(ActorBone.TailTip));
            Assert.AreEqual(1f, rig.Completeness, 0.0001f);
        }

        [Test]
        public void ExplicitSpeciesOverrideWinsOverNameHeuristic()
        {
            root = new GameObject("Ajax");
            Add("Pelvis");
            Add("Head");

            ActorAnatomyRig rig = ActorAnatomyRig.Build(
                root.transform, null, ActorSpecies.Infected, "Ajax");

            Assert.AreEqual(ActorSpecies.Infected, rig.Species);
        }

        [Test]
        public void MissingRootReturnsAnEmptySafeRig()
        {
            ActorAnatomyRig rig = ActorAnatomyRig.Build(null);

            Assert.AreEqual(ActorSpecies.Unknown, rig.Species);
            Assert.AreEqual(0, rig.MappedBoneCount);
            Assert.AreEqual(0f, rig.Completeness);
        }


        [Test]
        public void TemporaryNarrativeActionOverridesBasePoseAndCanBeCleared()
        {
            root = new GameObject("EmbodimentActor");
            ActorEmbodiment body = root.AddComponent<ActorEmbodiment>();

            body.SetAction(ActorAction.Walk);
            body.SetNarrativeTone(0.9f, 0.2f);
            Assert.AreEqual(ActorAction.Walk, body.CurrentAction,
                "Persistent narrative tone must not replace the locomotion action.");
            body.TriggerAction(ActorAction.Listen, 10f);
            Assert.AreEqual(ActorAction.Listen, body.CurrentAction);

            body.ClearActionOverride();
            Assert.AreEqual(ActorAction.Walk, body.CurrentAction);
        }

        [Test]
        public void TemporaryInteractionCueCanFocusTheActorOnItsWorldTarget()
        {
            root = new GameObject("EmbodimentActor");
            GameObject target = new GameObject("EvidenceTarget");
            target.transform.SetParent(root.transform, false);
            ActorEmbodiment body = root.AddComponent<ActorEmbodiment>();

            body.TriggerAction(ActorAction.Inspect, 1.2f, target.transform);

            Assert.AreSame(target.transform, body.CurrentFocusTarget);
            body.ClearActionOverride();
            Assert.IsNull(body.CurrentFocusTarget);
        }

        [Test]
        public void WorldPickupAndEchoTraceExposeDifferentEmbodiedCues()
        {
            root = new GameObject("InteractionCues");
            WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
            EchoTraceInteractable trace = root.AddComponent<EchoTraceInteractable>();

            Assert.AreEqual(ActorAction.Pickup, pickup.EmbodiedAction);
            Assert.AreEqual(ActorAction.Inspect, trace.EmbodiedAction);
            Assert.IsFalse(pickup.EmbodiedCueValid);
            Assert.IsFalse(trace.EmbodiedCueValid);
            Assert.AreSame(root.transform, pickup.EmbodiedFocusTarget);
            Assert.AreSame(root.transform, trace.EmbodiedFocusTarget);
            Assert.Greater(pickup.EmbodiedDuration, 0f);
            Assert.Greater(trace.EmbodiedDuration, pickup.EmbodiedDuration);
        }

        [Test]
        public void AjaxGenericFallbackUsesVerifiedSpine02ToSpine01SemanticOrder()
        {
            root = new GameObject("AjaxRigged");
            Add("Hips");
            Add("Spine02", "Hips");
            Add("Spine01", "Spine02");
            Add("Spine", "Spine01");
            Add("neck", "Spine");
            Add("Head", "neck");

            ActorAnatomyRig rig = ActorAnatomyRig.Build(
                root.transform, null, ActorSpecies.Human, "AjaxRigged");

            Assert.AreEqual("Spine02", rig.Get(ActorBone.Spine).name);
            Assert.AreEqual("Spine01", rig.Get(ActorBone.Chest).name);
        }

        private Transform Add(string name, string parentName = null)
        {
            var node = new GameObject(name);
            Transform parent = root.transform;
            if (!string.IsNullOrEmpty(parentName))
            {
                Transform[] all = root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == parentName)
                    {
                        parent = all[i];
                        break;
                    }
                }
            }

            node.transform.SetParent(parent, false);
            return node.transform;
        }
    }
}