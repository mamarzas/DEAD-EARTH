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
using DeadEarth.Input;
using DeadEarth.UI;

namespace DeadEarth.Tests
{
    public class LandingIntegration
    {
        readonly string[] suffixes={"",".bak",".tmp"};
        string path;
        byte[][] backup;
        string settings;
        string settingsPath;
        byte[][] settingsBackup;
        const string Options="dead_earth_settings_v1";
        const string OpeningSeen="dead_earth_opening_v1";
        int openingSeenBackup;
        bool hadOpeningSeenBackup;

        [UnitySetUp] public IEnumerator Boot()
        {
            path=Path.Combine(Application.persistentDataPath,"adventure-save.json");
            backup=suffixes.Select(s=>File.Exists(path+s)?File.ReadAllBytes(path+s):null).ToArray();
            settings=PlayerPrefs.GetString(Options,"");PlayerPrefs.DeleteKey(Options);
            hadOpeningSeenBackup=PlayerPrefs.HasKey(OpeningSeen);
            openingSeenBackup=PlayerPrefs.GetInt(OpeningSeen,0);
            PlayerPrefs.SetInt(OpeningSeen,1);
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
            if(hadOpeningSeenBackup)PlayerPrefs.SetInt(OpeningSeen,openingSeenBackup);
            else PlayerPrefs.DeleteKey(OpeningSeen);
            PlayerPrefs.Save();
        }

        [UnityTest] public IEnumerator FirstLaunchOpeningCanBeSkippedAndReturnsToCommandMenu()
        {
            PlayerPrefs.SetInt(OpeningSeen,0);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.AreEqual(GameFlowState.Intro,GameFlowController.Instance.State,
                "A fresh local profile must enter the opening sequence.");
            var skip=UnityEngine.Object.FindObjectsByType<Button>()
                .FirstOrDefault(b=>b.name.Contains("SKIP") || b.name.Contains("رد کردن"));
            Assert.IsNotNull(skip,"The opening sequence must always expose a skip action.");
            skip.onClick.Invoke();
            for(int frame=0;frame<300 &&
                !UnityEngine.Object.FindObjectsByType<Button>().Any(b=>b.name.Contains("REPLAY OPENING"));frame++)
                yield return null;
            Assert.AreEqual(GameFlowState.MainMenu,GameFlowController.Instance.State);
            Assert.AreEqual(1,PlayerPrefs.GetInt(OpeningSeen,0));
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>()
                .Any(b=>b.name.Contains("DEPLOY") || b.name.Contains("اعزام") || b.name.Contains("عملیات")),
                "The existing command menu must be reachable after the intro.");
        }



        [UnityTest] public IEnumerator ReturningPlayerCanReplayTheOpeningWithoutChangingCampaignState()
        {
            Click("REPLAY OPENING");
            yield return null;
            Assert.AreEqual(GameFlowState.Intro,GameFlowController.Instance.State);
            var skip=UnityEngine.Object.FindObjectsByType<Button>()
                .First(b=>b.name.Contains("SKIP") || b.name.Contains("رد کردن"));
            skip.onClick.Invoke();
            for(int frame=0;frame<300 && GameFlowController.Instance.State!=GameFlowState.MainMenu;frame++)
                yield return null;
            Assert.AreEqual(GameFlowState.MainMenu,GameFlowController.Instance.State);
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>()
                .Any(b=>b.name.Contains("REPLAY OPENING")),
                "The replay action must return to the home command center.");
            Assert.IsFalse(AdventureSaveSystem.Instance.CanContinue,
                "Replaying the opening must not create or modify campaign progress.");
        }

        [UnityTest] public IEnumerator NewOperationOpensCanonMissionBriefingBeforeDeployment()
        {
            Click("DEPLOY / NEW OPERATION");
            yield return null;
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>()
                .Any(b=>b.name.Contains("DEPLOY AJAX") || b.name.Contains("اعزام آژاکس")),
                "A new operation must show the mission briefing before loading Chapter 01.");
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Text>()
                .Any(t=>t.text.Contains("01-01") || t.text.Contains("THE QUIET LANDING") || t.text.Contains("ساحل فرود")),
                "The briefing must identify the canonical opening mission.");
            var back=UnityEngine.Object.FindObjectsByType<Button>()
                .First(b=>b.name.Contains("BACK TO COMMAND") || b.name.Contains("بازگشت به فرماندهی"));
            back.onClick.Invoke();
            yield return null;
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Button>()
                .Any(b=>b.name.Contains("DEPLOY / NEW OPERATION")),
                "The briefing back action must return to the existing command menu.");
        }

        [UnityTest] public IEnumerator MainMenuBuildsTheProceduralCommandCenter()
        {
            var environment=UnityEngine.Object.FindAnyObjectByType<CommandCenterEnvironment>();
            Assert.IsNotNull(environment,"MainMenu must attach the procedural command center to its camera.");
            Assert.Greater(environment.GeneratedRendererCount,20,
                "The command center must build its room, operational displays and holographic table.");
            Assert.IsNotNull(environment.GetComponent<Camera>());
            yield return null;
        }

        static void Click(string name)
        {
            var button=UnityEngine.Object.FindObjectsByType<Button>().First(b=>b.name==name);
            button.onClick.Invoke();
        }
        static IEnumerator StartRun()
        {
            var operation=UnityEngine.Object.FindObjectsByType<Button>()
                .FirstOrDefault(b=>b.name.Contains("DEPLOY / NEW OPERATION") ||
                    b.name.Contains("اعزام") || b.name.Contains("عملیات"));
            Assert.IsNotNull(operation,"The command center must expose a new-operation action.");
            operation.onClick.Invoke();
            yield return null;

            var review=UnityEngine.Object.FindObjectsByType<Button>()
                .FirstOrDefault(b=>b.name.Contains("REVIEW NEW OPERATION") ||
                    b.name.Contains("بررسی عملیات جدید"));
            if(review)
            {
                review.onClick.Invoke();
                yield return null;
            }

            var deploy=UnityEngine.Object.FindObjectsByType<Button>()
                .FirstOrDefault(b=>b.name.Contains("DEPLOY AJAX") || b.name.Contains("اعزام آژاکس"));
            Assert.IsNotNull(deploy,"The mission briefing must expose Deploy Ajax.");
            deploy.onClick.Invoke();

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
        [UnityTest] public IEnumerator InteractionChoiceAndChapterProgress()
        {
            yield return StartRun();
            var player=GameObject.FindWithTag("Player");var run=UnityEngine.Object.FindAnyObjectByType<QuietLanding>();
            var def=JsonUtility.FromJson<World.LandingData>(Resources.Load<TextAsset>("Landing").text);
            for(int i=0;i<4;i++)
            {
                var cc=player.GetComponent<CharacterController>(); cc.enabled=false;
                player.transform.position=def.targets[i].Location+Vector3.up*.02f;cc.enabled=true;
                run.Interact(player);
                if(i==3)
                {
                    for(int k=0;k<14;k++)Click("+");
                    Click("RECONSTRUCT");Click("ARCHIVE");Click("A   /   TREAT THE PILOT");Click("CONFIRM");
                    Assert.IsTrue(AdventureSaveSystem.Instance.HasDiscoveredTrace("trace.coastal"));
                    Assert.AreEqual(1,AdventureSaveSystem.Instance.Current.campaignSurvivorsSaved);
                    Assert.IsFalse(CampaignDirector.Instance.ResolveChoice("choice.medkit",false));
                    Click("NEXT MISSION");
                }
                yield return null;
                Assert.AreEqual(i+1,run.ActiveIndex);
                Assert.IsFalse(CampaignDirector.Instance.CompleteObjective(def.targets[i].id));
            }
            Assert.AreEqual("01-02",CampaignDirector.Instance.CurrentMission.id);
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