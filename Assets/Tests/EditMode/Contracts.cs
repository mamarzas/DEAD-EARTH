using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using DeadEarth.Story;
using DeadEarth.World;
using DeadEarth.Combat;
using DeadEarth.Progression;

namespace DeadEarth.Tests
{
    public class Contracts
    {
        [Test] public void CatalogHasDistinctMissionsObjectivesAndChoices()
        {
            var ids=new HashSet<string>();
            Assert.AreEqual(15,CampaignContent.Missions.Length);
            for(int i=0;i<15;i++)
            {
                var mission=CampaignContent.Missions[i];
                Assert.AreEqual(i/3+1,mission.chapter);
                Assert.IsTrue(ids.Add(mission.id));
                Assert.Greater(mission.objectiveIds.Length,0);
                foreach(string objective in mission.objectiveIds)Assert.IsTrue(ids.Add(objective));
            }
            Assert.AreEqual(6,CampaignContent.Choices.Length);
            foreach(var c in CampaignContent.Choices)Assert.IsTrue(ids.Add(c.id));
        }

        [Test] public void V1MigratesPositionAndInitializesArrays()
        {
            const string json="{\"schemaVersion\":1,\"hasPlayerPosition\":true,\"playerPosition\":[2,0,9],\"lastScene\":\"Island\"}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json,out var save));
            Assert.AreEqual(3,save.schemaVersion);Assert.AreEqual("Chapter01",save.lastScene);
            Assert.AreEqual(9,save.playerPosition[2]);Assert.IsEmpty(save.campaignChoiceIds);Assert.IsEmpty(save.discoveredTraceIds);
            CollectionAssert.AreEquivalent(new[]{"K9","AR4"},save.unlockedWeaponIds);
        }

        [TestCase("{}")][TestCase("{\"schemaVersion\":5}")][TestCase("  ")]
        public void UnknownAndInvalidSavesAreRejected(string json)=>Assert.IsFalse(AdventureSaveSystem.TryDecode(json,out _));

        [Test] public void V2MigrationPreservesThePreviouslyIssuedRifle()
        {
            var legacy = new AdventureSaveData
            {
                schemaVersion = 2,
                hasLoadout = true,
                rifleEquipped = true,
                rifleClip = 9
            };
            Assert.IsTrue(AdventureSaveSystem.TryDecode(JsonUtility.ToJson(legacy),out var save));
            CollectionAssert.Contains(save.unlockedWeaponIds,"AR4");
            Assert.IsTrue(save.rifleEquipped);
            Assert.AreEqual(9,save.rifleClip);
        }

        [Test] public void NewCampaignStartsWithSidearmAndUnlocksAr4AfterMissionOne()
        {
            var save=new AdventureSaveData();
            WeaponDefinition pistol=Resources.Load<WeaponDefinition>("Weapons/K9");
            WeaponDefinition rifle=Resources.Load<WeaponDefinition>("Weapons/AR4");
            Assert.IsNotNull(pistol);Assert.IsNotNull(rifle);

            WeaponProgression.ResetForNewCampaign(save);
            Assert.IsTrue(WeaponProgression.IsUnlocked(pistol,save));
            Assert.IsFalse(WeaponProgression.IsUnlocked(rifle,save));
            Assert.IsNull(WeaponProgression.GetSelectedPrimary(save,rifle));

            WeaponProgression.CompleteMission("01-01",save);
            Assert.IsTrue(WeaponProgression.IsMissionCompleted("01-01",save));
            Assert.IsTrue(WeaponProgression.IsUnlocked(rifle,save));
            Assert.AreEqual(rifle,WeaponProgression.GetSelectedPrimary(save,null));
            Assert.AreEqual("AR4",save.selectedPrimaryWeaponId);
            Assert.IsTrue(WeaponProgression.TrySelectPrimary("AR4",save));
        }

        [Test] public void MissionUnlockOrderUsesNumericMissionNumbers()
        {
            Assert.Less(WeaponProgression.CompareMissionIds("01-02", "01-10"), 0);
            Assert.Less(WeaponProgression.CompareMissionIds("01-10", "02-01"), 0);
            Assert.AreEqual(0, WeaponProgression.CompareMissionIds("01-03", "01-03"));
        }

        [Test] public void BadPositionDoesNotBecomeASpawnAtZero()
        {
            Assert.IsTrue(AdventureSaveSystem.TryDecode("{\"schemaVersion\":2,\"hasPlayerPosition\":true,\"playerPosition\":[3]}",out var data));
            Assert.IsFalse(data.hasPlayerPosition);
        }

        [Test] public void EvidenceSurvivesRoundTrip()
        {
            var data=new AdventureSaveData{schemaVersion=3,discoveredTraceIds=new[]{"trace.coastal"},campaignEvidenceScore=1};
            Assert.IsTrue(AdventureSaveSystem.TryDecode(JsonUtility.ToJson(data),out var loaded));
            CollectionAssert.AreEqual(data.discoveredTraceIds,loaded.discoveredTraceIds);
            Assert.AreEqual(1,loaded.campaignEvidenceScore);
        }

        [TestCase("AR4",30,WeaponSlot.Primary)][TestCase("K9",12,WeaponSlot.Sidearm)]
        public void WeaponConfiguration(string name,int rounds,WeaponSlot slot)
        {
            var weapon=Resources.Load<WeaponDefinition>("Weapons/"+name);
            Assert.IsNotNull(weapon);
            Assert.AreEqual(name,weapon.Id);Assert.AreEqual(rounds,weapon.MagazineSize);
            Assert.AreEqual(slot,weapon.Slot);
            Assert.IsNotEmpty(weapon.DisplayName);Assert.IsNotEmpty(weapon.DisplayNameFa);
            Assert.Greater(weapon.Range,0);Assert.Greater(weapon.SecondsPerShot,0);Assert.Greater(weapon.ReloadSeconds,0);
        }

        [Test] public void DamageRejectsInvalidAmounts()
        {
            foreach(float n in new[]{-1,float.NaN,float.PositiveInfinity}) Assert.AreEqual(0,new DamageInfo(n,Vector3.zero,Vector3.zero,null).Amount);
        }

        [Test] public void AllChapterLocationsHaveLabelsAndLoadedModels()
        {
            var def=JsonUtility.FromJson<LandingData>(Resources.Load<TextAsset>("Landing").text);
            var expected=new List<string>();
            for(int i=0;i<3;i++)expected.AddRange(CampaignContent.Missions[i].objectiveIds);
            CollectionAssert.AreEqual(expected,Array.ConvertAll(def.targets,t=>t.id));
            foreach(var t in def.targets){Assert.IsNotEmpty(t.fa);Assert.IsNotEmpty(t.en);Assert.IsNotNull(Resources.Load<TextAsset>("Models/"+t.model));}
            var book=JsonUtility.FromJson<RadioBook>(Resources.Load<TextAsset>("Comms").text);
            foreach(var line in CampaignContent.Dialogues)
            {
                var cue=book.Get(line.id);
                Assert.AreEqual(line.text,cue.en);Assert.IsNotEmpty(cue.fa);
                if (!line.captionOnly)
                    Assert.IsNotNull(Resources.Load<AudioClip>("Audio/Voice/"+line.id), line.id);
            }
        }
    }
}