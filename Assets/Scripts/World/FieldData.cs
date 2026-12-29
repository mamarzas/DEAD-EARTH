using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Settings;
using DeadEarth.Audio;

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
        [Serializable] public class Patrol : Position { public string id,model;public float y,y2,x2,z2; }
        public string missionId, environment;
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
            public bool radio, captionOnly;
            public string Text => GameSettings.Current.language=="fa" ? name+": "+fa : speaker+": "+en;
        }
        public Line[] lines;
        public Line Get(string key) => lines == null || string.IsNullOrEmpty(key) ? null : Array.Find(lines, l => l != null && l.id == key);
    }

    public sealed class FieldAudio : IDisposable
    {
        readonly AudioSource music,weather,calls,effects;
        readonly string musicSessionToken = Guid.NewGuid().ToString("N");
        readonly AudioSource[] movement=new AudioSource[4];
        readonly Dictionary<string,AudioClip> cache=new Dictionary<string,AudioClip>();
        int footVoice, captionSerial;
        readonly RadioBook book;
        public string Caption { get; private set; }
        public string CaptionBody { get; private set; }
        public string Cue { get; private set; }
        private string speakerOverride, portraitOverride;
        private int calloutSerial;
        public string Speaker => !string.IsNullOrEmpty(speakerOverride) ? speakerOverride :
            book.Get(Cue)?.speaker.Replace("Dr. ","").Replace("General ","").Replace("Pilot","Airman");
        public string PortraitResource => !string.IsNullOrEmpty(portraitOverride) ? portraitOverride : Speaker;
        public float VoiceEnd { get; private set; }

        public FieldAudio(GameObject root, TextAsset collection)
        {
            DeadEarthAudioDirector.EnsureInstance();
            book = collection ? JsonUtility.FromJson<RadioBook>(collection.text) : null;
            if (book == null) book = new RadioBook();
            if (book.lines == null) book.lines = Array.Empty<RadioBook.Line>();
            for (int i = 0; i < book.lines.Length; i++)
            {
                RadioBook.Line line = book.lines[i];
                if (line != null && line.captionOnly)
                    DeadEarthAudioDirector.RegisterCaptionOnlyVoiceId(line.id);
            }
            Transform musicNode = new GameObject("Field_Music_Source").transform;
            musicNode.SetParent(root.transform, false);
            music = musicNode.gameObject.AddComponent<AudioSource>();
            Transform weatherNode = new GameObject("Field_Weather_Source").transform;
            weatherNode.SetParent(root.transform, false);
            weather = weatherNode.gameObject.AddComponent<AudioSource>();
            calls=root.AddComponent<AudioSource>(); effects=root.AddComponent<AudioSource>();
            for(int i=0;i<movement.Length;i++) movement[i]=root.AddComponent<AudioSource>();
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
            foreach(var source in movement) source.volume=cfg.sfxVolume;
            var director = DeadEarthAudioDirector.EnsureInstance();
            director.SetBusVolume(AudioBusId.MUSIC, cfg.musicVolume * 0.75f);
            director.SetBusVolume(AudioBusId.WATER, cfg.ambienceVolume);
            director.SetBusVolume(AudioBusId.WEATHER, cfg.ambienceVolume);
            director.SetBusVolume(AudioBusId.NATURE, cfg.ambienceVolume);
            director.SetBusVolume(AudioBusId.DIALOGUE, cfg.dialogueVolume);
            director.SetBusVolume(AudioBusId.RADIO, cfg.dialogueVolume);
            director.SetBusVolume(AudioBusId.FOOTSTEPS, cfg.sfxVolume);
            director.SetBusVolume(AudioBusId.WEAPONS, cfg.sfxVolume);
            director.SetBusVolume(AudioBusId.IMPACTS, cfg.sfxVolume);
            director.SetBusVolume(AudioBusId.INTERACTION, cfg.sfxVolume);
            director.SetBusVolume(AudioBusId.UI, cfg.sfxVolume);
        }
        AudioClip Load(string path)
        {
            if (!cache.TryGetValue(path,out var clip)) cache[path]=clip=Resources.Load<AudioClip>("Audio/"+path);
            return clip;
        }
        public void Fx(string name)
        {
            var director = DeadEarthAudioDirector.Instance;
            if (director) { director.PlayLegacySfx(name, effects); return; }
            AudioClip legacy = Load("SFX/" + name);
            if (legacy) effects.PlayOneShot(legacy);
        }

        public void FxAt(
            string name,
            Vector3 position,
            float maxDistance = 48f,
            Transform sourceRoot = null)
        {
            var director = DeadEarthAudioDirector.Instance;
            if (director && director.PlayLegacySfx3D(name, position, maxDistance, sourceRoot)) return;
            Fx(name);
        }
        public void Footfall(Vector3 point,float speed,bool quiet,float pan,bool enemy=false,Transform actor=null)
        {
            string surface = ResolveFootSurface(actor, point);
            var director = DeadEarthAudioDirector.Instance;
            if (director)
            {
                DeadEarthAudioDirector.FootMotionState motion = quiet
                    ? DeadEarthAudioDirector.FootMotionState.CrouchWalk
                    : speed > 4.6f ? DeadEarthAudioDirector.FootMotionState.Sprint
                    : speed > 2.35f ? DeadEarthAudioDirector.FootMotionState.Run
                    : DeadEarthAudioDirector.FootMotionState.Walk;
                director.PlayFootstep(point + Vector3.up * 0.06f, surface, motion, !enemy, actor);
                return;
            }

            // Compatibility fallback for scenes opened without the AudioForge library.
            string legacy = surface == "stone" || surface == "concrete" ? "Stone" :
                surface == "leaves_dry" || surface == "leaves_wet" || surface == "grass" ? "Leaves" : "Sand";
            AudioClip clip=Load("SFX/"+legacy);
            if(!clip) clip=Load("SFX/Select");
            if(!clip) return;
            float gain=enemy ? .19f : quiet ? .27f : speed>4.6f ? .8f : speed>2.35f ? .63f : .49f;
            AudioSource source=movement[footVoice++%movement.Length];
            source.pitch=UnityEngine.Random.Range(.942f,1.058f);
            source.panStereo=Mathf.Clamp(pan,-1f,1f);
            source.PlayOneShot(clip,gain*UnityEngine.Random.Range(.87f,1f));
        }

        private static string ResolveFootSurface(Transform actor, Vector3 point)
        {
            Vector3 origin = point + Vector3.up * 0.32f;
            float rayDistance = actor ? 1.35f : 2.5f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                string key = ((hit.collider.sharedMaterial ? hit.collider.sharedMaterial.name : "") + " " +
                    hit.collider.tag + " " + hit.collider.name).ToLowerInvariant();
                if (key.Contains("sand") || key.Contains("beach")) return "sand";
                if (key.Contains("mud") || key.Contains("wet soil") || key.Contains("wetsoil")) return "mud";
                if (key.Contains("grass")) return "grass";
                if (key.Contains("snow")) return "snow";
                if (key.Contains("wood") || key.Contains("timber")) return "wood";
                if (key.Contains("metal") || key.Contains("steel") || key.Contains("iron")) return "metal";
                if (key.Contains("concrete") || key.Contains("cement")) return "concrete";
                if (key.Contains("water")) return "shallow_water";
                if (key.Contains("cave")) return "cave";
                if (key.Contains("leaf") || key.Contains("leaves")) return "leaves_dry";
                if (key.Contains("stone") || key.Contains("rock") || key.Contains("basalt") ||
                    key.Contains("gravel") || key.Contains("wetbasalt")) return "stone";
                if (key.Contains("industrial") || key.Contains("factory")) return "industrial";
                if (key.Contains("soil") || key.Contains("dirt") || key.Contains("earth")) return "forest_soil";
            }
            return "forest_soil";
        }
        public void Score(string name,string ambience)
        {
            if (!music.clip || music.clip.name != name)
            {
                var director = DeadEarthAudioDirector.EnsureInstance();
                // The manifest owns loop policy, DSP start delay and transition time.
                // Session token makes repeated Score() calls idempotent after a one-shot ends.
                if (director) director.CrossFadeMusic(music, name, 9f, musicSessionToken);
                else
                {
                    music.clip = Load("Music/" + name);
                    if (music.clip)
                    {
                        music.loop = name != "Three_Impulses" &&
                            name != "Blacktide_Pressure";
                        music.volume = GameSettings.Current.musicVolume;
                        music.PlayScheduled(AudioSettings.dspTime + 0.85d);
                    }
                }
            }
            if (!weather.clip || weather.clip.name != ambience)
            {
                var director = DeadEarthAudioDirector.Instance;
                string ambienceId = ambience switch
                {
                    "Coast" => "w_breeze",
                    "Rotor" => "m_heli_loop",
                    "Jungle" => "n_forest_bed",
                    _ => string.Empty
                };
                bool routed = !string.IsNullOrEmpty(ambienceId) &&
                    director && director.CrossFadeLoop(weather, ambienceId,
                        ambience == "Jungle" ? AudioBusId.NATURE :
                        ambience == "Rotor" ? AudioBusId.MACHINERY : AudioBusId.WEATHER, 3f);
                if (!routed)
                {
                    AudioClip legacyAmbience = Load("Ambience/" + ambience);
                    if (director && legacyAmbience)
                        director.CrossFadeLoopClip(weather, legacyAmbience, AudioBusId.WEATHER, 2.5f);
                    else
                    {
                        weather.clip = legacyAmbience;
                        if (weather.clip) weather.Play();
                    }
                }
            }
        }
        public string Transcript(string key) => book.Get(key)?.Text ?? "";
        public void Say(string key)
        {
            var line=book.Get(key);
            if (line==null) return;
            speakerOverride = portraitOverride = null;
            Cue=key;
            Caption=line.Text;
            CaptionBody=GameSettings.Current.language=="fa"?line.fa:line.en;
            VoiceEnd=Time.unscaledTime+line.seconds+.37f;
            // Captions remain fully readable even when the approved Comms metadata
            // deliberately marks a line as text-only and no voice asset is shipped.
            if (!line.captionOnly)
            {
                var director = DeadEarthAudioDirector.Instance;
                if (director) director.PlayVoice(key, Vector3.zero, line.radio);
                else { calls.clip=Load("Voice/"+key); if (calls.clip) calls.Play(); }
            }
        }
        /// <summary>
        /// Presents a localized campaign announcement that is authored as text rather
        /// than as a recorded voice key. It uses the existing subtitle/caller lifetime
        /// so the HUD never creates a second dialogue presentation system.
        /// </summary>
        public void SayCaption(string text, float seconds = 4f, string speaker = "RADIO")
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            speakerOverride = string.IsNullOrWhiteSpace(speaker) ? "RADIO" : speaker;
            portraitOverride = null;
            Cue = "caption.radio." + captionSerial++;
            Caption = CaptionBody = text;
            VoiceEnd = Time.unscaledTime + Mathf.Clamp(seconds, 2.2f, 8f);
        }

        public void SayCallout(EnemyCallout callout)
        {
            bool persian = GameSettings.Current.language == "fa";
            string text = persian ? callout.TextFa : callout.TextEn;
            if (string.IsNullOrWhiteSpace(text)) return;
            Cue = "enemy." + callout.ProfileId + "." + callout.Kind + "." + calloutSerial++;
            speakerOverride = persian ? callout.SpeakerFa : callout.SpeakerEn;
            portraitOverride = callout.PortraitResource;
            Caption = speakerOverride + ": " + text;
            CaptionBody = text;
            VoiceEnd = Time.unscaledTime + callout.Duration;
            calls.Stop();
            var director = DeadEarthAudioDirector.Instance;
            if (director) director.PlayEnemyCallout3D(callout);
        }

        private void HandleSettingsChanged(GameSettingsData settings) => UpdateVolume();

        public void Dispose()
        {
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed -= HandleSettingsChanged;
            Stop();
        }

        public void Stop()
        {
            calls.Stop();
            // Music and ambience decks are reparented to DeadEarthAudioDirector.
            // Score() performs the next equal-power crossfade; hard-stopping here caused scene-edge cuts.
            foreach(var source in movement) source.Stop();
            VoiceEnd=0;
            Caption=CaptionBody=Cue="";
            speakerOverride=portraitOverride=null;
        }
    }
}