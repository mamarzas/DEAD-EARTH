using NUnit.Framework;
using UnityEngine;
using DeadEarth.Combat;

namespace DeadEarth.Tests
{
    public sealed class WeaponHandlingMathTests
    {
        [TestCase(0.0166667f)]
        [TestCase(0.0333333f)]
        [TestCase(0.0083333f)]
        public void CriticalSpringConvergesAtCommonFrameSteps(float dt)
        {
            Vector3 x=new Vector3(.08f,-.04f,.02f),v=Vector3.zero;
            for(int i=0;i<240;i++) x=WeaponHandlingMath.StepSecondOrder(x,Vector3.zero,ref v,5f,1f,dt);
            Assert.IsTrue(WeaponHandlingMath.IsFinite(x));
            Assert.IsTrue(WeaponHandlingMath.IsFinite(v));
            Assert.Less(x.magnitude,.0005f);
            Assert.Less(v.magnitude,.005f);
        }

        [Test]
        public void UnderdampedSpringRemainsFiniteAndConverges()
        {
            Vector3 x=Vector3.one*.04f,v=Vector3.zero;
            for(int i=0;i<360;i++) x=WeaponHandlingMath.StepSecondOrder(x,Vector3.zero,ref v,7.5f,.72f,1f/60f);
            Assert.IsTrue(WeaponHandlingMath.IsFinite(x));
            Assert.IsTrue(WeaponHandlingMath.IsFinite(v));
            Assert.Less(x.magnitude,.0005f);
            Assert.Less(v.magnitude,.005f);
        }

        [Test]
        public void NonFiniteVelocityRecoversSafely()
        {
            Vector3 v=new Vector3(float.NaN,0f,0f);
            Vector3 result=WeaponHandlingMath.StepSecondOrder(Vector3.one,Vector3.right,ref v,6f,.8f,.016f);
            Assert.AreEqual(Vector3.right,result);
            Assert.AreEqual(Vector3.zero,v);
        }

        [Test]
        public void TwoBoneTargetIsClampedToReachableAnnulus()
        {
            Vector3 root=new Vector3(1f,2f,3f); bool clamped;
            Vector3 target=WeaponHandlingMath.ClampTwoBoneTarget(root,root+Vector3.forward*3f,.31f,.27f,.015f,out clamped);
            float d=Vector3.Distance(root,target);
            Assert.IsTrue(clamped);
            Assert.LessOrEqual(d,.31f+.27f-.015f+.0001f);
            Assert.GreaterOrEqual(d,Mathf.Abs(.31f-.27f)+.015f-.0001f);
        }

        [Test]
        public void FoldedLimbTargetAvoidsZeroDistanceSingularity()
        {
            bool clamped;
            Vector3 target=WeaponHandlingMath.ClampTwoBoneTarget(Vector3.zero,Vector3.one*.00001f,.31f,.27f,.01f,out clamped);
            Assert.IsTrue(clamped);
            Assert.Greater(target.magnitude,.049f);
        }

        [TestCase(1.234f,1.23f)]
        [TestCase(1.235f,1.24f)]
        [TestCase(-2f,0f)]
        public void TimelineUsesCentisecondGrid(float input,float expected)
        {
            Assert.AreEqual(expected,WeaponHandlingMath.QuantizeCentisecond(input),.0001f);
        }

        [Test]
        public void ProfilesMatchSixImportedWeaponsAndTheirUniqueMechanics()
        {
            Assert.AreEqual("slide",WeaponMechanicalAnimator.ProfileFor("K9").ActionNode);
            Assert.AreEqual("bolt",WeaponMechanicalAnimator.ProfileFor("AR4").ActionNode);
            Assert.AreEqual("charging_handle",WeaponMechanicalAnimator.ProfileFor("AR4").SecondaryActionNode);
            Assert.AreEqual("bolt",WeaponMechanicalAnimator.ProfileFor("SentinelAR").ActionNode);
            Assert.AreEqual("charging_handle",WeaponMechanicalAnimator.ProfileFor("ViperSMG").SecondaryActionNode);
            Assert.IsTrue(WeaponMechanicalAnimator.ProfileFor("Breach12").ShellByShell);
            Assert.IsFalse(WeaponMechanicalAnimator.ProfileFor("Breach12").DetachableMagazine);
            Assert.IsTrue(WeaponMechanicalAnimator.ProfileFor("Longwatch").ExtendedBoltCycle);
            string[] ids={"K9","AR4","SentinelAR","ViperSMG","Breach12","Longwatch"};
            for(int i=0;i<ids.Length;i++)
            {
                WeaponMechanicalProfile p=WeaponMechanicalAnimator.ProfileFor(ids[i]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(p.TriggerNode),ids[i]);
                Assert.Greater(p.ActionDuration,0f,ids[i]);
                Assert.Greater(p.MagazineCommitPoint,0f,ids[i]);
                Assert.Less(p.MagazineCommitPoint,1f,ids[i]);
                Assert.IsTrue(WeaponHandlingMath.IsFinite(p.LeftGrip),ids[i]);
            }
        }

        [Test]
        public void LimbChainMustBeConnectedAndHaveNonZeroSegments()
        {
            var root=new GameObject("RigRoot");
            var upper=new GameObject("LeftUpperArm").transform; upper.SetParent(root.transform,false);
            var lower=new GameObject("LeftLowerArm").transform; lower.SetParent(upper,false); lower.localPosition=Vector3.down*.25f;
            var hand=new GameObject("LeftHand").transform; hand.SetParent(lower,false); hand.localPosition=Vector3.down*.22f;
            Assert.IsTrue(WeaponHandlingMath.IsValidLimbChain(upper,lower,hand));
            Assert.IsFalse(WeaponHandlingMath.IsValidLimbChain(upper,hand,lower));
            Object.DestroyImmediate(root);
        }
    }
}