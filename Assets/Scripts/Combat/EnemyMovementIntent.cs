using UnityEngine;

namespace DeadEarth.Combat
{
    public enum EnemyGait : byte { Idle=0, Walk=1, Stalk=2, Advance=3, Flank=4, Retreat=5 }
    public enum EnemyFirePhase : byte { None=0, Windup=1, Fire=2, Recover=3 }

    public readonly struct EnemyMovementIntent
    {
        public readonly EnemyGait Gait;
        public readonly Vector2 LocalPlanarVelocity;
        public readonly float Speed01, TurnRateDegrees, AimYawDegrees;
        public readonly EnemyFirePhase FirePhase;
        public readonly float HitSecondsRemaining;
        public readonly Vector2 HitDirectionLocal;
        public readonly bool ArmInjured, LegInjured, InCover, Peeking, Suppressed;

        public EnemyMovementIntent(EnemyGait gait, Vector2 localPlanarVelocity, float speed01,
            float turnRateDegrees, float aimYawDegrees, EnemyFirePhase firePhase,
            float hitSecondsRemaining, Vector2 hitDirectionLocal, bool armInjured,
            bool legInjured, bool inCover, bool peeking, bool suppressed)
        {
            Gait=gait;
            LocalPlanarVelocity=Finite(localPlanarVelocity)?localPlanarVelocity:Vector2.zero;
            Speed01=Finite(speed01)?Mathf.Clamp01(speed01):0f;
            TurnRateDegrees=Finite(turnRateDegrees)?turnRateDegrees:0f;
            AimYawDegrees=Finite(aimYawDegrees)?Mathf.Clamp(Mathf.DeltaAngle(0f,aimYawDegrees),-180f,180f):0f;
            FirePhase=firePhase;
            HitSecondsRemaining=Finite(hitSecondsRemaining)?Mathf.Max(0f,hitSecondsRemaining):0f;
            HitDirectionLocal=Finite(hitDirectionLocal)?Vector2.ClampMagnitude(hitDirectionLocal,1f):Vector2.zero;
            ArmInjured=armInjured; LegInjured=legInjured; InCover=inCover; Peeking=peeking; Suppressed=suppressed;
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        private static bool Finite(Vector2 v)=>Finite(v.x)&&Finite(v.y);
    }

    public readonly struct EnemyLocomotionModifiers
    {
        public readonly float SpeedScale, AccelScale, TurnScale;
        public readonly bool AutoBraking, StrafeAllowed;
        public EnemyLocomotionModifiers(float speed,float accel,float turn,bool braking,bool strafe)
        {
            SpeedScale=Mathf.Clamp(Finite(speed)?speed:1f,0.25f,1.75f);
            AccelScale=Mathf.Clamp(Finite(accel)?accel:1f,0.25f,1.75f);
            TurnScale=Mathf.Clamp(Finite(turn)?turn:1f,0.25f,1.75f);
            AutoBraking=braking; StrafeAllowed=strafe;
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }

    public static class EnemyLocomotionRules
    {
        public static float GaitScale(EnemyGait gait,bool peeking=false)
        {
            if(gait==EnemyGait.Stalk)return peeking?0.80f:0.72f;
            switch(gait)
            {
                case EnemyGait.Walk:return 1f;
                case EnemyGait.Advance:return 1.35f;
                case EnemyGait.Flank:return 1.55f;
                case EnemyGait.Retreat:return 1.25f;
                default:return 0f;
            }
        }
        public static EnemyLocomotionModifiers Resolve(EnemyGait gait,bool legInjured,
            bool suppressionAboveHalf,bool isHeavy,bool peeking=false)
        {
            float speed=GaitScale(gait,peeking)*(legInjured?0.62f:1f)*(suppressionAboveHalf?0.45f:1f);
            float accel=(legInjured?0.55f:1f)*(suppressionAboveHalf?0.65f:1f);
            float turn=legInjured?0.70f:1f;
            bool braking=gait!=EnemyGait.Advance&&gait!=EnemyGait.Flank;
            return new EnemyLocomotionModifiers(speed,accel,turn,braking,!isHeavy&&!legInjured&&!suppressionAboveHalf);
        }
        public static float BaseAcceleration(bool heavy)=>heavy?5.5f:7f;
        public static float BaseAngularSpeed(bool heavy)=>heavy?260f:320f;
    }
}