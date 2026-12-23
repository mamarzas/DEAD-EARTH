using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class SurvivalSaveMigrationTests
    {
        [Test]
        public void LegacyVersionFiveSaveReceivesSafeSurvivalBaseline()
        {
            const string legacy = "{\"schemaVersion\":5,\"vitality\":73,\"campaignChapter\":1,\"campaignMissionId\":\"01-02\"}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(legacy, out AdventureSaveData data));
            Assert.IsTrue(data.hasSurvivalState);
            Assert.AreEqual(100f, data.survivalHydration);
            Assert.AreEqual(100f, data.survivalNutrition);
            Assert.AreEqual(0f, data.survivalFatigue);
            Assert.AreEqual(0f, data.survivalStress);
            Assert.AreEqual(73f, data.vitality);
        }

        [Test]
        public void VersionSixSurvivalValuesAreClampedAndPreserved()
        {
            const string current = "{\"schemaVersion\":6,\"hasSurvivalState\":true,\"survivalHydration\":-10,\"survivalNutrition\":64,\"survivalFatigue\":120,\"survivalStress\":31}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(current, out AdventureSaveData data));
            Assert.AreEqual(0f, data.survivalHydration);
            Assert.AreEqual(64f, data.survivalNutrition);
            Assert.AreEqual(100f, data.survivalFatigue);
            Assert.AreEqual(31f, data.survivalStress);
        }
    }
}
