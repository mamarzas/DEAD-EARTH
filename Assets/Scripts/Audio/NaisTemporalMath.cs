using System;
using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>Gameplay time is centisecond-quantized; DSP timestamps retain sample precision.</summary>
    public static class NaisTemporalMath
    {
        public const double CentisecondSeconds=0.01d;
        public static bool IsFinite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool IsFinite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
        public static float QuantizeSeconds(float seconds)
        {
            if(!IsFinite(seconds)||seconds<=0f)return 0f;
            return Mathf.Round(seconds*100f)*0.01f;
        }
        public static bool CrossedPhase(float previous,float current,float marker)
        {
            if(!IsFinite(previous)||!IsFinite(current)||!IsFinite(marker)||current<previous)return false;
            float m=Mathf.Repeat(marker,1f);
            float crossing=Mathf.Floor(previous)+m;
            if(crossing<=previous+0.000001f)crossing+=1f;
            return crossing<=current+0.000001f;
        }
        public static bool TryPredictMarkerDspTime(float normalized,float rate,float marker,double now,out double target)
        {
            target=0d;
            if(!IsFinite(normalized)||!IsFinite(rate)||!IsFinite(marker)||!IsFinite(now)||Mathf.Abs(rate)<0.0001f)return false;
            float phase=Mathf.Repeat(normalized,1f),m=Mathf.Repeat(marker,1f);
            float distance=rate>0f?Mathf.Repeat(m-phase,1f):-Mathf.Repeat(phase-m,1f);
            target=now+Math.Abs(distance/rate);
            return IsFinite(target);
        }

        /// <summary>
        /// Predicts a marker on a one-shot clip. Unlike TryPredictMarkerDspTime, this
        /// never wraps a marker that has already passed to the next loop iteration.
        /// Rate is normalized clip phase per DSP second, not per scaled game second.
        /// </summary>
        public static bool TryPredictOneShotMarkerDspTime(
            float normalized, float rate, float marker, double now, out double target)
        {
            target = 0d;
            if (!IsFinite(normalized) || !IsFinite(rate) || !IsFinite(marker) ||
                !IsFinite(now) || rate <= 0.0001f)
                return false;

            float phase = Mathf.Clamp01(normalized);
            float markerPhase = Mathf.Clamp01(marker);
            float remainingPhase = Mathf.Max(0f, markerPhase - phase);
            target = now + (double)remainingPhase / rate;
            return IsFinite(target);
        }
    }
}