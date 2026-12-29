using System;
using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>DSP-clock facade over the canonical DeadEarthAudioDirector voice pools.</summary>
    public static class NaisTemporalAudioScheduler
    {
        public static double MinimumLeadSeconds
        {
            get
            {
                AudioSettings.GetDSPBufferSize(out int length, out int count);
                int rate = Math.Max(1, AudioSettings.outputSampleRate);
                double bufferSeconds = Math.Max(1, length) / (double)rate;
                double buffers = Math.Max(1.5d, Math.Min(2.5d, Math.Max(1, count) * 0.5d));
                return Math.Max(0.01d, bufferSeconds * buffers);
            }
        }

        public static double SafeDspTime(double requested)
        {
            double now = AudioSettings.dspTime;
            if (!NaisTemporalMath.IsFinite(requested)) requested = now;
            return Math.Max(requested, now + MinimumLeadSeconds);
        }
        public static AudioSource ScheduleClip3D(AudioClip clip,Vector3 position,AudioBusId bus,
            float volume=1f,float minDistance=1f,float maxDistance=40f,
            AudioSoundProfile profile=AudioSoundProfile.Automatic,Transform sourceRoot=null,
            float pitch=1f,double targetDspTime=double.NaN)
        {
            if(!clip)return null;
            DeadEarthAudioDirector director=DeadEarthAudioDirector.EnsureInstance();
            if(!director)return null;
            return director.PlayScheduledClip3D(clip,SafeDspTime(targetDspTime),position,bus,
                volume,minDistance,maxDistance,profile,sourceRoot,pitch);
        }
        public static AudioSource ScheduleManifest3D(string id,Vector3 position,AudioBusId bus,
            float volume=1f,float minDistance=1f,float maxDistance=40f,
            AudioSoundProfile profile=AudioSoundProfile.Automatic,Transform sourceRoot=null,
            float pitch=1f,double targetDspTime=double.NaN)
        {
            if(string.IsNullOrWhiteSpace(id))return null;
            DeadEarthAudioDirector director=DeadEarthAudioDirector.EnsureInstance();
            if(!director)return null;
            return ScheduleClip3D(director.LoadManifestClip(id),position,bus,volume,minDistance,
                maxDistance,profile,sourceRoot,pitch,targetDspTime);
        }
        public static bool Cancel(AudioSource source,AudioClip clip,Transform owner)
        {
            DeadEarthAudioDirector director=DeadEarthAudioDirector.Instance;
            return director&&director.StopSource(source,clip,owner);
        }
    }
}