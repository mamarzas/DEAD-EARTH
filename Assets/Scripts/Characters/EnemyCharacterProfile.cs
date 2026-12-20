using System; using UnityEngine;
namespace DeadEarth.Characters {
 public enum EnemyCalloutKind { Suspicion, Contact, Wounded, Lost }
 [Serializable] public sealed class EnemyCharacterProfile {
 public string id,callSign,displayNameEn,displayNameFa,biographyEn,biographyFa,taskEn,taskFa,behaviorStyle,portraitResource;
        public bool isBoss;
 public float healthScale=1,damageScale=1,speedScale=1,sightScale=1,hearingScale=1,attackIntervalScale=1,spreadScale=1;
 public float coverBias,flankBias,advanceBias,retreatBias;
 public string suspiciousEn,suspiciousFa,contactEn,contactFa,woundedEn,woundedFa,lostEn,lostFa;
 public string DisplayName(bool fa)=>fa?(string.IsNullOrWhiteSpace(displayNameFa)?callSign:displayNameFa):(string.IsNullOrWhiteSpace(displayNameEn)?callSign:displayNameEn);
 public string Callout(EnemyCalloutKind k,bool fa)=>k switch {EnemyCalloutKind.Suspicion=>(fa?suspiciousFa:suspiciousEn),EnemyCalloutKind.Contact=>(fa?contactFa:contactEn),EnemyCalloutKind.Wounded=>(fa?woundedFa:woundedEn),EnemyCalloutKind.Lost=>(fa?lostFa:lostEn),_=>string.Empty};
 }
 [Serializable] public sealed class EnemyCharacterProfileBook {
 public int version=1; public EnemyCharacterProfile[] profiles=Array.Empty<EnemyCharacterProfile>();
 public static EnemyCharacterProfileBook Parse(string json){if(string.IsNullOrWhiteSpace(json))return new EnemyCharacterProfileBook();var b=JsonUtility.FromJson<EnemyCharacterProfileBook>(json);return b==null||b.profiles==null?new EnemyCharacterProfileBook():b;}
 public EnemyCharacterProfile Find(string id){if(string.IsNullOrWhiteSpace(id)||profiles==null)return null;for(int i=0;i<profiles.Length;i++)if(profiles[i]!=null&&profiles[i].id==id)return profiles[i];return null;}
 }

 public readonly struct EnemyCallout {
  public readonly string ProfileId,SpeakerEn,SpeakerFa,PortraitResource,TextEn,TextFa;
  public readonly Vector3 Position;
  public readonly float AudibleRange,Duration;
  public readonly EnemyCalloutKind Kind;
  public EnemyCallout(EnemyCharacterProfile p,EnemyCalloutKind k,Vector3 position,float range,float duration) {
   ProfileId=p!=null?p.id:string.Empty;SpeakerEn=p!=null?p.displayNameEn:"Blacktide";SpeakerFa=p!=null?p.displayNameFa:"بلک‌تاید";
   PortraitResource=p!=null?p.portraitResource:"Sentry";TextEn=p!=null?p.Callout(k,false):string.Empty;TextFa=p!=null?p.Callout(k,true):string.Empty;
   Position=position;AudibleRange=Mathf.Max(0,range);Duration=Mathf.Clamp(duration,1,5);Kind=k;
  }
 }
}