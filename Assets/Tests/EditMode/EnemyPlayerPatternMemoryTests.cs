using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyPlayerPatternMemoryTests
    {
        [Test]
        public void RepeatedDirectLeftTurnsProduceABoundedPreferredDirection()
        {
            var memory = new EnemyPlayerPatternMemory();
            Vector2 position = Vector2.zero;
            Vector2 direction = Vector2.right;
            float time = 0f;
            memory.ObserveDirectPosition(new Vector3(position.x, 0f, position.y), time);

            for (int i = 0; i < 7; i++)
            {
                position += direction;
                time += 0.35f;
                memory.ObserveDirectPosition(new Vector3(position.x, 0f, position.y), time);
                float radians = 24f * Mathf.Deg2Rad;
                direction = new Vector2(
                    direction.x * Mathf.Cos(radians) - direction.y * Mathf.Sin(radians),
                    direction.x * Mathf.Sin(radians) + direction.y * Mathf.Cos(radians));
            }

            Assert.IsTrue(memory.TryGetPreferredSearchDirection(time, out Vector2 preferred, out float strength));
            Assert.Greater(preferred.y, 0f);
            Assert.Greater(strength, 0f);
            Assert.LessOrEqual(strength, 1f);
            Assert.AreEqual(1f, preferred.magnitude, 0.0001f);
        }

        [Test]
        public void MixedTurnsDoNotCreateStrongDirectionalBias()
        {
            var memory = new EnemyPlayerPatternMemory();
            Vector2 position = Vector2.zero;
            Vector2 direction = Vector2.right;
            float time = 0f;
            memory.ObserveDirectPosition(new Vector3(position.x, 0f, position.y), time);

            for (int i = 0; i < 10; i++)
            {
                position += direction;
                time += 0.35f;
                memory.ObserveDirectPosition(new Vector3(position.x, 0f, position.y), time);
                float radians = (i % 2 == 0 ? 28f : -28f) * Mathf.Deg2Rad;
                direction = new Vector2(
                    direction.x * Mathf.Cos(radians) - direction.y * Mathf.Sin(radians),
                    direction.x * Mathf.Sin(radians) + direction.y * Mathf.Cos(radians));
            }

            Assert.IsFalse(memory.TryGetPreferredSearchDirection(time, out _, out _));
        }

        [Test]
        public void ALongObservationGapBreaksTheMovementTrackWithoutErasingEvidence()
        {
            var memory = new EnemyPlayerPatternMemory();
            memory.ObserveDirectPosition(Vector3.zero, 0f);
            memory.ObserveDirectPosition(Vector3.right, 0.3f);
            memory.ObserveDirectPosition(new Vector3(1.8f, 0f, 0.6f), 0.6f);
            memory.ObserveDirectPosition(new Vector3(2.6f, 0f, 1.2f), 3f);

            Assert.IsFalse(memory.TryGetPreferredSearchDirection(3f, out _, out _));
        }

        [Test]
        public void InvalidOrOutOfOrderVisualSamplesAreIgnored()
        {
            var memory = new EnemyPlayerPatternMemory();
            Assert.IsFalse(memory.ObserveDirectPosition(
                new Vector3(float.NaN, 0f, 0f), 0f));
            Assert.IsTrue(memory.ObserveDirectPosition(Vector3.zero, 1f));
            Assert.IsFalse(memory.ObserveDirectPosition(Vector3.right, 0.5f));
        }

        [Test]
        public void ResetRemovesTheLearnedPreference()
        {
            var memory = new EnemyPlayerPatternMemory();
            Vector2 position = Vector2.zero;
            Vector2 direction = Vector2.right;
            float time = 0f;
            memory.ObserveDirectPosition(Vector3.zero, time);
            for (int i = 0; i < 7; i++)
            {
                position += direction;
                time += 0.35f;
                memory.ObserveDirectPosition(new Vector3(position.x, 0f, position.y), time);
                float radians = 24f * Mathf.Deg2Rad;
                direction = new Vector2(
                    direction.x * Mathf.Cos(radians) - direction.y * Mathf.Sin(radians),
                    direction.x * Mathf.Sin(radians) + direction.y * Mathf.Cos(radians));
            }

            memory.Reset();

            Assert.IsFalse(memory.TryGetPreferredSearchDirection(time, out _, out _));
        }
    }
}