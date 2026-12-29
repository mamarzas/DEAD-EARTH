using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using DeadEarth.Audio;
using DeadEarth.Combat;

namespace DeadEarth.Tests.EditMode
{
    public sealed class WeaponMechanicsIntegrationTests
    {
        private const BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string[] WeaponIds =
        {
            "K9", "AR4", "SentinelAR", "ViperSMG", "Breach12", "Longwatch"
        };

        [TestCase("K9", true, true, false, 5)]
        [TestCase("AR4", true, true, true, 5)]
        [TestCase("SentinelAR", true, true, false, 5)]
        [TestCase("ViperSMG", true, true, true, 5)]
        [TestCase("Breach12", false, true, false, 2)]
        [TestCase("Longwatch", true, true, false, 5)]
        public void ImportedWeaponPrefabBindsOnlyItsRealMechanicalNodes(
            string weaponId,
            bool expectMagazine,
            bool expectBolt,
            bool expectChargingHandle,
            int expectedCueCount)
        {
            GameObject prefab = Resources.Load<GameObject>(
                "Models/Imported/Weapons/" + weaponId);
            Assert.IsNotNull(prefab,
                weaponId + " runtime GLB must be imported under Resources.");

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                WeaponMechanicsAudioRuntime runtime =
                    instance.AddComponent<WeaponMechanicsAudioRuntime>();
                runtime.Configure(instance.transform, weaponId);

                Assert.AreEqual(weaponId, runtime.BoundWeaponId);
                Assert.AreEqual(expectMagazine, runtime.HasMagazineMotion,
                    weaponId + " magazine node presence/bind result.");
                Assert.AreEqual(expectBolt, runtime.HasBoltMotion,
                    weaponId + " bolt/slide node presence/bind result.");
                Assert.AreEqual(expectChargingHandle, runtime.HasChargingHandleMotion,
                    weaponId + " charging-handle node presence/bind result.");
                Assert.AreEqual(expectedCueCount, runtime.CueCount,
                    weaponId + " must only create cues for existing mechanical nodes.");
                Assert.IsTrue(runtime.HasDedicatedAudio);
                Assert.IsTrue(runtime.HasFireCueAudio,
                    weaponId + " firing Foley must be cached before the first trigger pull.");
                Assert.AreEqual(expectMagazine && expectBolt && expectedCueCount == 5,
                    runtime.HasCompleteReloadSequence,
                    weaponId + " complete-sequence decision must require every magazine and bolt cue.");

                if (expectMagazine)
                    Assert.That(runtime.MagazineTravelMeters, Is.InRange(0.018f, 0.052f));
                else
                    Assert.AreEqual(0f, runtime.MagazineTravelMeters);

                Assert.That(runtime.BoltTravelMeters, Is.InRange(0.008f, 0.031f));

                if (expectChargingHandle)
                {
                    Assert.IsTrue(runtime.HasChargingHandleMotion);
                    if (runtime.ChargingHandleFollowsBolt)
                        Assert.That(runtime.ChargingHandleTravelMeters,
                            Is.EqualTo(runtime.BoltTravelMeters).Within(0.00001f));
                    else
                        Assert.That(runtime.ChargingHandleTravelMeters, Is.InRange(0.006f, 0.022f));
                }
                else
                {
                    Assert.IsFalse(runtime.HasChargingHandleMotion);
                    Assert.AreEqual(0f, runtime.ChargingHandleTravelMeters);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [TestCase("K9", true)]
        [TestCase("AR4", true)]
        [TestCase("SentinelAR", true)]
        [TestCase("ViperSMG", true)]
        [TestCase("Breach12", false)]
        [TestCase("Longwatch", true)]
        public void MagazineAndBoltTransformsMoveAndReturnToAuthoredRest(
            string weaponId, bool expectMagazine)
        {
            GameObject prefab = Resources.Load<GameObject>(
                "Models/Imported/Weapons/" + weaponId);
            Assert.IsNotNull(prefab);
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                WeaponMechanicsAudioRuntime runtime =
                    instance.AddComponent<WeaponMechanicsAudioRuntime>();
                runtime.Configure(instance.transform, weaponId);

                Transform mag = FindNode(instance.transform, "magazine");
                Transform bolt = FindNode(instance.transform, "bolt", "boltcarrier", "slide");
                Transform handle = FindNode(instance.transform, "charginghandle", "charginghandlelever");

                Vector3 magRest = mag ? mag.localPosition : Vector3.zero;
                Vector3 boltRest = bolt ? bolt.localPosition : Vector3.zero;
                Vector3 handleRest = handle ? handle.localPosition : Vector3.zero;
                Vector3 magRestWorld = mag ? mag.position : Vector3.zero;
                Vector3 boltRestWorld = bolt ? bolt.position : Vector3.zero;
                Vector3 handleRestWorld = handle ? handle.position : Vector3.zero;

                InvokePose(runtime, 0.40f);
                if (expectMagazine)
                    Assert.Greater(Vector3.Distance(mag.position, magRestWorld), 0.017f,
                        weaponId + " magazine must translate during the eject/clear phase.");
                else
                    Assert.IsNull(mag);
                if (bolt)
                    Assert.That(Vector3.Distance(bolt.position, boltRestWorld), Is.LessThan(0.00001f));

                InvokePose(runtime, 0.855f);
                Assert.Greater(Vector3.Distance(bolt.position, boltRestWorld), 0.007f,
                    weaponId + " bolt/slide must translate during the rearward phase.");
                if (handle)
                    Assert.Greater(Vector3.Distance(handle.position, handleRestWorld), 0.005f,
                        weaponId + " charging handle must follow the bolt travel.");

                InvokePose(runtime, 0.95f);
                if (mag) Assert.That(Vector3.Distance(mag.position, magRestWorld), Is.LessThan(0.00001f));
                if (bolt) Assert.That(Vector3.Distance(bolt.position, boltRestWorld), Is.LessThan(0.00001f));
                if (handle) Assert.That(Vector3.Distance(handle.position, handleRestWorld), Is.LessThan(0.00001f));

                InvokePose(runtime, 0.855f);
                runtime.CancelAndReset();
                if (mag) Assert.That(Vector3.Distance(mag.localPosition, magRest), Is.LessThan(0.00001f));
                if (bolt) Assert.That(Vector3.Distance(bolt.localPosition, boltRest), Is.LessThan(0.00001f));
                if (handle) Assert.That(Vector3.Distance(handle.localPosition, handleRest), Is.LessThan(0.00001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void EveryWeaponAndCueProducesFiniteBoundedSampleRateAwareAudio()
        {
            foreach (string weaponId in WeaponIds)
            {
                foreach (WeaponMechanicCue cue in Enum.GetValues(typeof(WeaponMechanicCue)))
                {
                    AudioClip clip = WeaponMechanicsAudioBank.GetClip(weaponId, cue);
                    Assert.IsNotNull(clip, weaponId + " / " + cue + " procedural cue.");
                    Assert.AreEqual(1, clip.channels);
                    Assert.That(clip.frequency, Is.InRange(22050, 96000));
                    Assert.That(clip.length, Is.InRange(0.04f, 0.16f));

                    float[] samples = new float[clip.samples];
                    Assert.IsTrue(clip.GetData(samples, 0),
                        weaponId + " / " + cue + " sample data must be readable.");

                    float peak = 0f;
                    float absoluteSum = 0f;
                    for (int i = 0; i < samples.Length; i++)
                    {
                        Assert.IsFalse(float.IsNaN(samples[i]) || float.IsInfinity(samples[i]),
                            weaponId + " / " + cue + " contains a non-finite sample.");
                        peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                        absoluteSum += Mathf.Abs(samples[i]);
                    }

                    Assert.That(peak, Is.InRange(0.60f, 0.7001f));
                    Assert.Greater(absoluteSum, 0.1f);
                }
            }
        }

        [TestCase("K9")]
        [TestCase("AR4")]
        [TestCase("SentinelAR")]
        [TestCase("ViperSMG")]
        [TestCase("Breach12")]
        [TestCase("Longwatch")]
        public void ShotImpulseCyclesTheRealBoltAndReturnsToAuthoredRest(string weaponId)
        {
            GameObject prefab = Resources.Load<GameObject>(
                "Models/Imported/Weapons/" + weaponId);
            Assert.IsNotNull(prefab);
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                WeaponMechanicsAudioRuntime runtime =
                    instance.AddComponent<WeaponMechanicsAudioRuntime>();
                runtime.Configure(instance.transform, weaponId);
                Assert.IsTrue(runtime.HasBoltMotion, weaponId + " must expose a real bolt/slide node.");

                Transform bolt = FindNode(instance.transform, "bolt", "boltcarrier", "slide");
                Assert.IsNotNull(bolt);
                Vector3 authoredRestWorld = bolt.position;

                runtime.TriggerShotMotionImpulse();
                float peak = 0f;
                for (int i = 0; i < 120; i++)
                {
                    runtime.UpdateMechanicsMotion(1f / 120f);
                    peak = Mathf.Max(peak, runtime.FireBoltOffset);
                    Assert.That(runtime.FireBoltOffset, Is.InRange(0f, 1f));
                }

                Assert.That(peak, Is.InRange(0.45f, 0.95f),
                    weaponId + " firing impulse must produce a visible bounded bolt stroke.");
                Assert.That(Vector3.Distance(bolt.position, authoredRestWorld), Is.LessThan(0.0001f),
                    weaponId + " bolt must return to its authored rest pose.");
                Assert.That(runtime.FireBoltOffset, Is.LessThan(0.005f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void AutomaticFireImpulsesRemainBoundedAndSettleAfterTheBurst()
        {
            GameObject prefab = Resources.Load<GameObject>("Models/Imported/Weapons/AR4");
            Assert.IsNotNull(prefab);
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                WeaponMechanicsAudioRuntime runtime =
                    instance.AddComponent<WeaponMechanicsAudioRuntime>();
                runtime.Configure(instance.transform, "AR4");

                float maximum = 0f;
                for (int frame = 0; frame < 360; frame++)
                {
                    if (frame % 6 == 0)
                        runtime.TriggerShotMotionImpulse();
                    runtime.UpdateMechanicsMotion(1f / 120f);
                    maximum = Mathf.Max(maximum, runtime.FireBoltOffset);
                    Assert.That(runtime.FireBoltOffset, Is.InRange(0f, 1f));
                }

                Assert.That(maximum, Is.InRange(0.45f, 1f));
                for (int frame = 0; frame < 120; frame++)
                    runtime.UpdateMechanicsMotion(1f / 120f);
                Assert.That(runtime.FireBoltOffset, Is.LessThan(0.005f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void WeaponAndCueIdentityProducesDistinctDeterministicWaveforms()
        {
            AudioClip ar4BoltRear = WeaponMechanicsAudioBank.GetClip(
                "AR4", WeaponMechanicCue.BoltRear);
            AudioClip k9BoltRear = WeaponMechanicsAudioBank.GetClip(
                "K9", WeaponMechanicCue.BoltRear);
            AudioClip ar4BoltReturn = WeaponMechanicsAudioBank.GetClip(
                "AR4", WeaponMechanicCue.BoltReturn);

            Assert.IsNotNull(ar4BoltRear);
            Assert.IsNotNull(k9BoltRear);
            Assert.IsNotNull(ar4BoltReturn);

            Assert.AreNotSame(ar4BoltRear, k9BoltRear);
            Assert.AreNotSame(ar4BoltRear, ar4BoltReturn);
            Assert.AreEqual(ar4BoltRear,
                WeaponMechanicsAudioBank.GetClip("AR4", WeaponMechanicCue.BoltRear),
                "Repeated requests must resolve to the cached deterministic clip.");
        }

        [Test]
        public void DspSchedulingLeadIsFiniteAndAtLeastTenMilliseconds()
        {
            double lead = NaisTemporalAudioScheduler.MinimumLeadSeconds;
            Assert.IsFalse(double.IsNaN(lead) || double.IsInfinity(lead));
            Assert.GreaterOrEqual(lead, 0.01d);

            double now = AudioSettings.dspTime;
            double target = NaisTemporalAudioScheduler.SafeDspTime(now);
            Assert.GreaterOrEqual(target - now, lead - 0.002d);
        }

        private static void InvokePose(WeaponMechanicsAudioRuntime runtime, float phase)
        {
            MethodInfo method = typeof(WeaponMechanicsAudioRuntime).GetMethod(
                "ApplyPhase", PrivateInstance);
            Assert.IsNotNull(method, "Runtime pose function is part of the testable mechanical contract.");
            method.Invoke(runtime, new object[] { phase });
        }

        private static Transform FindNode(Transform root, params string[] aliases)
        {
            Transform[] nodes = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                string name = Normalize(nodes[i].name);
                for (int j = 0; j < aliases.Length; j++)
                    if (name == Normalize(aliases[j])) return nodes[i];
            }
            return null;
        }

        private static string Normalize(string value)
        {
            char[] chars = new char[value.Length];
            int count = 0;
            for (int i = 0; i < value.Length; i++)
                if (char.IsLetterOrDigit(value[i]))
                    chars[count++] = char.ToLowerInvariant(value[i]);
            return new string(chars, 0, count);
        }
    }
}
