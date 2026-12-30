using UnityEngine;

namespace DeadEarth.Combat
{
    public readonly struct WeaponMechanicalProfile
    {
        public readonly Vector3 LeftGrip, LeftGripEuler, ReloadGripOffset;
        public readonly string ActionNode, SecondaryActionNode, TriggerNode, MagazineNode;
        public readonly Vector3 ActionStroke, MagazineEjectOffset, MagazineEjectEuler;
        public readonly float ActionDuration, MagazineCommitPoint;
        public readonly bool DetachableMagazine, ExtendedBoltCycle, ShellByShell;

        public WeaponMechanicalProfile(Vector3 leftGrip, Vector3 leftGripEuler, Vector3 reloadGripOffset,
            string actionNode, string secondaryActionNode, string triggerNode, string magazineNode,
            Vector3 actionStroke, Vector3 magazineEjectOffset, Vector3 magazineEjectEuler,
            float actionDuration, float magazineCommitPoint, bool detachableMagazine,
            bool extendedBoltCycle, bool shellByShell)
        {
            LeftGrip = leftGrip; LeftGripEuler = leftGripEuler; ReloadGripOffset = reloadGripOffset;
            ActionNode = actionNode; SecondaryActionNode = secondaryActionNode;
            TriggerNode = triggerNode; MagazineNode = magazineNode;
            ActionStroke = actionStroke; MagazineEjectOffset = magazineEjectOffset;
            MagazineEjectEuler = magazineEjectEuler; ActionDuration = actionDuration;
            MagazineCommitPoint = magazineCommitPoint; DetachableMagazine = detachableMagazine;
            ExtendedBoltCycle = extendedBoltCycle; ShellByShell = shellByShell;
        }
    }

    /// <summary>
    /// Per-weapon procedural animation on imported independent GLB mesh nodes.
    /// Action, reload, aim, equip and idle channels are isolated below the recoil pivot.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class WeaponMechanicalAnimator : MonoBehaviour
    {
        private Transform presentationRoot, actionPivot, actionPart, secondaryActionPart;
        private Transform triggerPart, magazinePart, leftGripMarker;
        private WeaponMechanicalProfile profile;
        private Vector3 pivotBasePosition, pivotPosition, pivotVelocity, pivotEuler, pivotEulerVelocity;
        private Vector3 recoilPositionOffset, recoilPositionVelocity, recoilEulerOffset, recoilEulerVelocity;
        private Quaternion pivotBaseRotation;
        private bool recoilExternallyDriven;
        private Vector3 actionBasePosition, secondaryBasePosition, magazineBasePosition, gripBasePosition;
        private Quaternion actionBaseRotation, secondaryBaseRotation, triggerBaseRotation;
        private Quaternion magazineBaseRotation, gripBaseRotation;
        private float actionElapsed, actionDuration, triggerPulse, reloadProgress;
        private int reloadShellCount;
        private float aimWeight, aimVelocity, equipWeight, equipTarget = 1f;
        private float equipBlendSeconds = 0.35f, locomotionSpeed, phase;
        private bool actionActive, reloadActive;

        public WeaponMechanicalProfile Profile => profile;
        public Transform ActionRoot => actionPivot;
        public bool IsConfigured { get; private set; }

        public static WeaponMechanicalProfile ProfileFor(string weaponId)
        {
            // Imported models use muzzle-forward -Z. All grip points are in GLB metre space.
            switch (weaponId ?? string.Empty)
            {
                case "K9":
                    return new WeaponMechanicalProfile(new Vector3(-.035f,-.035f,.035f),
                        new Vector3(0,-8,-8), new Vector3(0,-.035f,.055f),
                        "slide",null,"trigger","magazine",new Vector3(0,0,.022f),
                        new Vector3(0,-.060f,.010f),new Vector3(6,0,-3),.095f,.80f,true,false,false);
                case "AR4":
                    return new WeaponMechanicalProfile(new Vector3(-.025f,-.033f,-.305f),Vector3.zero,
                        new Vector3(0,-.045f,.105f),"bolt","charging_handle","trigger","magazine",
                        new Vector3(0,0,.043f),new Vector3(0,-.105f,.012f),new Vector3(7,0,-2),
                        .085f,.82f,true,false,false);
                case "SentinelAR":
                    return new WeaponMechanicalProfile(new Vector3(-.025f,-.035f,-.355f),Vector3.zero,
                        new Vector3(0,-.048f,.11f),"bolt",null,"trigger","magazine",
                        new Vector3(0,0,.048f),new Vector3(0,-.112f,.014f),new Vector3(7,0,-2),
                        .09f,.82f,true,false,false);
                case "ViperSMG":
                    return new WeaponMechanicalProfile(new Vector3(-.025f,-.032f,-.205f),Vector3.zero,
                        new Vector3(0,-.04f,.085f),"bolt","charging_handle","trigger","magazine",
                        new Vector3(0,0,.032f),new Vector3(0,-.095f,.012f),new Vector3(7,0,-2),
                        .075f,.80f,true,false,false);
                case "Breach12":
                    return new WeaponMechanicalProfile(new Vector3(-.025f,-.038f,-.405f),Vector3.zero,
                        new Vector3(0,-.045f,.11f),"bolt",null,"trigger",null,
                        new Vector3(0,0,.047f),Vector3.zero,Vector3.zero,.12f,.86f,false,false,true);
                case "Longwatch":
                    return new WeaponMechanicalProfile(new Vector3(-.024f,-.038f,-.495f),Vector3.zero,
                        new Vector3(0,-.05f,.13f),"bolt",null,"trigger","magazine",
                        new Vector3(0,0,.068f),new Vector3(0,-.115f,.018f),new Vector3(9,0,-2),
                        .31f,.83f,true,true,false);
                default:
                    return new WeaponMechanicalProfile(new Vector3(-.02f,-.03f,-.2f),Vector3.zero,
                        new Vector3(0,-.04f,.08f),null,null,null,null,Vector3.zero,Vector3.zero,
                        Vector3.zero,.12f,.82f,false,false,false);
            }
        }

        public void Configure(Transform root, string weaponId, bool externalRecoil = false)
        {
            ResetParts();
            recoilExternallyDriven = externalRecoil;
            presentationRoot = root ? root : transform;
            profile = ProfileFor(weaponId);
            actionPivot = FindDirectChild(presentationRoot, "WeaponActionPivot");
            if (!actionPivot)
            {
                actionPivot = new GameObject("WeaponActionPivot").transform;
                actionPivot.SetParent(presentationRoot, false);
                for (int i = presentationRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = presentationRoot.GetChild(i);
                    if (child != actionPivot) child.SetParent(actionPivot, false);
                }
            }

            pivotBasePosition = actionPivot.localPosition;
            pivotPosition = actionPivot.localPosition;
            pivotBaseRotation = actionPivot.localRotation;
            pivotVelocity = pivotEuler = pivotEulerVelocity = Vector3.zero;
            recoilPositionOffset = recoilPositionVelocity = Vector3.zero;
            recoilEulerOffset = recoilEulerVelocity = Vector3.zero;
            actionPart = FindNode(actionPivot, profile.ActionNode);
            secondaryActionPart = FindNode(actionPivot, profile.SecondaryActionNode);
            triggerPart = FindNode(actionPivot, profile.TriggerNode);
            magazinePart = FindNode(actionPivot, profile.MagazineNode);
            leftGripMarker = FindDirectChild(actionPivot, "WeaponIK_LeftGrip");
            if (!leftGripMarker)
            {
                leftGripMarker = new GameObject("WeaponIK_LeftGrip").transform;
                leftGripMarker.SetParent(actionPivot, false);
            }

            if (actionPart) { actionBasePosition = actionPart.localPosition; actionBaseRotation = actionPart.localRotation; }
            if (secondaryActionPart) secondaryBasePosition = secondaryActionPart.localPosition;
            if (triggerPart) triggerBaseRotation = triggerPart.localRotation;
            if (magazinePart) { magazineBasePosition = magazinePart.localPosition; magazineBaseRotation = magazinePart.localRotation; }

            gripBasePosition = profile.LeftGrip;
            gripBaseRotation = Quaternion.Euler(profile.LeftGripEuler);
            leftGripMarker.localPosition = gripBasePosition;
            leftGripMarker.localRotation = gripBaseRotation;
            actionActive = reloadActive = false;
            reloadProgress = triggerPulse = aimWeight = aimVelocity = 0f;
            equipWeight = 0f; equipTarget = 1f;
            IsConfigured = true;
        }

        public void SetAiming(bool aiming)
        {
            aimWeight = Mathf.SmoothDamp(aimWeight, aiming ? 1f : 0f,
                ref aimVelocity, .10f, 12f, Time.deltaTime);
        }

        public void SetLocomotionSpeed(float speed) { locomotionSpeed = Mathf.Clamp(speed,0f,7.5f); }
        public void SetEquipTarget(float weight,float duration)
        {
            equipTarget = Mathf.Clamp01(weight);
            equipBlendSeconds = Mathf.Clamp(duration,.05f,1f);
        }

        public void OnShot(float roundsPerMinute, float recoilDegrees = 0f)
        {
            if (!IsConfigured || !actionPart || reloadActive) return;
            actionElapsed = 0f;
            float cadence = 60f / Mathf.Clamp(roundsPerMinute,60f,1200f);
            actionDuration = profile.ExtendedBoltCycle ? profile.ActionDuration :
                Mathf.Clamp(Mathf.Min(profile.ActionDuration,cadence*.9f),.055f,.16f);
            actionActive = true;
            triggerPulse = 1f;

            // Player recoil is driven by WeaponController's presentation pivot.
            // NPCs have no WeaponController, so this component applies the same
            // damped physical response locally from the enemy shot event.
            if (!recoilExternallyDriven)
            {
                float impulse = Mathf.Clamp(Mathf.Max(.25f,recoilDegrees),.25f,10f);
                recoilEulerVelocity += new Vector3(-impulse*27f,
                    Random.Range(-impulse,impulse)*1.8f,
                    Random.Range(-impulse,impulse)*.25f);
                recoilPositionVelocity += new Vector3(0f,impulse*.10f,-impulse*.82f);
            }
        }

        public void BeginReload(int shellCount = 0)
        {
            if (!IsConfigured) return;
            actionActive = false; reloadActive = true; reloadProgress = 0f;
            reloadShellCount = profile.ShellByShell ? Mathf.Clamp(shellCount, 1, 16) : 0;
            ApplyReloadPose();
        }

        public void SetReloadProgress(float progress, int shellCount = 0)
        {
            if (!reloadActive) return;
            if (profile.ShellByShell && shellCount > 0)
                reloadShellCount = Mathf.Clamp(shellCount, 1, 16);
            reloadProgress = Mathf.Clamp01(progress); ApplyReloadPose();
        }

        public void EndReload()
        {
            reloadProgress = 1f; ApplyReloadPose(); reloadActive = false; RestoreReloadParts();
        }

        public void CancelReload()
        {
            reloadActive = false; reloadProgress = 0f; RestoreReloadParts();
        }

        private void Update()
        {
            if (!IsConfigured || !actionPivot || Time.timeScale == 0f) return;
            float dt = Mathf.Max(.0001f,Time.deltaTime);
            phase += dt * (1.1f + locomotionSpeed * 1.65f);
            equipWeight = Mathf.MoveTowards(equipWeight,equipTarget,dt/Mathf.Max(.05f,equipBlendSeconds));
            triggerPulse = Mathf.MoveTowards(triggerPulse,0f,dt*10f);
            float breathing = Mathf.Sin(phase*.42f)*.22f;
            float moving = Mathf.Clamp01(locomotionSpeed/5f);

            Vector3 targetPosition = pivotBasePosition + Vector3.down*(.035f*(1f-equipWeight)) +
                Vector3.up*(breathing*.0015f) + Vector3.right*(Mathf.Sin(phase)*.0015f*moving);
            Vector3 targetEuler = new Vector3(Mathf.Lerp(-11f,-1.5f,aimWeight)+breathing,
                Mathf.Sin(phase*.5f)*(.35f+moving*.65f),Mathf.Sin(phase)*moving*.8f);
            pivotPosition = WeaponHandlingMath.StepSecondOrder(
                pivotPosition,targetPosition,ref pivotVelocity,5.2f,.92f,dt);
            pivotEuler = WeaponHandlingMath.StepSecondOrder(
                pivotEuler,targetEuler,ref pivotEulerVelocity,5.8f,.92f,dt);
            recoilPositionOffset = WeaponHandlingMath.StepSecondOrder(
                recoilPositionOffset,Vector3.zero,ref recoilPositionVelocity,5.4f,.74f,dt);
            recoilEulerOffset = WeaponHandlingMath.StepSecondOrder(
                recoilEulerOffset,Vector3.zero,ref recoilEulerVelocity,5.2f,.72f,dt);
            actionPivot.localPosition = pivotPosition + recoilPositionOffset;
            actionPivot.localRotation = pivotBaseRotation*Quaternion.Euler(pivotEuler+recoilEulerOffset);

            if (actionActive && !reloadActive) UpdateActionCycle(dt);
            if (triggerPart) triggerPart.localRotation =
                triggerBaseRotation*Quaternion.Euler(-6.5f*triggerPulse,0f,0f);
        }

        private void UpdateActionCycle(float dt)
        {
            actionElapsed += dt;
            float t = Mathf.Clamp01(actionElapsed/Mathf.Max(.01f,actionDuration));
            float weight = t<.36f ? WeaponHandlingMath.SmoothStep01(t/.36f) :
                1f-WeaponHandlingMath.SmoothStep01((t-.36f)/.64f);
            actionPart.localPosition = actionBasePosition+profile.ActionStroke*weight;
            if (secondaryActionPart)
                secondaryActionPart.localPosition = secondaryBasePosition+profile.ActionStroke*(weight*.84f);
            if (t>=1f) { actionActive=false; RestoreActionParts(); }
        }

        private void ApplyReloadPose()
        {
            float p=reloadProgress;
            float reach=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.04f,.30f,p));
            float returnGrip=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.70f,.96f,p));
            float gripWeight=reach*(1f-returnGrip);
            if (profile.ShellByShell)
            {
                // One repeatable loading-port hand cycle per shell; gameplay ammo
                // commits on the matching centisecond timeline marker.
                int count=Mathf.Max(1,reloadShellCount);
                float shellPhase=Mathf.Repeat(p*count,1f);
                float reachShell=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.08f,.34f,shellPhase));
                float recoverShell=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.68f,.94f,shellPhase));
                float insertPulse=reachShell*(1f-recoverShell);
                gripWeight=Mathf.Lerp(gripWeight,insertPulse*.92f,.85f);
            }
            if (leftGripMarker)
                leftGripMarker.localPosition=gripBasePosition+profile.ReloadGripOffset*gripWeight;

            if (magazinePart && profile.DetachableMagazine)
            {
                float eject=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.16f,.34f,p));
                float insert=WeaponHandlingMath.SmoothStep01(Mathf.InverseLerp(.64f,.82f,p));
                float outWeight=eject*(1f-insert);
                magazinePart.localPosition=magazineBasePosition+profile.MagazineEjectOffset*outWeight;
                magazinePart.localRotation=magazineBaseRotation*
                    Quaternion.Euler(profile.MagazineEjectEuler*outWeight);
            }

            if (actionPart && p>=.80f && p<=.97f)
            {
                float cycle=Mathf.InverseLerp(.80f,.97f,p);
                float stroke=cycle<.5f ? WeaponHandlingMath.SmoothStep01(cycle*2f) :
                    1f-WeaponHandlingMath.SmoothStep01((cycle-.5f)*2f);
                actionPart.localPosition=actionBasePosition+profile.ActionStroke*stroke;
                if (secondaryActionPart)
                    secondaryActionPart.localPosition=secondaryBasePosition+profile.ActionStroke*(stroke*.84f);
            }
        }

        private void RestoreReloadParts()
        {
            RestoreActionParts();
            if (magazinePart) { magazinePart.localPosition=magazineBasePosition; magazinePart.localRotation=magazineBaseRotation; }
            if (leftGripMarker) { leftGripMarker.localPosition=gripBasePosition; leftGripMarker.localRotation=gripBaseRotation; }
        }

        private void RestoreActionParts()
        {
            if (actionPart) { actionPart.localPosition=actionBasePosition; actionPart.localRotation=actionBaseRotation; }
            if (secondaryActionPart) secondaryActionPart.localPosition=secondaryBasePosition;
            if (triggerPart) triggerPart.localRotation=triggerBaseRotation;
        }

        private void RestorePivot()
        {
            if (!actionPivot) return;
            actionPivot.localPosition = pivotBasePosition;
            actionPivot.localRotation = pivotBaseRotation;
            pivotPosition = pivotBasePosition;
            pivotVelocity = pivotEuler = pivotEulerVelocity = Vector3.zero;
            recoilPositionOffset = recoilPositionVelocity = Vector3.zero;
            recoilEulerOffset = recoilEulerVelocity = Vector3.zero;
        }

        private void ResetParts()
        {
            RestorePivot();
            RestoreActionParts();
            RestoreReloadParts();
            actionActive=false; reloadActive=false; reloadShellCount=0; IsConfigured=false;
        }

        private static Transform FindDirectChild(Transform root,string name)
        {
            if (!root) return null;
            for (int i=0;i<root.childCount;i++) if (root.GetChild(i).name==name) return root.GetChild(i);
            return null;
        }

        private static Transform FindNode(Transform root,string name)
        {
            if (!root || string.IsNullOrWhiteSpace(name)) return null;
            string expected=Normalize(name);
            Transform[] children=root.GetComponentsInChildren<Transform>(true);
            for (int i=0;i<children.Length;i++)
                if (children[i] && Normalize(children[i].name)==expected) return children[i];
            return null;
        }

        private static string Normalize(string value) =>
            string.IsNullOrEmpty(value) ? string.Empty :
            value.Replace("_","").Replace("-","").Replace(" ","").ToLowerInvariant();

        private void OnDisable()
        {
            actionActive=false; reloadActive=false; reloadShellCount=0;
            RestorePivot();
            RestoreReloadParts();
        }

        private void OnDestroy()
        {
            RestorePivot();
            RestoreReloadParts();
        }
    }
}