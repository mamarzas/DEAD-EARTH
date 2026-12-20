using DeadEarth.Combat;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class EnemyCampaignScalingTests
    {
        [Test]
        public void ChapterCompatibilityMapsToFirstMissionOfThatChapter()
        {
            Assert.AreEqual(EnemyCampaignScaling.ForStage(1).Health, EnemyCampaignScaling.ForChapter(1).Health);
            Assert.AreEqual(EnemyCampaignScaling.ForStage(4).Health, EnemyCampaignScaling.ForChapter(2).Health);
            Assert.AreEqual(EnemyCampaignScaling.ForStage(13).Health, EnemyCampaignScaling.ForChapter(5).Health);
            Assert.Greater(EnemyCampaignScaling.ForChapter(5, true).Health, EnemyCampaignScaling.ForChapter(5).Health);
        }

        [Test]
        public void MissionIdsMapToSequentialDifficultyStages()
        {
            Assert.AreEqual(1, EnemyCampaignScaling.StageForMission("01-01"));
            Assert.AreEqual(2, EnemyCampaignScaling.StageForMission("01-02"));
            Assert.AreEqual(3, EnemyCampaignScaling.StageForMission("01-03"));
            Assert.AreEqual(4, EnemyCampaignScaling.StageForMission("02-01"));
            Assert.AreEqual(15, EnemyCampaignScaling.StageForMission("05-03"));
            Assert.AreEqual(1, EnemyCampaignScaling.StageForMission("invalid"));
        }

        [Test]
        public void EveryMissionStepRaisesCoreThreatWithinCampaignBounds()
        {
            EnemyCampaignTuning previous=EnemyCampaignScaling.ForStage(1);
            for(int stage=2;stage<=15;stage++)
            {
                EnemyCampaignTuning current=EnemyCampaignScaling.ForStage(stage);
                Assert.Greater(current.Health,previous.Health);
                Assert.Greater(current.Damage,previous.Damage);
                Assert.Greater(current.Speed,previous.Speed);
                Assert.Less(current.AttackInterval,previous.AttackInterval);
                Assert.Less(current.Spread,previous.Spread);
                previous=current;
            }
            Assert.LessOrEqual(previous.Health,1.8f);
            Assert.LessOrEqual(previous.Damage,1.5f);
            Assert.LessOrEqual(previous.Speed,1.3f);
        }

        [Test]
        public void BossTuningOutscalesRegularMissionTuning()
        {
            for(int stage=5;stage<=15;stage+=5)
            {
                EnemyCampaignTuning regular=EnemyCampaignScaling.ForStage(stage);
                EnemyCampaignTuning boss=EnemyCampaignScaling.ForStage(stage,true);
                Assert.IsTrue(EnemyCampaignScaling.IsBossStage(stage));
                Assert.Greater(boss.Health,regular.Health);
                Assert.Greater(boss.Damage,regular.Damage);
                Assert.Greater(boss.Speed,regular.Speed);
                Assert.Less(boss.AttackInterval,regular.AttackInterval);
            }
            Assert.IsFalse(EnemyCampaignScaling.IsBossStage(4));
            Assert.IsFalse(EnemyCampaignScaling.IsBossStage(6));
        }
    }
}