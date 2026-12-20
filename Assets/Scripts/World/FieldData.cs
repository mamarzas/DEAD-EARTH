using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.World
{
    [Serializable] public sealed class LandingData
    {
        [Serializable] public class Position
        {
            public float x,z;
            public Vector3 Location => new Vector3(x,0,z);
        }
        [Serializable] public class Site : Position { public float y, a, s, r, h; public string kind; }
        [Serializable] public class Task : Position { public string id,en,fa,model,action,command; }
        [Serializable] public class Patrol : Position { public string id,model;public float x2,z2; }
        public Site[] props;
        public Task[] targets;
        public Patrol[] enemies;
    }

    [Serializable] public sealed class RadioBook
    {
        [Serializable] public class Line
        {
            public string speaker,name,id,en,fa;
            public float seconds;
            public string Text => GameSettings.Current.language=="fa" ? name+": "+fa : speaker+": "+en;
        }
        public Line[] lines;
        public Line Get(string key) => Array.Find(lines,l=>l.id==key);
    }

    public sealed class FieldAudio : IDisposable
    {
        readonly AudioSource music,weather,calls,effects;
        readonly Dictionary<string,AudioClip> cache=new Dictionary<string,AudioClip>();
        readonly RadioBook book;
        public string Caption { get; private set; }
        public string Cue { get; private set; }
        public string Speaker => book.Get(Cue)?.speaker.Replace("Dr. ","").Replace("General ","").Replace("Pilot","Airman");
        public float VoiceEnd { get; private set; }

        public FieldAudio(GameObject root, TextAsset collection)
        {
            book=JsonUtility.FromJson<RadioBook>(collection.text);
            music=root.AddComponent<AudioSource>(); weather=root.AddComponent<AudioSource>();
            calls=root.AddComponent<AudioSource>(); effects=root.AddComponent<AudioSource>();
            music.loop=weather.loop=true;
            UpdateVolume();
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed += HandleSettingsChanged;
        }

        public void UpdateVolume()
        {
            var cfg=GameSettings.Current;
            music.volume=cfg.musicVolume*.65f;
            weather.volume=cfg.ambienceVolume*.5f;
            calls.volume=cfg.dialogueVolume;
            effects.volume=cfg.sfxVolume;
        }
        AudioClip Load(string path)
        {
            if (!cache.TryGetValue(path,out var clip)) cache[path]=clip=Resources.Load<AudioClip>("Audio/"+path);
            return clip;
        }
        public void Fx(string name) => effects.PlayOneShot(Load("SFX/"+name));
        public void Score(string name,string ambience)
        {
            if (!music.clip || music.clip.name!=name) { music.clip=Load("Music/"+name);music.Play(); }
            if (!weather.clip || weather.clip.name!=ambience) { weather.clip=Load("Ambience/"+ambience);weather.Play(); }
        }
        public string Transcript(string key) => book.Get(key)?.Text ?? "";
        public void Say(string key)
        {
            var line=book.Get(key);
            if (line==null) return;
            Cue=key;Caption=line.Text;VoiceEnd=Time.unscaledTime+line.seconds+.37f;
            calls.clip=Load("Voice/"+key); calls.Play();
        }
        private void HandleSettingsChanged(GameSettingsData settings) => UpdateVolume();

        public void Dispose()
        {
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed -= HandleSettingsChanged;
            Stop();
        }

        public void Stop(){calls.Stop();VoiceEnd=0;Caption=Cue="";}
    }
}