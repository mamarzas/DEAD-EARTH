using UnityEngine;

namespace DeadEarth.Combat
{
    public struct EnemyAnimatorRig
    {
        public Animator Animator;
        public RuntimeAnimatorController Controller;
        public uint ParameterMask, StateMask;
        public AnimatorCullingMode OriginalCullingMode;
    }

    public static class EnemyAnimatorBinding
    {
        private const uint Speed=1u<<0, Direction=1u<<1, AimYaw=1u<<2, Crouch=1u<<3,
            Fire=1u<<4, Dead=1u<<5, TurnRate=1u<<6, HitX=1u<<7, HitY=1u<<8,
            Suppression=1u<<9, InjuryLeg=1u<<10, InjuryArm=1u<<11;
        private static readonly int SpeedHash=Animator.StringToHash("Speed");
        private static readonly int DirectionHash=Animator.StringToHash("Direction");
        private static readonly int AimYawHash=Animator.StringToHash("AimYaw");
        private static readonly int CrouchHash=Animator.StringToHash("Crouch");
        private static readonly int FireHash=Animator.StringToHash("Fire");
        private static readonly int DeadHash=Animator.StringToHash("Dead");
        private static readonly int TurnRateHash=Animator.StringToHash("TurnRate");
        private static readonly int HitXHash=Animator.StringToHash("HitX");
        private static readonly int HitYHash=Animator.StringToHash("HitY");
        private static readonly int SuppressionHash=Animator.StringToHash("Suppression");
        private static readonly int InjuryLegHash=Animator.StringToHash("InjuryLeg");
        private static readonly int InjuryArmHash=Animator.StringToHash("InjuryArm");

        private const uint Look=1u<<0, Walk=1u<<1, Aim=1u<<2, Listen=1u<<3, Search=1u<<4,
            Stalk=1u<<5, Low=1u<<6, Hit=1u<<7, Fall=1u<<8, FireState=1u<<9,
            Run=1u<<10, Strafe=1u<<11, Reload=1u<<12, Land=1u<<13, Pickup=1u<<14,
            Use=1u<<15, Swap=1u<<16, Interact=1u<<17, CrouchState=1u<<18, Idle=1u<<19;

        public static EnemyAnimatorRig Cache(Animator animator)
        {
            EnemyAnimatorRig rig = new EnemyAnimatorRig
            {
                Animator = animator,
                Controller = animator ? animator.runtimeAnimatorController : null,
                OriginalCullingMode = animator ? animator.cullingMode : AnimatorCullingMode.AlwaysAnimate
            };
            if (!animator || !animator.runtimeAnimatorController) return rig;
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i=0;i<parameters.Length;i++)
            {
                AnimatorControllerParameter p=parameters[i];
                if (p.nameHash==SpeedHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=Speed;
                else if (p.nameHash==DirectionHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=Direction;
                else if (p.nameHash==AimYawHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=AimYaw;
                else if (p.nameHash==CrouchHash && p.type==AnimatorControllerParameterType.Bool) rig.ParameterMask|=Crouch;
                else if (p.nameHash==FireHash && p.type==AnimatorControllerParameterType.Trigger) rig.ParameterMask|=Fire;
                else if (p.nameHash==DeadHash && p.type==AnimatorControllerParameterType.Bool) rig.ParameterMask|=Dead;
                else if (p.nameHash==TurnRateHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=TurnRate;
                else if (p.nameHash==HitXHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=HitX;
                else if (p.nameHash==HitYHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=HitY;
                else if (p.nameHash==SuppressionHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=Suppression;
                else if (p.nameHash==InjuryLegHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=InjuryLeg;
                else if (p.nameHash==InjuryArmHash && p.type==AnimatorControllerParameterType.Float) rig.ParameterMask|=InjuryArm;
            }
            CacheState(animator,ref rig.StateMask,"Look",Look);
            CacheState(animator,ref rig.StateMask,"Walk",Walk);
            CacheState(animator,ref rig.StateMask,"Aim",Aim);
            CacheState(animator,ref rig.StateMask,"Listen",Listen);
            CacheState(animator,ref rig.StateMask,"Search",Search);
            CacheState(animator,ref rig.StateMask,"Stalk",Stalk);
            CacheState(animator,ref rig.StateMask,"Low",Low);
            CacheState(animator,ref rig.StateMask,"Hit",Hit);
            CacheState(animator,ref rig.StateMask,"Fall",Fall);
            CacheState(animator,ref rig.StateMask,"Fire",FireState);
            CacheState(animator,ref rig.StateMask,"Run",Run);
            CacheState(animator,ref rig.StateMask,"Strafe",Strafe);
            CacheState(animator,ref rig.StateMask,"Reload",Reload);
            CacheState(animator,ref rig.StateMask,"Land",Land);
            CacheState(animator,ref rig.StateMask,"Pickup",Pickup);
            CacheState(animator,ref rig.StateMask,"Use",Use);
            CacheState(animator,ref rig.StateMask,"Swap",Swap);
            CacheState(animator,ref rig.StateMask,"Interact",Interact);
            CacheState(animator,ref rig.StateMask,"Crouch",CrouchState);
            CacheState(animator,ref rig.StateMask,"Idle",Idle);
            return rig;
        }

        public static void Apply(ref EnemyAnimatorRig rig,EnemyMovementIntent intent,bool dead,float suppressionIntensity)
        {
            Animator a=rig.Animator;
            if(!a||!a.runtimeAnimatorController)return;
            uint m=rig.ParameterMask;
            if((m&Speed)!=0)a.SetFloat(SpeedHash,intent.Speed01);
            if((m&Direction)!=0)a.SetFloat(DirectionHash,
                intent.LocalPlanarVelocity.sqrMagnitude<0.0001f?0f:
                Mathf.Atan2(intent.LocalPlanarVelocity.x,intent.LocalPlanarVelocity.y)*Mathf.Rad2Deg);
            if((m&AimYaw)!=0)a.SetFloat(AimYawHash,intent.AimYawDegrees);
            if((m&Crouch)!=0)a.SetBool(CrouchHash,
                intent.Gait==EnemyGait.Stalk||(intent.InCover&&!intent.Peeking));
            if((m&Dead)!=0)a.SetBool(DeadHash,dead);
            if((m&TurnRate)!=0)a.SetFloat(TurnRateHash,intent.TurnRateDegrees);
            if((m&HitX)!=0)a.SetFloat(HitXHash,intent.HitDirectionLocal.x);
            if((m&HitY)!=0)a.SetFloat(HitYHash,intent.HitDirectionLocal.y);
            if((m&Suppression)!=0)a.SetFloat(SuppressionHash,Mathf.Clamp01(suppressionIntensity));
            if((m&InjuryLeg)!=0)a.SetFloat(InjuryLegHash,intent.LegInjured?1f:0f);
            if((m&InjuryArm)!=0)a.SetFloat(InjuryArmHash,intent.ArmInjured?1f:0f);
        }

        public static void TriggerFire(ref EnemyAnimatorRig rig)
        {
            if((rig.ParameterMask&Fire)!=0&&rig.Animator&&rig.Animator.runtimeAnimatorController)
                rig.Animator.SetTrigger(FireHash);
        }

        public static string ResolveState(uint mask,string requested)
        {
            if(string.IsNullOrEmpty(requested))requested="Look";
            if(requested=="Listen"||requested=="Search")
            {
                if(HasState(mask,requested))return requested;
                if(HasState(mask,"Listen"))return "Listen";
                if(HasState(mask,"Search"))return "Search";
                if(HasState(mask,"Idle"))return "Idle";
                return HasState(mask,"Walk")?"Walk":null;
            }
            if(requested=="Run"||requested=="Stalk"||requested=="Strafe")
            {
                if(HasState(mask,requested))return requested;
                if(HasState(mask,"Walk"))return "Walk";
                return HasState(mask,"Idle")?"Idle":null;
            }
            if(requested=="Fire")
            {
                if(HasState(mask,"Fire"))return "Fire";
                if(HasState(mask,"Aim"))return "Aim";
                return HasState(mask,"Idle")?"Idle":null;
            }
            if(requested=="Pickup")
            {
                if(HasState(mask,"Pickup"))return "Pickup";
                if(HasState(mask,"Use"))return "Use";
                if(HasState(mask,"Interact"))return "Interact";
                return HasState(mask,"Idle")?"Idle":null;
            }
            if(requested=="Swap"||requested=="Land")
            {
                if(HasState(mask,requested))return requested;
                if(HasState(mask,"Land"))return "Land";
                return HasState(mask,"Idle")?"Idle":null;
            }
            if(requested=="Low")
            {
                if(HasState(mask,"Low"))return "Low";
                if(HasState(mask,"Crouch"))return "Crouch";
                return HasState(mask,"Idle")?"Idle":null;
            }
            if(HasState(mask,requested))return requested;
            if(HasState(mask,"Idle"))return "Idle";
            return HasState(mask,"Walk")?"Walk":null;
        }

        public static string ResolveAnimationName(uint mask,uint parameterMask,EnemyMovementIntent intent,bool dead,
            bool suppressed,bool searching,bool suspicious,bool investigating,bool inCover,
            bool peeking,bool routinePaused,string routineAnimation)
        {
            if(dead)return HasState(mask,"Fall")?"Fall":"Idle";
            if(suppressed||intent.HitSecondsRemaining>0f)return HasState(mask,"Hit")?"Hit":"Idle";
            if(intent.FirePhase==EnemyFirePhase.Windup&&intent.Speed01<0.12f)return HasState(mask,"Aim")?"Aim":"Idle";
            if(intent.FirePhase==EnemyFirePhase.Fire)
                return (mask&FireState)!=0&&(parameterMask&Fire)==0?"Fire":"Aim";
            if(inCover&&!peeking)return intent.Speed01>0.12f?"Stalk":"Low";
            if(searching)return "Search";
            if((suspicious||investigating)&&intent.Speed01<=0.12f)return "Listen";
            if(intent.Speed01>0.12f)
            {
                switch(intent.Gait)
                {
                    case EnemyGait.Stalk:return "Stalk";
                    case EnemyGait.Flank:return "Strafe";
                    case EnemyGait.Retreat:
                    case EnemyGait.Advance:
                    case EnemyGait.Walk:return "Walk";
                }
            }
            if(routinePaused&&!string.IsNullOrEmpty(routineAnimation))return routineAnimation;
            return "Look";
        }

        private static bool HasState(uint m,string s)
        {
            switch(s)
            {
                case "Look":return (m&Look)!=0; case "Walk":return (m&Walk)!=0;
                case "Aim":return (m&Aim)!=0; case "Listen":return (m&Listen)!=0;
                case "Search":return (m&Search)!=0; case "Stalk":return (m&Stalk)!=0;
                case "Low":return (m&Low)!=0; case "Hit":return (m&Hit)!=0;
                case "Fall":return (m&Fall)!=0; case "Fire":return (m&FireState)!=0;
                case "Run":return (m&Run)!=0; case "Strafe":return (m&Strafe)!=0;
                case "Reload":return (m&Reload)!=0; case "Land":return (m&Land)!=0;
                case "Pickup":return (m&Pickup)!=0; case "Use":return (m&Use)!=0;
                case "Swap":return (m&Swap)!=0; case "Interact":return (m&Interact)!=0;
                case "Crouch":return (m&CrouchState)!=0; case "Idle":return (m&Idle)!=0;
                default:return false;
            }
        }
        private static void CacheState(Animator a,ref uint mask,string name,uint bit)
        { if(a.HasState(0,Animator.StringToHash(name)))mask|=bit; }
    }
}