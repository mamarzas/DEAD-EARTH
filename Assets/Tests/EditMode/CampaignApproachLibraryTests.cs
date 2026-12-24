using DeadEarth.Story;
using DeadEarth.World;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class CampaignApproachLibraryTests
    {
        static CampaignApproachFile CreateValidContent()
        {
            var file = new CampaignApproachFile
            {
                schemaVersion = 1,
                product = "DEAD-EARTH",
                designRevision = "test",
                missions = new CampaignMissionApproachPlan[CampaignContent.Missions.Length]
            };
            for (int i = 0; i < file.missions.Length; i++)
            {
                string missionId = CampaignContent.Missions[i].id;
                file.missions[i] = new CampaignMissionApproachPlan
                {
                    missionId = missionId,
                    chapterThemeEn = "Theme",
                    chapterThemeFa = "تم",
                    options = new[]
                    {
                        Option(missionId + ".stealth", -1),
                        Option(missionId + ".direct", 0),
                        Option(missionId + ".environment", 1)
                    }
                };
            }
            return file;
        }

        static CampaignApproachOption Option(string id, int lane)
        {
            return new CampaignApproachOption
            {
                id = id,
                entryLane = lane,
                titleEn = "Title",
                titleFa = "عنوان",
                descriptionEn = "Description",
                descriptionFa = "توضیح",
                consequenceEn = "Consequence",
                consequenceFa = "پیامد",
                signalKind = WorldConsequenceSignalKind.AlarmDisabled,
                strength = .5f
            };
        }

        [Test]
        public void ValidContentCoversAllFifteenMissionsWithThreeApproaches()
        {
            string error;
            Assert.IsTrue(CampaignApproachLibrary.Validate(CreateValidContent(), out error), error);
        }

        [Test]
        public void MissingMissionIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            var shortened = new CampaignMissionApproachPlan[content.missions.Length - 1];
            System.Array.Copy(content.missions, shortened, shortened.Length);
            content.missions = shortened;

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("15 canonical missions", error);
        }

        [Test]
        public void MissionWithTwoOptionsIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            content.missions[0].options = new[] { content.missions[0].options[0], content.missions[0].options[1] };

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("exactly three", error);
        }

        [Test]
        public void DuplicateApproachIdIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            content.missions[0].options[1].id = content.missions[0].options[0].id;

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("Duplicate approach ID", error);
        }

        [Test]
        public void EntryLaneOutsideTheThreeAuthoredLanesIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            content.missions[0].options[0].entryLane = 2;

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("Invalid approach option", error);
        }

        [Test]
        public void DuplicateInsertionLaneIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            content.missions[0].options[2].entryLane = 0;

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("left, centre, and right", error);
        }

        [Test]
        public void NonCanonicalMissionOrderIsRejected()
        {
            CampaignApproachFile content = CreateValidContent();
            string swap = content.missions[0].missionId;
            content.missions[0].missionId = content.missions[1].missionId;
            content.missions[1].missionId = swap;

            string error;
            Assert.IsFalse(CampaignApproachLibrary.Validate(content, out error));
            StringAssert.Contains("order differs", error);
        }
    }
}
