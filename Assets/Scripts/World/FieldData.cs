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

    public sealed class FieldAudio
    {
        readonly AudioSource music,weather,calls,effects;
        readonly AudioSource[] movement=new AudioSource[6];
        readonly Dictionary<string,int> lastTake=new Dictionary<string,int>();
        readonly Dictionary<string,string[]> banks=new Dictionary<string,string[]>();
        readonly HashSet<string> warnedMissingBanks=new HashSet<string>();
        int footVoice;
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
            for(int i=0;i<movement.Length;i++)movement[i]=root.AddComponent<AudioSource>();
            foreach(var key in new[]{"Dune","Wash","Brush","Shale","Plank","Harness","Brass"})
            {
                banks[key]=new[]{key+"1",key+"2",key+"3",key+"4"};
                lastTake[key]=-1;
            }
            UpdateVolume();
        }

        public void UpdateVolume()
        {
            var cfg=GameSettings.Current;
            music.volume=cfg.musicVolume*.65f;weather.volume=cfg.ambientVolume*.58f;
            calls.volume=cfg.voiceVolume;effects.volume=cfg.effectsVolume;
            foreach(var source in movement)source.volume=cfg.effectsVolume;
        }
        AudioClip Load(string path)
        {
            if (!cache.TryGetValue(path,out var clip)) cache[path]=clip=Resources.Load<AudioClip>("Audio/"+path);
            return clip;
        }
        public void Fx(string name) => effects.PlayOneShot(Load("SFX/"+name));
        public static string Ground(Vector3 p)
        {
            if(p.z<1.6f||(p.z<51&&p.x< -6.1f)||p.z>273)return "Wash";
            if(p.z>209&&p.z<239)return "Shale";
            if((p.z>70&&p.z<82&&Mathf.Abs(p.x-3)<2.4f)||(p.z>159&&p.z<171&&Mathf.Abs(p.x-8)<2.4f))return "Plank";
            return p.z<59?"Dune":"Brush";
        }
        void Variant(string group,float gain,float side)
        {
            int last=lastTake[group];
            int take=UnityEngine.Random.Range(0,last<0?4:3);
            if(last>=0&&take>=last)take++;
            lastTake[group]=take;
            AudioClip clip=Load("SFX/"+banks[group][take]);
            if (!clip)
            {
                string fallback=group=="Dune"||group=="Wash" ? "Sand" :
                    group=="Brush" ? "Leaves" :
                    group=="Shale"||group=="Plank" ? "Stone" :
                    group=="Harness" ? "Equip" : "Select";
                clip=Load("SFX/"+fallback);
                if (warnedMissingBanks.Add(group))
                    Debug.LogWarning("Missing DEAD-EARTH foley bank '"+group+"'; using legacy fallback '"+fallback+"'.");
            }
            if (!clip) return;
            var speaker=movement[footVoice++%movement.Length];
            speaker.pitch=UnityEngine.Random.Range(.942f,1.058f);
            speaker.panStereo=Mathf.Clamp(side,-1,1);
            speaker.PlayOneShot(clip,gain*UnityEngine.Random.Range(.87f,1f));
        }
        public void Case()=>Variant("Brass",.16f,.45f);
        public void Footfall(Vector3 point,float speed,bool quiet,float side,bool enemy=false)
        {
            float gain=quiet?.27f:speed>4.6f?.8f:speed>2.35f?.63f:.49f;
            Variant(Ground(point),enemy?.19f:gain,side);
            if(!enemy && !quiet && speed>2.35f && side>0)Variant("Harness",gain*.32f,-side);
        }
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
        public void Stop(){calls.Stop();VoiceEnd=0;Caption=Cue="";}
    }
}