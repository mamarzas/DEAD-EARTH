using System;
using DeadEarth.Combat;
using UnityEngine;

static class Program
{
    private static int assertions;
    static void Main()
    {
        VerifyGaitAndModifiers();
        VerifySuppression();
        VerifyEvidenceFusion();
        VerifyFlankTurn();
        VerifyFireTiming();
        VerifyBallistics();
        VerifyDirectionalSearch();
        VerifyRangeGeometry();
        VerifyIntentSanitization();
        VerifyCommitDeadline();
        Console.WriteLine($"Enemy tactical production math: PASS ({assertions} assertions)");
    }

    static void VerifyGaitAndModifiers()
    {
        Near(0f,EnemyLocomotionRules.GaitScale(EnemyGait.Idle),1e-5f,"idle gait");
        Near(1f,EnemyLocomotionRules.GaitScale(EnemyGait.Walk),1e-5f,"walk gait");
        Near(.72f,EnemyLocomotionRules.GaitScale(EnemyGait.Stalk),1e-5f,"stalk gait");
        Near(.80f,EnemyLocomotionRules.GaitScale(EnemyGait.Stalk,true),1e-5f,"peek stalk");
        Near(1.35f,EnemyLocomotionRules.GaitScale(EnemyGait.Advance),1e-5f,"advance gait");
        Near(1.55f,EnemyLocomotionRules.GaitScale(EnemyGait.Flank),1e-5f,"flank gait");
        Near(1.25f,EnemyLocomotionRules.GaitScale(EnemyGait.Retreat),1e-5f,"retreat gait");
        var m=EnemyLocomotionRules.Resolve(EnemyGait.Advance,true,true,true);
        Near(1.35f*.62f*.45f,m.SpeedScale,1e-5f,"combined speed");
        Near(.55f*.65f,m.AccelScale,1e-5f,"combined acceleration");
        Near(.70f,m.TurnScale,1e-5f,"leg turn");
        True(!m.AutoBraking,"advance braking disabled");
        True(!m.StrafeAllowed,"injury/suppression forbids strafe");
        True(!EnemyLocomotionRules.Resolve(EnemyGait.Walk,false,false,true).StrafeAllowed,"heavy role forbids strafe");
        Near(5.5f,EnemyLocomotionRules.BaseAcceleration(true),1e-5f,"heavy acceleration");
        Near(260f,EnemyLocomotionRules.BaseAngularSpeed(true),1e-5f,"heavy turn");
    }

    static void VerifySuppression()
    {
        Near(1f,EnemySuppressionRules.Intensity(1f,.35f),1e-5f,"suppression hold");
        Near(MathF.Exp(-.85f*.35f),EnemySuppressionRules.Intensity(1f,.70f),1e-5f,"suppression decay");
        Near(.25f,EnemySuppressionRules.Intensity(1f,.35f+MathF.Log(4f)/.85f),1e-5f,"suppression quarter-life");
        Near(.60f,EnemySuppressionRules.Combine(.60f,.45f),1e-5f,"weaker impact");
        Near(.80f,EnemySuppressionRules.Combine(.60f,.80f),1e-5f,"stronger impact");
        Near(1f,EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Head),1e-5f,"head initial");
        Near(.70f,EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Torso),1e-5f,"torso initial");
        Near(.45f,EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Arm),1e-5f,"arm initial");
        Near(.45f,EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Leg),1e-5f,"leg initial");
        Near(.55f,EnemySuppressionRules.InitialForRegion((EnemyHitRegion)(-1)),1e-5f,"unknown initial");
        Near(1f,EnemySuppressionRules.SpreadMultiplier(.249f),1e-5f,"low suppression spread");
        Near(1.25f,EnemySuppressionRules.SpreadMultiplier(.25f),1e-5f,"mid suppression spread");
        True(!EnemySuppressionRules.BlocksFlankAndStrafe(.5f),"threshold is strict at .50");
        True(EnemySuppressionRules.BlocksFlankAndStrafe(.5001f),"suppression blocks at >.50");
        Near(.4f,EnemySuppressionRules.CoverBias(.751f,true),1e-5f,"cover bias");
        Near(0f,EnemySuppressionRules.CoverBias(.9f,false),1e-5f,"no unavailable cover bias");
    }

    static void VerifyEvidenceFusion()
    {
        Near(.83f,EnemyEvidenceFusion.FuseVisualAudio(.8f,.6f,4f,2f),1e-5f,"visual/audio fused confidence");
        Near(.8f,EnemyEvidenceFusion.FuseVisualAudio(.8f,.6f,4.01f,1f),1e-5f,"distance gate");
        Near(.8f,EnemyEvidenceFusion.FuseVisualAudio(.8f,.6f,1f,2.01f),1e-5f,"time gate");
    }

    static void VerifyFlankTurn()
    {
        True(EnemyFlankRules.ShouldCancelOnTargetTurn(0f,40f,.1f,.8f,true),"visible target turn cancels flank");
        True(!EnemyFlankRules.ShouldCancelOnTargetTurn(0f,34.9f,.1f,.8f,true),"turn threshold is strict");
        True(!EnemyFlankRules.ShouldCancelOnTargetTurn(0f,45f,.8f,.1f,true),"turn away does not cancel");
        True(!EnemyFlankRules.ShouldCancelOnTargetTurn(0f,45f,.1f,.8f,false),"no target LOS means no cancellation");
        True(!EnemyFlankRules.ShouldCancelOnTargetTurn(0f,45f,.1f,.4f,true),"outside 100 degree cone does not cancel");
        True(!EnemyFlankRules.ShouldCancelOnTargetTurn(0f,45f,.1f,.8f,true,false),"Story does not cancel flank on target turn");
    }

    static void VerifyFireTiming()
    {
        True(!EnemyFirePhaseRules.CanSchedule(.049f),"tiny interval rejected");
        Near(0f,EnemyFirePhaseRules.EffectiveWindup(.48f,.04f,1f,false),1e-5f,"tiny interval windup");
        Near(.425f,EnemyFirePhaseRules.EffectiveWindup(.72f,.5f,1f,false),1e-5f,"85 percent cap");
        Near(.648f,EnemyFirePhaseRules.EffectiveWindup(.48f,1.2f,1f,true),1e-5f,"arm windup");
        Near(1.30f,EnemyFirePhaseRules.RecoverEnd(0f,1.2f,1.25f),1e-5f,"recovery end");
        True(!EnemyFirePhaseRules.CanFireAt(.47f,.48f,1.48f),"fire before due is rejected");
        True(EnemyFirePhaseRules.CanFireAt(.48f,.48f,1.48f),"fire at due is accepted");
        True(!EnemyFirePhaseRules.CanFireAt(1.48f,.48f,1.48f),"fire at recovery end is rejected");
        True(!EnemyFirePhaseRules.CanStartPostShotStrafe(1.09f,0f,1.10f,1.48f),"anchor delay not yet elapsed");
        True(EnemyFirePhaseRules.CanStartPostShotStrafe(1.10f,0f,1.10f,1.48f),"anchor delay becomes eligible inside recover");
        True(EnemyFirePhaseRules.CanStartPostShotStrafe(.48f,0f,.35f,1.48f),"flanker eligible on fire frame");
        True(!EnemyFirePhaseRules.CanStartPostShotStrafe(1.48f,0f,1.10f,1.48f),"strafe window closes at recover end");
    }

    static void VerifyBallistics()
    {
        var origin=Vector3.zero;
        var target=new Vector3(0f,0f,24f);
        var velocity=new Vector3(6f,0f,0f);
        var noLead=EnemyBallistics.LeadPoint(target,velocity,origin,false);
        Near(0f,noLead.x,1e-5f,"story lead disabled");
        var lead=EnemyBallistics.LeadPoint(target,velocity,origin,true);
        Near(1.2f,lead.x,.002f,"24m lead displacement");
        Near(1.1f,lead.y,1e-5f,"aim height");
        Near(24f,lead.z,1e-5f,"target depth");
        var capped=EnemyBallistics.LeadPoint(new Vector3(0f,0f,100f),velocity,origin,true);
        Near(1.68f,capped.x,1e-5f,"lead cap");
        var invalid=EnemyBallistics.LeadPoint(target,new Vector3(float.NaN,0f,0f),origin,true);
        Near(0f,invalid.x,1e-5f,"invalid velocity fallback");
    }

    static void VerifyDirectionalSearch()
    {
        var o=Vector3.zero; var v=new Vector3(1f,0f,0f);
        True(EnemySearchRules.TryGetDirectionalPoint(0,o,v,5.5f,out var p0),"forward point");
        True(EnemySearchRules.TryGetDirectionalPoint(1,o,v,5.5f,out var p1),"plus 70 point");
        True(EnemySearchRules.TryGetDirectionalPoint(2,o,v,5.5f,out var p2),"minus 70 point");
        True(EnemySearchRules.TryGetDirectionalPoint(3,o,v,5.5f,out var p3),"plus 140 point");
        True(EnemySearchRules.TryGetDirectionalPoint(4,o,v,5.5f,out var p4),"minus 140 point");
        Near(5.5f,p0.magnitude,1e-5f,"search radius");
        True(p1.z>0f&&p2.z<0f,"left/right 70 ordering");
        True(p3.z>0f&&p4.z<0f&&p3.z<p1.z&&p4.z>p2.z&&p3.x<0f&&p4.x<0f,"rear 140 ordering");
        True(!EnemySearchRules.TryGetDirectionalPoint(0,o,Vector3.zero,5.5f,out _),"zero velocity fallback");
        True(EnemySearchRules.RadiusScale(0f)>EnemySearchRules.RadiusScale(1f),"confidence narrows radius");
        True(EnemySearchRules.PauseScale(0f)<EnemySearchRules.PauseScale(1f),"confidence extends pause");
    }

    static void VerifyRangeGeometry()
    {
        Equal(EnemyCombatRangeBand.Critical,EnemyCombatGeometry.ClassifyBand(2.49f,11.5f,19f,.35f),"critical");
        Equal(EnemyCombatRangeBand.Close,EnemyCombatGeometry.ClassifyBand(2.5f,11.5f,19f,.35f),"close");
        Equal(EnemyCombatRangeBand.Effective,EnemyCombatGeometry.ClassifyBand(5.175f,11.5f,19f,.35f),"effective");
        Equal(EnemyCombatRangeBand.Extended,EnemyCombatGeometry.ClassifyBand(14.375f,11.5f,19f,.35f),"extended");
        Equal(EnemyCombatRangeBand.Beyond,EnemyCombatGeometry.ClassifyBand(19f,11.5f,19f,.35f),"beyond");
        Equal(EnemyCombatRangeBand.Beyond,EnemyCombatGeometry.ClassifyBand(10.5f,11.5f,10f,.35f),"attack range hard cap");
        Equal(EnemyCombatRangeBand.Effective,EnemyCombatGeometry.ClassifyBand(9.9f,11.5f,10f,.35f),"effective band capped by attack range");
        var observer=new Transform();
        Near(90f,EnemyCombatGeometry.RelativeYawDegrees(observer,new Vector3(1f,0f,0f)),1e-4f,"relative yaw");
    }

    static void VerifyIntentSanitization()
    {
        var intent=new EnemyMovementIntent(EnemyGait.Walk,new Vector2(float.NaN,2f),1.4f,
            float.PositiveInfinity,270f,EnemyFirePhase.Windup,float.NaN,
            new Vector2(float.PositiveInfinity,0f),false,false,false,false,false);
        Equal(Vector2.zero,intent.LocalPlanarVelocity,"finite velocity");
        Near(1f,intent.Speed01,1e-5f,"speed clamp");
        Near(0f,intent.TurnRateDegrees,1e-5f,"turn finite");
        Near(-90f,intent.AimYawDegrees,1e-5f,"yaw wrap");
        Near(0f,intent.HitSecondsRemaining,1e-5f,"hit finite");
        Equal(Vector2.zero,intent.HitDirectionLocal,"hit direction finite");
    }

    static void VerifyCommitDeadline()
    {
        var commit=new TacticalCommit(EnemyTacticalAction.Flank,Vector3.zero,2f,7.5f,18f);
        True(!commit.IsExpired(7.49f),"commit alive before deadline");
        True(commit.IsExpired(7.5f),"commit expires at deadline");
        var invalid=new TacticalCommit(EnemyTacticalAction.Flank,Vector3.zero,1f,float.NaN,5f);
        True(invalid.IsExpired(1.1f),"nonfinite deadline fails closed");
    }

    static void Near(float expected,float actual,float tolerance,string label)
    {
        assertions++;
        if(float.IsNaN(actual)||MathF.Abs(expected-actual)>tolerance)
            throw new Exception($"{label}: expected {expected}, actual {actual}, tolerance {tolerance}");
    }
    static void Equal<T>(T expected,T actual,string label) where T:notnull
    {
        assertions++;
        if(!expected.Equals(actual))throw new Exception($"{label}: expected {expected}, actual {actual}");
    }
    static void True(bool condition,string label)
    {
        assertions++;
        if(!condition)throw new Exception(label);
    }
}