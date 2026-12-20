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
        string settings,previousSettings;
        const string Options="dead_earth_settings_v1";

        [UnitySetUp] public IEnumerator Boot()
        {
            path=Path.Combine(Application.persistentDataPath,"adventure-save.json");
            backup=suffixes.Select(s=>File.Exists(path+s)?File.ReadAllBytes(path+s):null).ToArray();
            settings=PlayerPrefs.GetString(Options,"");PlayerPrefs.DeleteKey(Options);
            previousSettings=PlayerPrefs.GetString(Options+"_backup","");PlayerPrefs.DeleteKey(Options+"_backup");
            foreach(var s in suffixes)if(File.Exists(path+s))File.Delete(path+s);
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
            }
            if(settings!="")PlayerPrefs.SetString(Options,settings);else PlayerPrefs.DeleteKey(Options);
            if(previousSettings!="")PlayerPrefs.SetString(Options+"_backup",previousSettings);else PlayerPrefs.DeleteKey(Options+"_backup");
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
            for(int i=0;i<400&&GameFlowController.Instance.State!=GameFlowState.Intro;i++)yield return null;
            Assert.AreEqual("Chapter01",SceneManager.GetActiveScene().name);
            Assert.IsTrue(UnityEngine.Object.FindAnyObjectByType<QuietLanding>().WorldReady);
            Click("SKIP");yield return null;
            Assert.AreEqual(GameFlowState.Gameplay,GameFlowController.Instance.State);
        }
        [UnityTest] public IEnumerator OfflineMenuNeverCreatesSessionOrChangesTheSave()
        {
            string original=JsonUtility.ToJson(AdventureSaveSystem.Instance.Current);
            Click("ONLINE MULTIPLAYER");yield return null;
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Text>().Any(text=>text.text=="COMING SOON"));
            Click("MAIN MENU");yield return null;
            Assert.AreEqual(original,JsonUtility.ToJson(AdventureSaveSystem.Instance.Current));
            Assert.IsFalse(File.Exists(path));
        }
        [UnityTest] public IEnumerator SettingsRoundTripAfterReinitialization()
        {
            var settings=Settings.GameSettings.Current;
            settings.adsSensitivity=.33f;settings.lookSensitivity=1.42f;
            settings.voiceVolume=.62f;settings.ambientVolume=.12f;
            Settings.GameSettings.Save();Settings.GameSettings.Load();
            var current=Settings.GameSettings.Current;
            Assert.AreEqual(.33f,current.adsSensitivity,.001f);
            Assert.AreEqual(1.42f,current.lookSensitivity,.001f);
            Assert.AreEqual(.62f,current.voiceVolume,.001f);
            Assert.AreEqual(.12f,current.ambientVolume,.001f);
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