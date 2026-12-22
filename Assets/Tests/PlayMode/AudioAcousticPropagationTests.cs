using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using DeadEarth.Audio;
using DeadEarth.World;

namespace DeadEarth.Tests
{
    public sealed class AudioAcousticPropagationTests
    {
        private const int OcclusionTestLayer = 31;
        private static readonly int OcclusionTestMask = 1 << OcclusionTestLayer;
        private readonly List<GameObject> created = new List<GameObject>();

        private GameObject Create(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            created.Add(go);
            return go;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            for (int i = 0; i < created.Count; i++)
                if (created[i]) Object.Destroy(created[i]);
            created.Clear();
            yield return null;
        }


        [TestCase("sand", 1, "Dune1")]
        [TestCase("grass", 4, "Brush4")]
        [TestCase("forest_soil", 2, "Brush2")]
        [TestCase("leaves_wet", 3, "Brush3")]
        [TestCase("stone", 1, "Shale1")]
        [TestCase("concrete", 4, "Shale4")]
        [TestCase("wood", 2, "Plank2")]
        [TestCase("shallow_water", 3, "Wash3")]
        [TestCase("metal", 2, "Shale2")]
        public void LegacyFootstepFallbackSelectsTheCorrectMaterialBank(
            string surface, int variation, string expectedAsset)
        {
            Assert.AreEqual(expectedAsset,
                DeadEarthAudioDirector.ResolveLegacyFootstepClipName(surface, variation));
        }

        [Test]
        public void LegacyFootstepFallbackClampsVariationToAvailableTakes()
        {
            Assert.AreEqual("Dune1",
                DeadEarthAudioDirector.ResolveLegacyFootstepClipName("sand", 0));
            Assert.AreEqual("Wash4",
                DeadEarthAudioDirector.ResolveLegacyFootstepClipName("water", 99));
        }


        [Test]
        public void DialogueMetadataSeparatesRadioCommsFromLocalVoices()
        {
            TextAsset comms = Resources.Load<TextAsset>("Comms");
            Assert.IsNotNull(comms, "The canonical Comms resource must be present.");
            RadioBook book = JsonUtility.FromJson<RadioBook>(comms.text);

            Assert.IsTrue(book.Get("dlg.open.01").radio,
                "Cypher's remote insertion order should use the radio band-pass.");
            Assert.IsFalse(book.Get("dlg.eldraski.01").radio,
                "Eldraski's face-to-face explanation must not sound like a radio transmission.");
            Assert.IsFalse(book.Get("dlg.crow.01").radio,
                "Crow's local confrontation must use clean dialogue playback.");
            Assert.IsTrue(book.Get("dlg.trace.01").radio,
                "The recovered field recording should retain its filtered transmission character.");
        }

        [Test]
        public void OpenPathHasFullTransmissionAndNoOcclusion()
        {
            AudioAcousticSample sample = AudioAcousticPropagation.Evaluate(
                Vector3.zero,
                new Vector3(0f, 0f, 12f),
                null,
                null,
                OcclusionTestMask);

            Assert.That(sample.Transmission, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(sample.LowPassHz, Is.EqualTo(20000f).Within(0.1f));
            Assert.AreEqual(0, sample.OccludedRays);
        }

        [Test]
        public void AuthoredConcreteSurfaceStronglyBlocksAllAcousticPaths()
        {
            GameObject wall = Create("ConcreteWall", new Vector3(0f, 0f, 6f));
            wall.layer = OcclusionTestLayer;
            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.size = new Vector3(5f, 4f, 0.6f);
            wall.AddComponent<AudioAcousticSurface>().Configure(0.075f, 850f);
            Physics.SyncTransforms();

            AudioAcousticSample sample = AudioAcousticPropagation.Evaluate(
                Vector3.zero,
                new Vector3(0f, 0f, 12f),
                null,
                null,
                Physics.DefaultRaycastLayers);

            Assert.AreEqual(3, sample.OccludedRays);
            Assert.That(sample.Transmission, Is.EqualTo(0.075f).Within(0.002f));
            Assert.That(sample.LowPassHz, Is.EqualTo(850f).Within(1f));
        }

        [Test]
        public void PartiallyTransmittingSurfaceKeepsAFilteredResidual()
        {
            GameObject window = Create("WindowGlass", new Vector3(0f, 0f, 6f));
            window.layer = OcclusionTestLayer;
            BoxCollider collider = window.AddComponent<BoxCollider>();
            collider.size = new Vector3(5f, 4f, 0.2f);
            window.AddComponent<AudioAcousticSurface>().Configure(0.38f, 2850f);
            Physics.SyncTransforms();

            AudioAcousticSample sample = AudioAcousticPropagation.Evaluate(
                Vector3.zero,
                new Vector3(0f, 0f, 12f),
                null,
                null,
                Physics.DefaultRaycastLayers);

            Assert.AreEqual(3, sample.OccludedRays);
            Assert.That(sample.Transmission, Is.InRange(0.37f, 0.39f));
            Assert.That(sample.LowPassHz, Is.EqualTo(2850f).Within(1f));
        }

        [UnityTest]
        public IEnumerator CharacterAttachedLoopFollowsActorInWorldSpace()
        {
            GameObject actor = Create("Moving_Audio_Emitter", Vector3.zero);
            CharacterAudioEmitter emitter = CharacterAudioEmitter.Ensure(actor);
            AudioClip clip = AudioClip.Create("attached_loop_test", 44100, 1, 44100, true);

            AudioSource loop = emitter.PlayClip(
                clip,
                AudioBusId.PLAYER_FOLEY,
                AudioSoundProfile.Generic,
                0.5f,
                0.2f,
                30f,
                1f,
                true);
            AudioSource oneShot = emitter.PlayClip(
                clip,
                AudioBusId.PLAYER_FOLEY,
                AudioSoundProfile.Generic,
                0.5f,
                0.2f,
                30f,
                1f,
                false);

            Assert.IsNotNull(loop, "The shared audio director should accept an attached loop.");
            Assert.IsNotNull(oneShot, "The shared audio director should accept an attached one-shot.");
            Vector3 originalMouthPosition = new Vector3(0f, 1.05f, 0f);
            actor.transform.SetPositionAndRotation(
                new Vector3(7f, 0f, -3f),
                Quaternion.Euler(0f, 90f, 0f));

            yield return null;

            Vector3 expectedLoopPosition = actor.transform.TransformPoint(originalMouthPosition);
            Assert.That(Vector3.Distance(loop.transform.position, expectedLoopPosition), Is.LessThan(0.001f),
                "A looping 3D voice must follow its owner while preserving its local attachment offset.");
            Assert.That(Vector3.Distance(oneShot.transform.position, originalMouthPosition), Is.LessThan(0.001f),
                "A one-shot 3D voice must stay at the world position where it was emitted.");

            emitter.StopRouted(loop, clip);
            emitter.StopRouted(oneShot, clip);
            Object.Destroy(clip);
        }

        [Test]
        public void EveryActorCanObtainTheSameGenericSpatialEmitter()
        {
            GameObject actorA = Create("Actor_A", Vector3.zero);
            GameObject actorB = Create("Actor_B", Vector3.right);

            CharacterAudioEmitter first = CharacterAudioEmitter.Ensure(actorA);
            CharacterAudioEmitter second = CharacterAudioEmitter.Ensure(actorB);

            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreSame(first, actorA.GetComponent<CharacterAudioEmitter>());
            Assert.AreSame(second, actorB.GetComponent<CharacterAudioEmitter>());
            Assert.AreNotSame(first, second);
        }
    }
}