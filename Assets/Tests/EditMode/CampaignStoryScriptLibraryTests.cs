using NUnit.Framework;
using DeadEarth.Story;

namespace DeadEarth.Tests
{
    public sealed class CampaignStoryScriptLibraryTests
    {
        [Test]
        public void DirectorManifestMatchesAllCanonicalMissionAndEndingContracts()
        {
            string error;
            Assert.IsTrue(CampaignStoryScriptLibrary.ValidateAgainstCampaign(out error), error);

            CampaignStoryScriptFile content = CampaignStoryScriptLibrary.Content;
            Assert.IsNotNull(content);
            Assert.AreEqual(15, content.missions.Length);
            Assert.AreEqual(3, content.endings.Length);
        }

        [Test]
        public void EveryLaterChapterObjectiveHasAnAuthoredDialogueCue()
        {
            CampaignStoryScriptFile content = CampaignStoryScriptLibrary.Content;
            Assert.IsNotNull(content);

            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                if (mission.chapter <= 1) continue;

                CampaignStoryMissionScript script = null;
                for (int i = 0; i < content.missions.Length; i++)
                    if (content.missions[i].missionId == mission.id)
                        script = content.missions[i];

                Assert.IsNotNull(script, mission.id);
                Assert.AreEqual(mission.objectiveIds.Length, script.objectiveBeats.Length, mission.id);

                foreach (string objectiveId in mission.objectiveIds)
                {
                    CampaignStoryObjectiveBeat cue = null;
                    foreach (CampaignStoryObjectiveBeat candidate in script.objectiveBeats)
                        if (candidate.objectiveId == objectiveId) cue = candidate;

                    Assert.IsNotNull(cue, mission.id + " / " + objectiveId);
                    Assert.IsNotEmpty(cue.dialogueBeatIds, mission.id + " / " + objectiveId);
                    foreach (string dialogueId in cue.dialogueBeatIds)
                    {
                        CampaignDialogueBeat dialogue = CampaignContent.FindDialogue(dialogueId);
                        Assert.IsNotNull(dialogue, dialogueId);
                        Assert.AreEqual(mission.id, dialogue.missionId);
                    }
                }
            }
        }

        [Test]
        public void FinalObjectiveDialogueCanBeRecoveredForEachLaterMissionDebrief()
        {
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                if (mission.chapter <= 1) continue;

                CampaignStoryScriptFile content = CampaignStoryScriptLibrary.Content;
                CampaignStoryMissionScript script = null;
                for (int i = 0; i < content.missions.Length; i++)
                    if (content.missions[i].missionId == mission.id)
                        script = content.missions[i];

                string expectedObjective = mission.objectiveIds[mission.objectiveIds.Length - 1];
                CampaignStoryObjectiveBeat expectedCue = null;
                foreach (CampaignStoryObjectiveBeat cue in script.objectiveBeats)
                    if (cue.objectiveId == expectedObjective) expectedCue = cue;

                Assert.IsNotNull(expectedCue, mission.id);
                Assert.AreEqual(expectedCue.dialogueBeatIds[0],
                    CampaignStoryScriptLibrary.GetFinalObjectiveDialogueId(mission.id), mission.id);
            }
        }

        [Test]
        public void EndingDialogueAndBilingualEpilogueAreAvailable()
        {
            foreach (string endingId in new[] { "ending.truth", "ending.sacrifice", "ending.escape" })
            {
                CampaignStoryEndingScript ending = CampaignStoryScriptLibrary.FindEnding(endingId);
                Assert.IsNotNull(ending, endingId);
                Assert.IsNotEmpty(ending.titleEn);
                Assert.IsNotEmpty(ending.titleFa);
                Assert.IsNotEmpty(ending.epilogueEn);
                Assert.IsNotEmpty(ending.epilogueFa);
                Assert.IsNotEmpty(CampaignStoryScriptLibrary.GetEndingDialogueIds(endingId));
            }
        }
    }
}
