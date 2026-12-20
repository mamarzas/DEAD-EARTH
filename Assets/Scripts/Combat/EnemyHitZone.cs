using UnityEngine;
namespace DeadEarth.Combat {
 public enum EnemyHitRegion { Head,Torso,Arm,Leg }
 [DisallowMultipleComponent] public sealed class EnemyHitZone:MonoBehaviour {
 [SerializeField] float headMultiplier=1.65f,torsoMultiplier=1f,armMultiplier=.82f,legMultiplier=.78f;
 HealthComponent health; CapsuleCollider body; public EnemyHitRegion LastHitRegion{get;private set;}=EnemyHitRegion.Torso;
 public void Configure(HealthComponent owner,CapsuleCollider capsule){health=owner;body=capsule;}
 public EnemyHitRegion Classify(Vector3 point){var c=body?body:GetComponent<CapsuleCollider>();if(!c)return EnemyHitRegion.Torso;var p=transform.InverseTransformPoint(point);float h=Mathf.InverseLerp(c.center.y-c.height*.5f,c.center.y+c.height*.5f,p.y),side=Mathf.Abs(p.x-c.center.x);if(h>=.82f)return EnemyHitRegion.Head;if(h<=.27f)return EnemyHitRegion.Leg;if(h>=.34f&&h<=.78f&&side>=c.radius*.58f)return EnemyHitRegion.Arm;return EnemyHitRegion.Torso;}
 public void ApplyDamage(DamageInfo d){if(!health||!health.IsAlive||d.Amount<=0)return;LastHitRegion=Classify(d.Point);float m=LastHitRegion switch{EnemyHitRegion.Head=>headMultiplier,EnemyHitRegion.Arm=>armMultiplier,EnemyHitRegion.Leg=>legMultiplier,_=>torsoMultiplier};health.ApplyDamage(new DamageInfo(d.Amount*m,d.Point,d.Direction,d.Instigator));}
 }
}