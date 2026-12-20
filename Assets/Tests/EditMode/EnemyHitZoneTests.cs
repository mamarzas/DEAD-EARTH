using NUnit.Framework;using DeadEarth.Combat;using UnityEngine;
namespace DeadEarth.Tests{public sealed class EnemyHitZoneTests{GameObject actor;EnemyHitZone zone;
[SetUp]public void SetUp(){actor=new GameObject("Enemy hit zones");var c=actor.AddComponent<CapsuleCollider>();c.height=2;c.radius=.4f;c.center=Vector3.up;zone=actor.AddComponent<EnemyHitZone>();zone.Configure(null,c);}
[TearDown]public void TearDown(){if(actor)Object.DestroyImmediate(actor);}
[Test]public void UpperImpactIsHead()=>Assert.AreEqual(EnemyHitRegion.Head,zone.Classify(new Vector3(0,1.92f,0)));
[Test]public void CenterMassIsTorso()=>Assert.AreEqual(EnemyHitRegion.Torso,zone.Classify(new Vector3(0,1.02f,0)));
[Test]public void LowImpactIsLeg()=>Assert.AreEqual(EnemyHitRegion.Leg,zone.Classify(new Vector3(0,.2f,0)));
[Test]public void LateralImpactIsArm()=>Assert.AreEqual(EnemyHitRegion.Arm,zone.Classify(new Vector3(.29f,1.02f,0)));
}}