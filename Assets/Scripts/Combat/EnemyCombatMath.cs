using UnityEngine;

namespace DeadEarth.Combat
{
    public enum EnemyCombatRangeBand : byte { Critical=0, Close=1, Effective=2, Extended=3, Beyond=4 }
    public enum EnemyCommitPurpose : byte { None=0, Tactical=1, Search=2, PostShotStrafe=3 }

    public readonly struct TacticalCommit
    {
        public readonly EnemyTacticalAction Action;
        public readonly Vector3 Destination;
        public readonly float StartedAt, Deadline, MaxPathLength;
        public TacticalCommit(EnemyTacticalAction action,Vector3 destination,float startedAt,float deadline,float maxPathLength)
        { Action=action; Destination=destination; StartedAt=startedAt; Deadline=deadline; MaxPathLength=Mathf.Max(0f,maxPathLength); }
        public bool IsExpired(float now)=>float.IsNaN(now)||float.IsInfinity(now)||now>=Deadline;
    }

    public static class EnemyCombatGeometry
    {
        public static EnemyCombatRangeBand ClassifyBand(float distance,float idealRange,float attackRange,float agentRadius)
        {
            if(!Finite(distance)||distance<0f)return EnemyCombatRangeBand.Critical;
            float ideal=Mathf.Max(0.1f,Finite(idealRange)?idealRange:0.1f);
            float attack=Mathf.Max(ideal,Finite(attackRange)?attackRange:ideal);
            float critical=Mathf.Max(2.5f,Mathf.Max(0f,Finite(agentRadius)?agentRadius:0f)*4f);
            if(distance<critical)return EnemyCombatRangeBand.Critical;
            if(distance<ideal*0.45f)return EnemyCombatRangeBand.Close;
            if(distance<ideal*1.25f)return EnemyCombatRangeBand.Effective;
            if(distance<attack)return EnemyCombatRangeBand.Extended;
            return EnemyCombatRangeBand.Beyond;
        }
        public static float RelativeYawDegrees(Transform observer,Vector3 point)
        {
            if(!observer)return 0f;
            Vector3 d=point-observer.position; d.y=0f;
            if(d.sqrMagnitude<0.001f)return 0f;
            Vector3 local=observer.InverseTransformDirection(d.normalized);
            return Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-180f,180f);
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }

    public static class EnemyBallistics
    {
        public static Vector3 LeadPoint(Vector3 targetPosition,Vector3 targetVelocity,Vector3 origin,
            bool enabled,float maxLeadSeconds=0.28f,float projectileSpeed=120f)
        {
            Vector3 point=targetPosition+Vector3.up*1.1f;
            if(!enabled||!Finite(targetVelocity)||!Finite(origin))return point;
            float speed=Mathf.Max(0.01f,Finite(projectileSpeed)?projectileSpeed:120f);
            float cap=Mathf.Clamp(Finite(maxLeadSeconds)?maxLeadSeconds:0.28f,0f,0.28f);
            float t=Mathf.Clamp(Vector3.Distance(origin,point)/speed,0f,cap);
            return point+targetVelocity*t;
        }
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }

    public static class EnemySuppressionRules
    {
        public const float HoldSeconds=0.35f, DecayLambda=0.85f;
        public static float Intensity(float initial,float elapsed)
        {
            if(!Finite(initial)||!Finite(elapsed)||elapsed<0f)return 0f;
            return Mathf.Clamp01(Mathf.Clamp01(initial)*Mathf.Exp(-DecayLambda*Mathf.Max(0f,elapsed-HoldSeconds)));
        }
        public static float Combine(float remaining,float hitInitial)=>
            Mathf.Clamp01(Mathf.Max(Finite(remaining)?remaining:0f,Finite(hitInitial)?hitInitial:0f));
        public static float InitialForRegion(EnemyHitRegion region)
        {
            switch(region)
            {
                case EnemyHitRegion.Head:return 1f;
                case EnemyHitRegion.Torso:return 0.70f;
                case EnemyHitRegion.Arm:
                case EnemyHitRegion.Leg:return 0.45f;
                default:return 0.55f;
            }
        }
        public static float SpreadMultiplier(float intensity)=>intensity>=0.25f&&intensity<=0.50f?1.25f:1f;
        public static float CoverBias(float intensity,bool hasCover)=>hasCover&&intensity>0.75f?0.40f:0f;
        public static bool BlocksFlankAndStrafe(float intensity)=>intensity>0.50f;
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }

    public static class EnemyFirePhaseRules
    {
        public static bool CanSchedule(float interval)=>Finite(interval)&&interval>=0.05f;
        public static float EffectiveWindup(float windup,float interval,float roleMultiplier,bool armInjured)
        {
            if(!CanSchedule(interval))return 0f;
            float baseValue=Mathf.Max(0f,Finite(windup)?windup:0f);
            float role=Mathf.Clamp(Finite(roleMultiplier)?roleMultiplier:1f,0.1f,3f);
            return Mathf.Min(baseValue*role*(armInjured?1.35f:1f),interval*0.85f);
        }
        public static float RecoverEnd(float start,float interval,float effectiveWindup)=>
            start+Mathf.Max(interval,effectiveWindup+0.05f);
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }

    public static class EnemySearchRules
    {
        public static float RadiusScale(float confidence)=>Mathf.Lerp(1.35f,0.75f,Mathf.Clamp01(Finite(confidence)?confidence:0f));
        public static float PauseScale(float confidence)=>Mathf.Lerp(0.75f,1.40f,Mathf.Clamp01(Finite(confidence)?confidence:0f));
        public static bool TryGetDirectionalPoint(int index,Vector3 origin,Vector3 velocity,float radius,out Vector3 point)
        {
            point=origin;
            if(index<0||index>4||!Finite(origin)||!Finite(velocity)||velocity.sqrMagnitude<=0.16f||!Finite(radius)||radius<=0f)
                return false;
            Vector3 forward=velocity; forward.y=0f;
            if(forward.sqrMagnitude<=0.16f)return false;
            forward.Normalize();
            float angle=index==0?0f:index==1?70f*Mathf.Deg2Rad:index==2?-70f*Mathf.Deg2Rad:
                index==3?140f*Mathf.Deg2Rad:-140f*Mathf.Deg2Rad;
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            Vector3 rotated=new Vector3(forward.x*c-forward.z*s,0f,forward.x*s+forward.z*c);
            point=origin+rotated*radius;
            return true;
        }
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }
}