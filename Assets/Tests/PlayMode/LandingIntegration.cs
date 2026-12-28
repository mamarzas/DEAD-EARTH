using System.Collections;
using System.IO;
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DeadEarth.App;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Story;
using DeadEarth.Settings;
using DeadEarth.Input;
using DeadEarth.UI;
using DeadEarth.World;

namespace DeadEarth.Tests
{
    public class LandingIntegration
    {
        readonly string[] suffixes={"",".bak",".tmp"};
        string path;
        byte[][] backup;
        string settings;
        string settingsPath;
        GameObject streamedWorldRoot;
        byte[][] settingsBackup;
        const string Options="dead_earth_settings_v1";

        [UnitySetUp] public IEnumerator Boot()
        {
            path=Path.Combine(Application.persistentDataPath,"adventure-save.json");
            backup=suffixes.Select(s=>File.Exists(path+s)?File.ReadAllBytes(path+s):null).ToArray();
            settings=PlayerPrefs.GetString(Options,"");PlayerPrefs.DeleteKey(Options);
            settingsPath=Path.Combine(Application.persistentDataPath,"dead-earth-settings.json");
            settingsBackup=suffixes.Select(s=>File.Exists(settingsPath+s)?File.ReadAllBytes(settingsPath+s):null).ToArray();
            foreach(var s in suffixes)
            {
                if(File.Exists(path+s))File.Delete(path+s);
                if(File.Exists(settingsPath+s))File.Delete(settingsPath+s);
            }
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.AreEqual(GameFlowState.MainMenu,GameFlowController.Instance.State);
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<TitleConsole>());
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;
            if (streamedWorldRoot)
            {
                UnityEngine.Object.Destroy(streamedWorldRoot);
                streamedWorldRoot = null;
            }
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if(GameFlowController.Instance) UnityEngine.Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            for(int i=0;i<suffixes.Length;i++)
            {
                string file=path+suffixes[i];
                if(backup[i]!=null) File.WriteAllBytes(file,backup[i]);else if(File.Exists(file))File.Delete(file);
                string settingsFile=settingsPath+suffixes[i];
                if(settingsBackup[i]!=null) File.WriteAllBytes(settingsFile,settingsBackup[i]);
                else if(File.Exists(settingsFile))File.Delete(settingsFile);
            }
            if(settings!="")PlayerPrefs.SetString(Options,settings);else PlayerPrefs.DeleteKey(Options);
            PlayerPrefs.Save();
        }
        static void Click(string name)
        {
            var button=UnityEngine.Object.FindObjectsByType<Button>().First(b=>b.name==name);
            button.onClick.Invoke();
        }
        static IEnumerator StartRun()
        {
            Click("NEW GAME");
            QuietLanding world = null;
            for (int i = 0; i < 900; i++)
            {
                world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
                if (SceneManager.GetActiveScene().name == "Chapter01" &&
                    world != null && world.WorldReady &&
                    GameFlowController.Instance.State == GameFlowState.Intro)
                    break;
                yield return null;
            }
            Assert.AreEqual("Chapter01",SceneManager.GetActiveScene().name);
            Assert.IsNotNull(world);
            Assert.IsTrue(world.WorldReady);
            Assert.IsTrue(world.IndustrialOutpostLoaded, "The Red Bay industrial outpost must load all authored modular pieces.");
            Assert.Greater(world.IndustrialOutpostPlacementCount, 45);
            Assert.Greater(world.IndustrialOutpostMeshCount, 0);
            Assert.AreEqual(world.IndustrialOutpostMeshCount, world.IndustrialOutpostColliderCount,
                "Every imported outpost mesh must receive a runtime collider.");
            Click("SKIP");yield return null;
            Assert.AreEqual(GameFlowState.Gameplay,GameFlowController.Instance.State);
            Assert.Greater(world.ActiveWorldPropCount, 0);
            Assert.Less(world.ActiveWorldPropCount, world.TotalWorldPropCount);
            Assert.LessOrEqual(world.ActiveWorldSectorCount, 7);
        }
        [UnityTest] public IEnumerator ArmoryOpensAndReturnsToCommandScreen()
        {
            Click("WEAPON ARMORY");
            yield return null;
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>().Any(b => b.name == "BACK"),
                "Armory must expose a working return action.");
            Click("BACK");
            yield return null;
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>().Any(b => b.name == "DEPLOY / NEW OPERATION"),
                "Closing the armory must restore the command menu.");
        }

        [UnityTest]
        public IEnumerator LandingIslandStreamsSectorsWithinBudgetAndDisposesIdempotently()
        {
            CampaignMissionWorldProfile profile =
                CampaignMissionWorldProfileLibrary.Find("01-02");
            Assert.IsNotNull(profile, "The canonical 01-02 world profile must be loaded.");

            streamedWorldRoot = new GameObject("Landing sector stress fixture");
            var props = new LandingData.Site[24];
            for (int i = 0; i < props.Length; i++)
            {
                props[i] = new LandingData.Site
                {
                    kind = "Debris",
                    x = (i % 3) * 2f - 2f,
                    y = 0f,
                    z = 8f + i * 11f,
                    s = 0.8f,
                    a = i * 13f
                };
            }

            var data = new LandingData
            {
                missionId = "01-02",
                environment = "forest",
                props = props,
                targets = Array.Empty<LandingData.Task>(),
                enemies = Array.Empty<LandingData.Patrol>()
            };

            var island = new LandingIsland(streamedWorldRoot.transform, data);
            try
            {
                float firstZ = island.MapPosition(props[0].Location).z;
                island.Show(firstZ);
                Assert.Greater(island.ActiveSectorCount, 0);
                Assert.LessOrEqual(island.ActiveSectorCount, 7);
                Assert.Greater(island.ActivePropCount, 0);
                Assert.LessOrEqual(island.ActivePropCount, island.TotalPropCount);

                for (int i = 1; i < props.Length; i++)
                {
                    island.Show(island.MapPosition(props[i].Location).z);
                    Assert.LessOrEqual(island.ActiveSectorCount, 7,
                        "Streaming must never exceed the current 7-sector maximum residency window.");
                    Assert.LessOrEqual(island.ActivePropCount, island.TotalPropCount);
                }

                Assert.Greater(island.ActiveSectorCount, 0);
                island.Dispose();
                island.Dispose();

                Assert.AreEqual(0, island.ActiveSectorCount);
                Assert.AreEqual(0, island.ActivePropCount);
                Assert.IsFalse(island.NavigationAvailable);
                Assert.IsFalse(island.NavigationReady);

                island.Show(island.MapPosition(props[0].Location).z);
                Assert.AreEqual(0, island.ActiveSectorCount,
                    "A disposed world must not recreate sectors or model instances.");
            }
            finally
            {
                island.Dispose();
            }

            yield return null;
        }

        [UnityTest] public IEnumerator InputMovementCameraPauseAndSave()
        {
            yield return StartRun();
            var player=GameObject.FindWithTag("Player");var pad=MobileInputService.Instance;
            var start=player.transform.position;var rotation=Camera.main.transform.rotation;
            pad.SetMove(Vector2.up);pad.AddLookDelta(new Vector2(15,6));
            yield return new WaitForSeconds(.51f);
            pad.ReleaseMoveControl();pad.ReleaseLookControl();
            Assert.Greater(Vector3.Distance(start,player.transform.position),.2f);
            Assert.Greater(Quaternion.Angle(rotation,Camera.main.transform.rotation),.1f);
            pad.SetJump(true);Assert.IsTrue(pad.JumpHeld);
            pad.SetJump(false);Assert.IsFalse(pad.JumpHeld);
            Click("PAUSE");yield return null;Assert.AreEqual(0,Time.timeScale);
            Click("RESUME");yield return null;Assert.AreEqual(1,Time.timeScale);
            AdventureSaveSystem.Instance.Load();Assert.IsTrue(AdventureSaveSystem.Instance.Current.hasPlayerPosition);
        }
        [UnityTest]
        public IEnumerator CampaignSaveOwnerDisableFlushesTheLatestDirtySnapshot()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            Assert.IsNotNull(save);
            string path = Path.Combine(Application.persistentDataPath, "adventure-save.json");

            save.Current.campaignSquadTrust = 21;
            save.Save();

            bool wasEnabled = save.enabled;
            save.enabled = false;

            Assert.IsTrue(File.Exists(path),
                "Disabling the campaign save owner must flush the pending realtime debounce.");
            Assert.IsTrue(AdventureSaveSystem.TryDecode(File.ReadAllText(path),
                out AdventureSaveData persisted));
            Assert.AreEqual(21, persisted.campaignSquadTrust);

            save.enabled = wasEnabled;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsChangesPersistWhileTheGameIsPaused()
        {
            GameSettingsService service = GameSettingsService.Instance;
            Assert.IsNotNull(service, "The persistent settings owner must be present in the menu scene.");

            const float expectedMasterVolume = 0.37f;
            service.SetMasterVolume(expectedMasterVolume);
            Time.timeScale = 0f;

            // Settings sliders are usable from Pause/Settings where scaled time is frozen.
            // Their debounced write must therefore complete on realtime, not Time.time.
            yield return new WaitForSecondsRealtime(0.55f);

            string settingsFile = Path.Combine(Application.persistentDataPath,
                "dead-earth-settings.json");
            Assert.IsTrue(File.Exists(settingsFile),
                "A paused settings edit must be persisted without waiting for resume or application quit.");

            GameSettingsData persisted =
                JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(settingsFile));
            Assert.IsNotNull(persisted);
            Assert.AreEqual(expectedMasterVolume, persisted.masterVolume, 0.001f);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator DirtySettingsFlushWhenServiceComponentIsDisabled()
        {
            GameSettingsService service = GameSettingsService.Instance;
            Assert.IsNotNull(service);

            const float expectedMasterVolume = 0.41f;
            service.SetMasterVolume(expectedMasterVolume);
            bool wasEnabled = service.enabled;
            service.enabled = false;

            string settingsFile = Path.Combine(Application.persistentDataPath,
                "dead-earth-settings.json");
            Assert.IsTrue(File.Exists(settingsFile),
                "Disabling the settings owner must synchronously flush its pending realtime debounce.");

            GameSettingsData persisted =
                JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(settingsFile));
            Assert.IsNotNull(persisted);
            Assert.AreEqual(expectedMasterVolume, persisted.masterVolume, 0.001f);

            service.enabled = wasEnabled;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignSaveWritesOffThreadWhilePausedAndLoadFlushesTheLatestSnapshot()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            Assert.IsNotNull(save);

            string path = Path.Combine(Application.persistentDataPath, "adventure-save.json");
            save.Current.campaignSquadTrust = 4;
            save.Save();
            Time.timeScale = 0f;

            // The save debounce uses realtime and disk I/O is queued independently of
            // scaled gameplay. The file must contain the snapshot without resuming play.
            yield return new WaitForSecondsRealtime(0.85f);
            Assert.IsTrue(File.Exists(path), "A campaign save must finish while Time.timeScale is zero.");

            Assert.IsTrue(AdventureSaveSystem.TryDecode(File.ReadAllText(path), out AdventureSaveData persisted));
            Assert.AreEqual(4, persisted.campaignSquadTrust);

            // A queued mutation followed by Load must synchronously flush its latest
            // immutable snapshot before deserializing the file again.
            save.Current.campaignSquadTrust = 9;
            save.Save();
            save.Load();
            Assert.AreEqual(9, save.Current.campaignSquadTrust);

            save.Current.campaignSquadTrust = 12;
            save.SaveImmediate();
            Assert.IsTrue(AdventureSaveSystem.TryDecode(File.ReadAllText(path), out AdventureSaveData durable));
            Assert.AreEqual(12, durable.campaignSquadTrust,
                "Critical campaign commits must be durable before SaveImmediate returns.");

            Time.timeScale = 1f;
        }

        [UnityTest] public IEnumerator InteractionChoiceAndChapterProgress()
        {
            yield return StartRun();
            var player=GameObject.FindWithTag("Player");var run=UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            var def=JsonUtility.FromJson<World.LandingData>(Resources.Load<TextAsset>("Landing").text);
            for(int i=0;i<4;i++)
            {
                var cc=player.GetComponent<CharacterController>(); cc.enabled=false;
                player.transform.position=def.targets[i].Location+Vector3.up*.02f;cc.enabled=true;
                if(i==1)
                {
                    WorldLootPickup medicalPickup = UnityEngine.Object.FindAnyObjectByType<WorldLootPickup>();
                    Assert.IsNotNull(medicalPickup);
                    medicalPickup.Interact(player);
                    Assert.AreEqual(1,player.GetComponent<FieldActor>().Inventory.Count("field-medkit"));
                }
                run.Interact(player);
                if(i==3)
                {
                    for(int k=0;k<14;k++)Click("+");
                    Click("RECONSTRUCT");Click("ARCHIVE");Click("A   /   TREAT THE PILOT");Click("CONFIRM");
                    Assert.IsTrue(AdventureSaveSystem.Instance.HasDiscoveredTrace("trace.coastal"));
                    Assert.AreEqual(1,AdventureSaveSystem.Instance.Current.campaignSurvivorsSaved);
                    Assert.AreEqual(0,player.GetComponent<FieldActor>().Inventory.Count("field-medkit"),
                        "Treating the wounded airman must consume the same physical field kit that was collected on the beach.");
                    Assert.IsTrue(AdventureSaveSystem.Instance.HasCompletedWorldAction(
                        "mission.0101.medkit_choice_committed"));
                    Assert.IsFalse(CampaignDirector.Instance.ResolveChoice("choice.medkit",false));
                    Click("NEXT MISSION");
                }
                yield return null;
                Assert.AreEqual(i+1,run.ActiveIndex);
                Assert.IsFalse(CampaignDirector.Instance.CompleteObjective(def.targets[i].id));
            }
            Assert.AreEqual("01-02",CampaignDirector.Instance.CurrentMission.id);
        }
        [UnityTest]
        public IEnumerator SavingThePhysicalMedkitAtTheRelayKeepsItForAjax()
        {
            yield return StartRun();

            GameObject playerObject = GameObject.FindWithTag("Player");
            FieldActor actor = playerObject.GetComponent<FieldActor>();
            QuietLanding world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            World.LandingData layout = JsonUtility.FromJson<World.LandingData>(
                Resources.Load<TextAsset>("Landing").text);
            CharacterController controller = actor.GetComponent<CharacterController>();

            for (int i = 0; i < 4; i++)
            {
                controller.enabled = false;
                actor.transform.position = layout.targets[i].Location + Vector3.up * .02f;
                controller.enabled = true;
                Physics.SyncTransforms();

                if (i == 1)
                {
                    WorldLootPickup pickup = UnityEngine.Object.FindAnyObjectByType<WorldLootPickup>();
                    Assert.IsNotNull(pickup);
                    pickup.Interact(playerObject);
                    Assert.AreEqual(1, actor.Inventory.Count("field-medkit"));
                }

                world.Interact(playerObject);
                yield return null;

                if (i == 3)
                {
                    for (int step = 0; step < 14; step++) Click("+");
                    Click("RECONSTRUCT");
                    Click("ARCHIVE");

                    Button optionB = UnityEngine.Object.FindObjectsByType<Button>(
                        FindObjectsSortMode.None).First(button =>
                        button.name.StartsWith("B   /", StringComparison.Ordinal));
                    optionB.onClick.Invoke();
                    Click("CONFIRM");

                    Assert.IsTrue(AdventureSaveSystem.Instance.Current.campaignChoiceIds
                        .Contains("choice.medkit"));
                    Assert.IsFalse(AdventureSaveSystem.Instance.Current.campaignOptionAIds
                        .Contains("choice.medkit"));
                    Assert.AreEqual(1, actor.Inventory.Count("field-medkit"),
                        "Choosing to save the kit must keep the same physical inventory item.");
                    Assert.IsTrue(AdventureSaveSystem.Instance.HasCompletedWorldAction(
                        "mission.0101.medkit_choice_committed"));

                    actor.Health.ApplyDamage(new DamageInfo(25f, actor.transform.position,
                        Vector3.forward, null));
                    float woundedHealth = actor.Health.CurrentHealth;
                    actor.Heal();
                    Assert.Greater(actor.Health.CurrentHealth, woundedHealth,
                        "The saved field kit must remain usable by Ajax later in the mission.");
                    Assert.AreEqual(0, actor.Inventory.Count("field-medkit"),
                        "Using the retained kit must consume the physical inventory stack.");
                }
            }
        }

        [UnityTest] public IEnumerator CrouchCannotStandUnderLowCeiling()
        {
            yield return StartRun();
            var player = GameObject.FindWithTag("Player");
            var input = MobileInputService.Instance;
            var controller = player.GetComponent<CharacterController>();
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Crouch clearance test ceiling";
            ceiling.transform.position = player.transform.position + Vector3.up * 1.55f;
            ceiling.transform.localScale = new Vector3(3f, .2f, 3f);
            Physics.SyncTransforms();

            input.ToggleCrouch();
            yield return null;
            Assert.Less(controller.height, 1.3f);

            input.ToggleCrouch();
            yield return null;
            Assert.Less(controller.height, 1.3f, "Player must remain crouched while the standing capsule intersects the ceiling.");

            UnityEngine.Object.Destroy(ceiling);
            yield return null;
            Assert.Greater(controller.height, 1.8f, "Player should stand once the clearance obstruction is removed.");
        }

        [UnityTest] public IEnumerator GroundMedicalPickupAddsInventoryAndPersistsItsStableId()
        {
            yield return StartRun();

            var player = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            var pickups = UnityEngine.Object.FindObjectsByType<WorldLootPickup>(
                FindObjectsSortMode.None);
            Assert.AreEqual(1, pickups.Length,
                "Chapter 01 should create one field medical kit on the ground.");

            WorldLootPickup pickup = pickups[0];
            string stableId = pickup.PickupId;
            int previousCount = player.Inventory.Count("field-medkit");

            pickup.Interact(player.gameObject);

            Assert.AreEqual(previousCount + 1, player.Inventory.Count("field-medkit"));
            Assert.IsTrue(AdventureSaveSystem.Instance.HasCollectedWorldLoot(stableId));
            Assert.IsFalse(pickup.gameObject.activeSelf,
                "A collected pickup should be removed from the world.");

            string savedJson = File.ReadAllText(AdventureSaveSystem.Instance.SavePath);
            StringAssert.Contains(stableId, savedJson,
                "The stable pickup ID must be committed to the save.");
            StringAssert.Contains("field-medkit", savedJson,
                "The inventory stack must be committed in the same save snapshot.");

            WorldLootPickup duplicate = RuntimeLootFactory.CreateFieldMedkit(
                null, pickup.transform.position);
            yield return null;

            Assert.IsFalse(duplicate.gameObject.activeSelf,
                "A second instance with the same stable ID must not regrant collected loot.");
            Assert.AreEqual(previousCount + 1, player.Inventory.Count("field-medkit"),
                "Reloading or duplicating the scene pickup must not duplicate inventory.");

        }

        [UnityTest] public IEnumerator SurvivalHudVectorIconsAndHealthMeterTrackLiveHealth()
        {
            yield return StartRun();

            var graphics = UnityEngine.Object.FindObjectsByType<FieldHudGraphic>(
                FindObjectsSortMode.None);
            Assert.GreaterOrEqual(graphics.Length, 4,
                "The gameplay HUD should create its vector icon family.");

            var meterObject = GameObject.Find("Health meter fill");
            Assert.IsNotNull(meterObject, "The live health meter fill should be present.");
            var meter = meterObject.GetComponent<Image>();
            Assert.IsNotNull(meter);

            var actor = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            float fullWidth = meter.rectTransform.sizeDelta.x;
            actor.Health.ApplyDamage(new DamageInfo(20f, Vector3.zero, Vector3.forward, null));
            yield return new WaitForSeconds(.16f);

            Assert.Less(meter.rectTransform.sizeDelta.x, fullWidth,
                "The HUD health fill must shrink when HealthComponent takes damage.");
        }

        [Test]
        public void CampaignRadioRequestsResolveLocalizedReadableText()
        {
            string previousLanguage = GameSettings.Current.language;
            string[] ids =
            {
                "radio.parachute", "radio.shore", "radio.first_contact",
                "radio.trace", "radio.forest", "radio.escape",
                "radio.shadow", "radio.command", "radio.final"
            };
            try
            {
                GameSettings.Current.language = "fa";
                StringAssert.Contains("رد لاشه", CampaignContent.RadioLine("radio.shore"));
                for (int i = 0; i < ids.Length; i++)
                    Assert.IsNotEmpty(CampaignContent.RadioLine(ids[i]),
                        "Missing Persian campaign radio line: " + ids[i]);

                GameSettings.Current.language = "en";
                StringAssert.Contains("wreck markers", CampaignContent.RadioLine("radio.shore"));
                for (int i = 0; i < ids.Length; i++)
                    Assert.IsNotEmpty(CampaignContent.RadioLine(ids[i]),
                        "Missing English campaign radio line: " + ids[i]);

                Assert.IsEmpty(CampaignContent.RadioLine("radio.unknown"),
                    "Unknown campaign radio IDs must fail closed instead of displaying an identifier.");
            }
            finally
            {
                GameSettings.Current.language = previousLanguage;
            }
        }

        [Test]
        public void Mission0101EvidenceCatalogUsesBundledModelsAndUniqueStableIds()
        {
            Mission0101EvidenceDefinition[] definitions = Mission0101EvidenceCatalog.All;
            Assert.AreEqual(4, definitions.Length);
            for (int i = 0; i < definitions.Length; i++)
            {
                Mission0101EvidenceDefinition item = definitions[i];
                Assert.IsNotNull(item);
                Assert.IsNotEmpty(item.Id);
                Assert.IsNotEmpty(item.ActionId);
                Assert.LessOrEqual(item.ActionId.Length, 80,
                    "World-action IDs must remain within AdventureSaveSystem's stable ID limit.");
                Assert.IsNotNull(Resources.Load<TextAsset>("Models/" + item.Model),
                    "Evidence clue must use a bundled world model: " + item.Model);
                Assert.Greater(item.ColliderSize.x, 0f);
                Assert.Greater(item.ColliderSize.y, 0f);
                Assert.Greater(item.ColliderSize.z, 0f);

                for (int j = i + 1; j < definitions.Length; j++)
                {
                    Assert.AreNotEqual(item.Id, definitions[j].Id,
                        "Evidence IDs are persisted campaign contracts and must be unique.");
                    Assert.AreNotEqual(item.ActionId, definitions[j].ActionId,
                        "World-action IDs must not collide between clues.");
                }
            }
        }

        [UnityTest]
        public IEnumerator OptionalShoreEvidenceArchivesWithoutAdvancingMissionObjectives()
        {
            yield return StartRun();

            QuietLanding world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            FieldActor actor = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            Mission0101EvidenceClue[] clues = UnityEngine.Object.FindObjectsByType<Mission0101EvidenceClue>(
                FindObjectsSortMode.None);

            Assert.AreEqual(4, clues.Length,
                "Mission 01-01 should expose four optional environmental clues.");
            Assert.AreEqual(0, world.ActiveIndex);
            int evidenceScoreBefore = AdventureSaveSystem.Instance.Current.campaignEvidenceScore;
            int pendingCaptionCount = world.PendingRadioCaptionCount;
            string evidenceId = clues[0].EvidenceId;

            clues[0].Interact(actor.gameObject);

            Assert.AreEqual(pendingCaptionCount + 1, world.PendingRadioCaptionCount,
                "Evidence discovery must enqueue one short Ajax caption on the shared audio queue.");
            CollectionAssert.Contains(
                AdventureSaveSystem.Instance.Current.campaignEvidenceIds, evidenceId);
            Assert.IsTrue(AdventureSaveSystem.Instance.HasCompletedWorldAction(
                "mission.0101.evidence." + evidenceId.Substring("evidence.0101.".Length)));
            Assert.AreEqual(evidenceScoreBefore + 1,
                AdventureSaveSystem.Instance.Current.campaignEvidenceScore);
            Assert.AreEqual(1, world.DiscoveredEvidenceClueCount);
            Assert.AreEqual(0, world.ActiveIndex,
                "Optional evidence must not advance or replace the canonical radio objective.");

            clues[0].Interact(actor.gameObject);
            Assert.AreEqual(evidenceScoreBefore + 1,
                AdventureSaveSystem.Instance.Current.campaignEvidenceScore,
                "Re-examining the same clue must be idempotent.");
            Assert.AreEqual(pendingCaptionCount + 1, world.PendingRadioCaptionCount,
                "An archived clue must not enqueue a duplicate discovery caption.");
            Assert.AreEqual(1, world.DiscoveredEvidenceClueCount);
        }

        [UnityTest]
        public IEnumerator CampaignDirectorRadioRequestsReachTheFieldCaptionQueue()
        {
            yield return StartRun();

            QuietLanding world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            Assert.IsNotNull(world);
            int pendingBefore = world.PendingRadioCaptionCount;

            CampaignDirector.Instance.RequestRadio("radio.first_contact");

            Assert.AreEqual(pendingBefore + 1, world.PendingRadioCaptionCount,
                "The campaign radio event must route through QuietLanding into the one shared FieldAudio caption queue.");
        }

        [Test]
        public void Mission0101FlowResolvesTheSixAuthoredPhasesInOrder()
        {
            Assert.AreEqual(Mission0101Phase.Awakening,
                Mission0101EncounterRules.ResolvePhase(false, false, false, false, 0f, 73f));
            Assert.AreEqual(Mission0101Phase.Survival,
                Mission0101EncounterRules.ResolvePhase(true, false, false, false, 20f, 53f));
            Assert.AreEqual(Mission0101Phase.Preparation,
                Mission0101EncounterRules.ResolvePhase(true, true, false, false, 30f, 43f));
            Assert.AreEqual(Mission0101Phase.Preparation,
                Mission0101EncounterRules.ResolvePhase(true, true, true, false, 32.99f, 40.01f));
            Assert.AreEqual(Mission0101Phase.FirstContact,
                Mission0101EncounterRules.ResolvePhase(true, true, true, false, 33f, 40f));
            Assert.AreEqual(Mission0101Phase.NorthApproach,
                Mission0101EncounterRules.ResolvePhase(true, true, true, false, 56f, 17f));
            Assert.AreEqual(Mission0101Phase.Relay,
                Mission0101EncounterRules.ResolvePhase(true, true, true, false, 65f, 8f));
            Assert.AreEqual(Mission0101Phase.Relay,
                Mission0101EncounterRules.ResolvePhase(true, true, true, true, 20f, 53f),
                "Once the relay objective is complete, the phase remains the mission's relay conclusion even if the player moves away.");
        }

        [Test]
        public void Mission0101EncounterTableCoversEveryAuthoredLandingPatrolExactlyOnce()
        {
            TextAsset asset = Resources.Load<TextAsset>("Landing");
            Assert.IsNotNull(asset);
            World.LandingData layout = JsonUtility.FromJson<World.LandingData>(asset.text);
            Assert.AreEqual(17, layout.enemies.Length,
                "The opening route's authored encounter budget is 17 patrol presences.");

            int mapped = 0;
            for (int i = 0; i < layout.enemies.Length; i++)
            {
                float minimumZ, radius;
                bool requiresCache;
                Assert.IsTrue(Mission0101EncounterRules.TryGetGate(
                    layout.enemies[i].id, out minimumZ, out radius,
                    out requiresCache),
                    "Missing encounter gate for " + layout.enemies[i].id);
                Assert.IsTrue(requiresCache,
                    "Every optional patrol encounter must remain behind the weapon-cache preparation gate.");
                Assert.Greater(radius, 0f, "Every gate needs a finite positive activation radius.");
                Assert.GreaterOrEqual(minimumZ, 0f);
                mapped++;
                for (int j = i + 1; j < layout.enemies.Length; j++)
                    Assert.AreNotEqual(layout.enemies[i].id, layout.enemies[j].id,
                        "Patrol IDs must remain unique in Landing.json.");
            }
            Assert.AreEqual(layout.enemies.Length, mapped);
        }

        [Test]
        public void Mission0101CavePatrolRouteStaysInsideWalkableCaveClearance()
        {
            TextAsset asset = Resources.Load<TextAsset>("Landing");
            Assert.IsNotNull(asset);
            World.LandingData layout = JsonUtility.FromJson<World.LandingData>(asset.text);
            World.LandingData.Patrol cavePatrol = Array.Find(layout.enemies,
                patrol => patrol != null && patrol.id == "river.b");
            Assert.IsNotNull(cavePatrol);

            // The floor is 4.70 m wide; keep 0.35 m agent radius on each wall.
            const float floorHalfWidth = 2.35f;
            const float agentRadius = .35f;
            float safeHalfWidth = floorHalfWidth - agentRadius;
            Assert.LessOrEqual(Mathf.Abs(cavePatrol.x), safeHalfWidth);
            Assert.LessOrEqual(Mathf.Abs(cavePatrol.x2), safeHalfWidth);
            Assert.That(cavePatrol.z, Is.InRange(224f, 256f));
            Assert.That(cavePatrol.z2, Is.InRange(224f, 256f));
        }

        [Test]
        public void Mission0101ForestPatrolObservationPointIsOutsideOutpostFoundations()
        {
            TextAsset asset = Resources.Load<TextAsset>("Landing");
            Assert.IsNotNull(asset);
            World.LandingData layout = JsonUtility.FromJson<World.LandingData>(asset.text);
            World.LandingData.Task observation = Array.Find(layout.targets,
                target => target != null && target.id == "forest.patrol");
            World.LandingData.Patrol forestPatrol = Array.Find(layout.enemies,
                patrol => patrol != null && patrol.id == "forest.a");
            Assert.IsNotNull(observation);
            Assert.IsNotNull(forestPatrol);

            // Revision 51 foundations: main outpost [-31,11] x [114,146];
            // generator annex [11,27] x [110,124].
            Assert.Less(observation.x, -31f);
            Assert.Less(forestPatrol.x, -31f);
            Assert.Less(forestPatrol.x2, -31f);
            float toA = Vector2.Distance(new Vector2(observation.x, observation.z),
                new Vector2(forestPatrol.x, forestPatrol.z));
            float toB = Vector2.Distance(new Vector2(observation.x, observation.z),
                new Vector2(forestPatrol.x2, forestPatrol.z2));
            Assert.That(toA, Is.InRange(8f, 20f));
            Assert.That(toB, Is.InRange(8f, 20f));
        }

        [Test]
        public void PatrolRuntimeLayoutRetainsResolvedVerticalCoordinates()
        {
            var patrol = new World.LandingData.Patrol
            {
                x = 1f, y = 0.85f, z = 234f,
                x2 = -1.5f, y2 = 0.81f, z2 = 236f
            };
            Assert.AreEqual(.85f, patrol.y, .0001f);
            Assert.AreEqual(.81f, patrol.y2, .0001f);
        }

        [Test]
        public void Mission0101PatrolActivationIsSpatialAndObjectiveGated()
        {
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 34f, 4f, false, false),
                "Shoreline sentries must not perceive the player before the cache objective.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 34f, 4f, true, false),
                "The close shoreline pair should wake after the cache is secured and the player enters its sector.");
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 34f, 30f * 30f, true, false),
                "A patrol must not activate outside its acquisition radius.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 34f, 30f * 30f, true, true),
                "A patrol already tracking the player receives a wider release radius to prevent boundary flicker.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 29f, 4f, true, true),
                "An active patrol should tolerate small backward movement across its Z threshold.");
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.c", 28.9f, 4f, true, true),
                "The release hysteresis must remain bounded.");
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.a", 41.9f, 4f, true, false),
                "The wreck-line observer has a later spatial gate.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "beach.a", 42f, 4f, true, false));
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.b", 53f, 35f * 35f, true, false),
                "The observer's activation radius is bounded.");
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "forest.a", 110f, 4f, false),
                "Inland patrols remain gated until Ajax secures the cache, even when he reaches their sector.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "forest.a", 110f, 4f, true),
                "Inland patrols are available for optional exploration after the cache; they must not wait for an objective that ends the mission.");
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "river.b", 220f, 4f, true),
                "Downstream teams must not wake before their own sector.");
            Assert.IsTrue(Mission0101EncounterRules.IsPatrolEligible(
                "river.b", 224f, 4f, true));
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "unknown.patrol", 300f, 1f, true));
            Assert.IsFalse(Mission0101EncounterRules.IsPatrolEligible(
                "beach.a", float.NaN, 1f, true));
        }

        [UnityTest]
        public IEnumerator OpeningPatrolsKeepTheirRoutinesButPerceiveOnlyInsideTheirSector()
        {
            yield return StartRun();

            QuietLanding world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            FieldActor actor = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            CharacterController controller = actor.GetComponent<CharacterController>();

            Assert.AreEqual(0, world.PerceptivePatrolCount,
                "No BLACKTIDE patrol should acquire the player inside the opening recovery pocket.");
            if (world.PatrolNavigationAvailable)
            {
                Assert.AreEqual(world.AlivePatrolCount, world.ActivePatrolRoutineCount,
                    "All surviving patrol brains should keep their authored NavMesh routines running.");
            }

            var layout = JsonUtility.FromJson<World.LandingData>(
                Resources.Load<TextAsset>("Landing").text);
            for (int i = 0; i < 3; i++)
            {
                controller.enabled = false;
                actor.transform.position = layout.targets[i].Location + Vector3.up * .02f;
                controller.enabled = true;
                Physics.SyncTransforms();
                if (i == 1)
                {
                    WorldLootPickup medicalPickup = UnityEngine.Object.FindAnyObjectByType<WorldLootPickup>();
                    Assert.IsNotNull(medicalPickup);
                    medicalPickup.Interact(actor.gameObject);
                }
                world.Interact(actor.gameObject);
                Assert.AreEqual(i + 1, world.ActiveIndex,
                    "Canonical opening objective order must remain intact.");
                yield return null;
            }

            controller.enabled = false;
            actor.transform.position = new Vector3(-17f, .02f, 34f);
            controller.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.22f);

            Assert.AreEqual(1, world.PerceptivePatrolCount,
                "Only beach.c should enter perception at this position; other patrol groups remain staged.");
            Assert.AreEqual(world.AlivePatrolCount, world.ActivePatrolRoutineCount,
                "Enabling one encounter sector must not suspend the other patrol routines.");
        }

        [UnityTest]
        public IEnumerator CompletingMedkitObjectiveDoesNotGrantFreeHealing()
        {
            yield return StartRun();

            FieldActor actor = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            QuietLanding world = UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            var layout = JsonUtility.FromJson<World.LandingData>(
                Resources.Load<TextAsset>("Landing").text);
            CharacterController controller = actor.GetComponent<CharacterController>();

            controller.enabled = false;
            actor.transform.position = layout.targets[0].Location + Vector3.up * .02f;
            controller.enabled = true;
            world.Interact(actor.gameObject);
            Assert.AreEqual(1, world.ActiveIndex,
                "The radio objective must advance before testing medical recovery.");

            actor.Health.ApplyDamage(new DamageInfo(25f, actor.transform.position,
                Vector3.forward, null));
            float woundedHealth = actor.Health.CurrentHealth;
            Assert.Less(woundedHealth, actor.Health.MaximumHealth);

            controller.enabled = false;
            actor.transform.position = layout.targets[1].Location + Vector3.up * .02f;
            controller.enabled = true;
            world.Interact(actor.gameObject);

            Assert.AreEqual(1, world.ActiveIndex,
                "The find-medkit objective must not complete until the physical kit has been secured.");
            Assert.AreEqual(woundedHealth, actor.Health.CurrentHealth, .01f,
                "Approaching the medical cache must not automatically heal the player.");
            Assert.AreEqual(0, actor.Inventory.Count("field-medkit"));

            WorldLootPickup[] pickups = UnityEngine.Object.FindObjectsByType<WorldLootPickup>(
                FindObjectsSortMode.None);
            Assert.AreEqual(1, pickups.Length);
            Assert.IsTrue(pickups[0].gameObject.activeSelf,
                "The physical field kit must remain available when the objective is approached.");

            pickups[0].Interact(actor.gameObject);
            Assert.AreEqual(1, actor.Inventory.Count("field-medkit"));
            Assert.IsFalse(pickups[0].gameObject.activeSelf);

            world.Interact(actor.gameObject);
            Assert.AreEqual(2, world.ActiveIndex,
                "Securing the physical field kit completes the medical objective.");
            Assert.AreEqual(woundedHealth, actor.Health.CurrentHealth, .01f,
                "Collecting the kit does not consume it or heal automatically.");
        }

        [UnityTest] public IEnumerator HealthAndDeathRespawnAtCheckpoint()
        {
            yield return StartRun();
            var actor=GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            actor.Collect();var input=MobileInputService.Instance;
            int original = actor.Weapon.MagazineAmmo;
            int firedShots = 0;
            actor.Weapon.Fired += () => firedShots++;

            input.SetJump(true);
            input.SetFire(true);
            yield return new WaitForSeconds(.23f);

            Assert.IsTrue(input.JumpHeld,
                "The jump input should remain held during the weapon fire test.");
            Assert.IsTrue(input.FireHeld,
                "The fire input should remain held independently from jump.");
            Assert.Greater(firedShots, 0,
                "WeaponController must fire while the player is holding jump.");

            input.SetJump(false);
            Assert.IsTrue(input.FireHeld,
                "Releasing jump must not implicitly release the fire control.");
            yield return new WaitForSeconds(.12f);
            input.SetFire(false);

            Assert.Less(actor.Weapon.MagazineAmmo, original,
                "The weapon must consume ammunition while jump and fire are held.");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<EnemyCombatBrain>());
            AdventureSaveSystem.Instance.SetCheckpoint(actor.transform,"Chapter01","test.checkpoint");
            var destination=actor.transform.position;
            actor.Health.ApplyDamage(new DamageInfo(500,Vector3.zero,Vector3.forward,null));
            Assert.IsFalse(actor.Health.IsAlive);Assert.IsFalse(actor.Weapon.enabled);
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.IsTrue(actor.Health.IsAlive);Assert.IsTrue(actor.Weapon.enabled);
            Assert.Less(Vector3.Distance(destination,actor.transform.position),.4f);
        }
    }
}