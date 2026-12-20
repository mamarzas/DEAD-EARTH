using System.Collections;
using System.IO;
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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
        static FieldPad CreatePointerPad(string name, Action<int, bool> route)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var pad = go.AddComponent<FieldPad>();
            pad.PointerPress = route;
            pad.VisualFeedback = false;
            return pad;
        }

        static PointerEventData Touch(int pointerId)
        {
            return new PointerEventData(EventSystem.current)
            {
                pointerId = pointerId,
                position = new Vector2(100f + pointerId, 120f)
            };
        }

        [UnityTest] public IEnumerator MultiTouchAimFireAndJumpRemainIndependent()
        {
            yield return StartRun();
            var input = MobileInputService.Instance;
            input.ResetInputs();

            var fire = CreatePointerPad("Test Fire Pad", input.SetFirePointer);
            var aim = CreatePointerPad("Test Aim Pad", input.SetAimPointer);
            var jump = CreatePointerPad("Test Jump Pad", input.SetJumpPointer);

            // Six independently owned touches: two on each hold action.
            fire.OnPointerDown(Touch(101));
            fire.OnPointerDown(Touch(102));
            aim.OnPointerDown(Touch(201));
            aim.OnPointerDown(Touch(202));
            jump.OnPointerDown(Touch(301));
            jump.OnPointerDown(Touch(302));

            Assert.IsTrue(input.FireHeld);
            Assert.IsTrue(input.AimHeld);
            Assert.IsTrue(input.JumpHeld);
            Assert.AreEqual(2, input.ActiveFirePointerCount);
            Assert.AreEqual(2, input.ActiveAimPointerCount);
            Assert.AreEqual(2, input.ActiveJumpPointerCount);

            // Releasing one finger from every action must not cancel the remaining fingers.
            fire.OnPointerUp(Touch(101));
            aim.OnPointerUp(Touch(201));
            jump.OnPointerUp(Touch(301));
            Assert.IsTrue(input.FireHeld);
            Assert.IsTrue(input.AimHeld);
            Assert.IsTrue(input.JumpHeld);
            Assert.AreEqual(1, input.ActiveFirePointerCount);
            Assert.AreEqual(1, input.ActiveAimPointerCount);
            Assert.AreEqual(1, input.ActiveJumpPointerCount);

            // A jump tap/release must never clear the still-held fire or aim actions.
            jump.OnPointerUp(Touch(302));
            Assert.IsFalse(input.JumpHeld);
            Assert.IsTrue(input.FireHeld);
            Assert.IsTrue(input.AimHeld);

            jump.OnPointerDown(Touch(303));
            Assert.IsTrue(input.JumpHeld);
            jump.OnPointerUp(Touch(303));
            aim.OnPointerUp(Touch(202));
            Assert.IsFalse(input.JumpHeld);
            Assert.IsFalse(input.AimHeld);
            Assert.IsTrue(input.FireHeld);

            fire.OnPointerUp(Touch(102));
            Assert.IsFalse(input.FireHeld);
            Assert.AreEqual(0, input.ActiveFirePointerCount);

            UnityEngine.Object.Destroy(fire.gameObject);
            UnityEngine.Object.Destroy(aim.gameObject);
            UnityEngine.Object.Destroy(jump.gameObject);
            input.ResetInputs();
            yield return null;
        }

        [UnityTest] public IEnumerator AutoFireContinuesWhileJumpIsPressedAndReleased()
        {
            yield return StartRun();
            var actor = GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            actor.Collect();

            WeaponDefinition automaticRifle = Resources.Load<WeaponDefinition>("Weapons/AR4");
            Assert.IsNotNull(automaticRifle);
            actor.Weapon.Configure(automaticRifle, Camera.main);

            var input = MobileInputService.Instance;
            input.ResetInputs();
            int shots = 0;
            actor.Weapon.Fired += () => shots++;
            var movement = actor.GetComponent<ThirdPersonExplorer>();
            bool jumpTriggered = false;
            movement.Jumped += () => jumpTriggered = true;

            input.SetFirePointer(411, true);
            input.SetAimPointer(412, true);
            yield return new WaitForSeconds(.16f);
            int beforeJump = shots;
            Assert.GreaterOrEqual(beforeJump, 1, "Holding the fire pointer should start the automatic weapon.");

            input.SetJumpPointer(413, true);
            yield return new WaitForSeconds(.22f);
            Assert.IsTrue(jumpTriggered, "The jump pointer should still trigger while aim and fire are held.");
            Assert.IsTrue(input.FireHeld);
            Assert.IsTrue(input.AimHeld);
            int whileJumping = shots;
            Assert.Greater(whileJumping, beforeJump,
                "Automatic fire should keep running during a jump.");

            input.SetJumpPointer(413, false);
            yield return new WaitForSeconds(.22f);
            Assert.IsTrue(input.FireHeld, "Releasing the jump finger must not release the fire finger.");
            Assert.IsTrue(input.AimHeld, "Releasing the jump finger must not release the aim finger.");
            Assert.Greater(shots, whileJumping,
                "Automatic fire should keep producing shots after the jump finger is released.");

            input.SetAimPointer(412, false);
            Assert.IsTrue(input.FireHeld, "Releasing aim must not release a separate fire pointer.");
            input.SetFirePointer(411, false);
            Assert.IsFalse(input.FireHeld);
            Assert.IsFalse(input.AimHeld);
            Assert.IsFalse(input.JumpHeld);
            input.ResetInputs();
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

        [UnityTest] public IEnumerator HealthAndDeathRespawnAtCheckpoint()
        {
            yield return StartRun();
            var actor=GameObject.FindWithTag("Player").GetComponent<FieldActor>();
            actor.Collect();var input=MobileInputService.Instance;
            int original=actor.Weapon.MagazineAmmo;input.SetFire(true);
            yield return new WaitForSeconds(.23f);input.SetFire(false);
            Assert.Less(actor.Weapon.MagazineAmmo,original);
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