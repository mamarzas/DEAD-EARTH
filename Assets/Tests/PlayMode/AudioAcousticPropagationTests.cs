using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using DeadEarth.Audio;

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