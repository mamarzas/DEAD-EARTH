using NUnit.Framework;
using UnityEngine;
using DeadEarth.World;

namespace DeadEarth.Tests
{
    public sealed class RedBayEnvironmentalPolicyTests
    {
        [Test]
        public void CoastAndForestPreferDifferentAtmospherePatterns()
        {
            float coastMist = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.SeaMist, RedBayEnvironmentalZone.Coast,
                .28f, .1f, .42f, RedBayWeatherPattern.CoastalOvercast, 481516);
            float coastDrizzle = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.ForestDrizzle, RedBayEnvironmentalZone.Coast,
                .28f, .1f, .42f, RedBayWeatherPattern.CoastalOvercast, 481516);
            float forestDrizzle = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.ForestDrizzle, RedBayEnvironmentalZone.Forest,
                .58f, .35f, .62f, RedBayWeatherPattern.SeaMist, 481516);
            float forestMist = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.SeaMist, RedBayEnvironmentalZone.Forest,
                .58f, .35f, .62f, RedBayWeatherPattern.SeaMist, 481516);

            Assert.Greater(coastMist, coastDrizzle);
            Assert.Greater(forestDrizzle, forestMist);
        }

        [Test]
        public void UtilitySelectionIsDeterministicForIdenticalInputs()
        {
            RedBayWeatherPattern first = RedBayEnvironmentalPolicy.SelectBest(
                RedBayEnvironmentalZone.River, .63f, .72f, .88f,
                RedBayWeatherPattern.CoastalOvercast, 12345);
            RedBayWeatherPattern second = RedBayEnvironmentalPolicy.SelectBest(
                RedBayEnvironmentalZone.River, .63f, .72f, .88f,
                RedBayWeatherPattern.CoastalOvercast, 12345);

            Assert.AreEqual(first, second);
            Assert.That((int)first, Is.InRange(0, 4));
        }

        [Test]
        public void InvalidInputsAreSanitizedBeforeTheyEnterTheUtilityModel()
        {
            Assert.AreEqual(0f, RedBayEnvironmentalPolicy.Sanitize01(float.NaN));
            Assert.AreEqual(0f, RedBayEnvironmentalPolicy.Sanitize01(float.PositiveInfinity));
            Assert.AreEqual(0f, RedBayEnvironmentalPolicy.Sanitize01(float.NegativeInfinity));
            Assert.AreEqual(0f, RedBayEnvironmentalPolicy.Sanitize01(-10f));
            Assert.AreEqual(1f, RedBayEnvironmentalPolicy.Sanitize01(10f));

            float score = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.ForestDrizzle,
                RedBayEnvironmentalZone.Forest,
                float.NaN,
                float.PositiveInfinity,
                float.NegativeInfinity,
                RedBayWeatherPattern.SeaMist,
                77);
            Assert.IsFalse(float.IsNaN(score));
            Assert.IsFalse(float.IsInfinity(score));
        }

        [Test]
        public void NarrativePressureCanRaiseStormProfilesWithoutCreatingRandomness()
        {
            float quiet = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.ForestDrizzle, RedBayEnvironmentalZone.Forest,
                .54f, .05f, .4f, RedBayWeatherPattern.SeaMist, 812);
            float pressured = RedBayEnvironmentalPolicy.EvaluateUtility(
                RedBayWeatherPattern.ForestDrizzle, RedBayEnvironmentalZone.Forest,
                .54f, .85f, .4f, RedBayWeatherPattern.SeaMist, 812);

            Assert.Greater(pressured, quiet);
        }

        [Test]
        public void FogAndRainReduceSightRangeWithoutMakingEnemiesBlind()
        {
            float clear = RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                .0025f, 0f, RedBayEnvironmentalZone.Forest);
            float storm = RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                .0105f, 1f, RedBayEnvironmentalZone.Forest);

            Assert.AreEqual(1f, clear, .0001f);
            Assert.Less(storm, clear);
            Assert.GreaterOrEqual(storm, .62f);
        }

        [Test]
        public void CaveAndRidgeUseBoundedAtmosphericAttenuation()
        {
            float forest = RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                .0105f, 1f, RedBayEnvironmentalZone.Forest);
            float cave = RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                .0105f, 1f, RedBayEnvironmentalZone.Cave);
            float ridge = RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                .0105f, 1f, RedBayEnvironmentalZone.Ridge);

            Assert.Greater(cave, forest);
            Assert.Greater(ridge, forest);
            Assert.LessOrEqual(cave, 1f);
            Assert.LessOrEqual(ridge, 1f);
        }

        [Test]
        public void WorldCoordinatesResolveToAuthoredRedBayBiomes()
        {
            Assert.AreEqual(RedBayEnvironmentalZone.Coast,
                RedBayEnvironmentalDirector.ResolveZone(new Vector3(0f, 0f, 0f)));
            Assert.AreEqual(RedBayEnvironmentalZone.Outpost,
                RedBayEnvironmentalDirector.ResolveZone(new Vector3(-10f, 0f, 130f)));
            Assert.AreEqual(RedBayEnvironmentalZone.Cave,
                RedBayEnvironmentalDirector.ResolveZone(new Vector3(0f, 0f, 224f)));
            Assert.AreEqual(RedBayEnvironmentalZone.River,
                RedBayEnvironmentalDirector.ResolveZone(new Vector3(90f, 0f, 455f)));
            Assert.AreEqual(RedBayEnvironmentalZone.Ridge,
                RedBayEnvironmentalDirector.ResolveZone(new Vector3(365f, 0f, 825f)));
        }
    }
}