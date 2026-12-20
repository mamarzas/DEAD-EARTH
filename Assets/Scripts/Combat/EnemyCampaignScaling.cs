using UnityEngine;
namespace DeadEarth.Combat {
 public readonly struct EnemyCampaignTuning {
 public readonly float Health,Damage,Speed,Sight,Hearing,Memory,DetectionBuild,AttackInterval,Spread;
 public EnemyCampaignTuning(float h,float d,float s,float sight,float hearing,float memory,float detect,float interval,float spread){Health=h;Damage=d;Speed=s;Sight=sight;Hearing=hearing;Memory=memory;DetectionBuild=detect;AttackInterval=interval;Spread=spread;}
 }
 public static class EnemyCampaignScaling {
 static readonly EnemyCampaignTuning[] T={new(1,1,1,1,1,1,1,1,1),new(1.12f,1.07f,1.04f,1.03f,1.06f,1.08f,.96f,.98f,.98f),new(1.24f,1.14f,1.08f,1.06f,1.12f,1.16f,.92f,.95f,.96f),new(1.38f,1.22f,1.12f,1.09f,1.18f,1.24f,.88f,.92f,.93f),new(1.54f,1.30f,1.16f,1.12f,1.24f,1.32f,.84f,.89f,.90f)};
 public static EnemyCampaignTuning ForChapter(int c,bool boss=false){int i=Mathf.Clamp(c,1,T.Length)-1;var t=T[i];if(!boss)return t;float r=i*.035f;return new(t.Health*(2.35f+r),t.Damage*(1.32f+r*.35f),t.Speed*(1.1f+r*.3f),t.Sight*1.06f,t.Hearing*1.12f,t.Memory*1.25f,t.DetectionBuild*.78f,t.AttackInterval*.86f,t.Spread*.84f);}
 }
}