using UnityEngine;
using UnityEngine.Animations.Rigging;
using DeadEarth.Combat;

namespace DeadEarth.Characters
{
    /// <summary>Runtime support-hand IK based on Unity Animation Rigging TwoBoneIK animation jobs.</summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class WeaponHandlingRig : MonoBehaviour
    {
        private Animator animator;
        private ActorAnatomyRig anatomy;
        private ActorEmbodiment embodiment;
        private RigBuilder rigBuilder;
        private Rig rig;
        private TwoBoneIKConstraint supportArm;
        private RigLayer rigLayer;
        private Transform rigRoot, gripTarget, elbowHint, activeGripMarker;
        private bool ownsRigBuilder;

        public bool IsReady { get; private set; }
        public string LastDiagnostic { get; private set; } = "Not initialized.";

        public bool Initialize(Animator targetAnimator,ActorAnatomyRig targetAnatomy,ActorEmbodiment targetEmbodiment)
        {
            CleanupRig();
            animator=targetAnimator; anatomy=targetAnatomy; embodiment=targetEmbodiment;
            if (!animator || !animator.runtimeAnimatorController || anatomy==null)
                return Fail("An Animator with a runtime controller and an anatomical rig are required.");

            Transform upper=anatomy.Get(ActorBone.LeftUpperArm);
            Transform lower=anatomy.Get(ActorBone.LeftLowerArm);
            Transform hand=anatomy.Get(ActorBone.LeftHand);
            if (!WeaponHandlingMath.IsValidLimbChain(upper,lower,hand))
                return Fail("Left upper-arm / forearm / hand chain is missing, disconnected or has zero segment length.");
            if (!upper.IsChildOf(animator.transform) || !lower.IsChildOf(animator.transform) ||
                !hand.IsChildOf(animator.transform))
                return Fail("Support-arm bones must be inside the Animator hierarchy.");

            rigRoot=new GameObject("DE_WeaponHandling_Rig").transform;
            rigRoot.SetParent(animator.transform,false);
            rig=rigRoot.gameObject.AddComponent<Rig>();

            Transform controls=new GameObject("Controls").transform; controls.SetParent(rigRoot,false);
            gripTarget=new GameObject("LeftHand_GripTarget").transform; gripTarget.SetParent(controls,false);
            elbowHint=new GameObject("LeftElbow_PoleVector").transform; elbowHint.SetParent(controls,false);

            Transform constraints=new GameObject("Constraints").transform; constraints.SetParent(rigRoot,false);
            supportArm=constraints.gameObject.AddComponent<TwoBoneIKConstraint>();
            TwoBoneIKConstraintData data=supportArm.data;
            data.root=upper; data.mid=lower; data.tip=hand;
            data.target=gripTarget; data.hint=elbowHint;
            data.targetPositionWeight=1f; data.targetRotationWeight=1f; data.hintWeight=1f;
            data.maintainTargetPositionOffset=false; data.maintainTargetRotationOffset=false;
            // No target is bound yet. Keep the constraint inert until a live weapon
            // grip marker is assigned; otherwise the hand would solve toward world zero.
            supportArm.data=data; supportArm.weight=0f; rig.weight=1f;

            rigBuilder=animator.GetComponent<RigBuilder>();
            if (!rigBuilder) { rigBuilder=animator.gameObject.AddComponent<RigBuilder>(); ownsRigBuilder=true; }
            rigLayer=new RigLayer(rig,true);
            rigBuilder.layers.Add(rigLayer);
            if (!rigBuilder.Build())
            {
                CleanupRig();
                return Fail("RigBuilder could not build the Animation Jobs graph for this skeleton.");
            }

            IsReady=true;
            LastDiagnostic="TwoBoneIK job built; left arm chain and elbow pole vector are valid.";
            return true;
        }

        public void BindWeapon(Transform actionRoot,string weaponId)
        {
            activeGripMarker=null;
            if (!IsReady || !actionRoot)
            {
                if (supportArm) supportArm.weight=0f;
                if (embodiment) embodiment.SetWeaponPoseOwned(false);
                return;
            }

            Transform marker=actionRoot.Find("WeaponIK_LeftGrip");
            if (!marker)
            {
                marker=new GameObject("WeaponIK_LeftGrip").transform;
                marker.SetParent(actionRoot,false);
            }
            WeaponMechanicalProfile profile=WeaponMechanicalAnimator.ProfileFor(weaponId);
            marker.localPosition=profile.LeftGrip;
            marker.localRotation=Quaternion.Euler(profile.LeftGripEuler);
            activeGripMarker=marker;
            if (supportArm) supportArm.weight=1f;
            if (embodiment) embodiment.SetWeaponPoseOwned(true);
            LastDiagnostic="TwoBoneIK bound to "+weaponId+"; target follows its animated weapon pivot.";
        }

        private void Update()
        {
            if (!IsReady || !activeGripMarker || !gripTarget || !elbowHint || !supportArm) return;
            Transform upper=anatomy.Get(ActorBone.LeftUpperArm);
            Transform lower=anatomy.Get(ActorBone.LeftLowerArm);
            Transform hand=anatomy.Get(ActorBone.LeftHand);
            if (!WeaponHandlingMath.IsValidLimbChain(upper,lower,hand))
            {
                supportArm.weight=0f;
                LastDiagnostic="IK safely disabled: anatomical chain became invalid.";
                if (embodiment) embodiment.SetWeaponPoseOwned(false);
                return;
            }

            float upperLength=Vector3.Distance(upper.position,lower.position);
            float lowerLength=Vector3.Distance(lower.position,hand.position);
            bool clamped;
            Vector3 reachable=WeaponHandlingMath.ClampTwoBoneTarget(
                upper.position,activeGripMarker.position,upperLength,lowerLength,.008f,out clamped);
            gripTarget.SetPositionAndRotation(reachable,activeGripMarker.rotation);

            Vector3 rootToTarget=reachable-upper.position;
            float distance=Mathf.Max(.0001f,rootToTarget.magnitude);
            Vector3 axis=rootToTarget/distance;
            Vector3 rootToElbow=lower.position-upper.position;
            Vector3 projected=upper.position+axis*Mathf.Clamp(Vector3.Dot(rootToElbow,axis),0f,distance);
            Vector3 pole=lower.position-projected;
            if (pole.sqrMagnitude<.0001f) pole=Vector3.Cross(axis,animator.transform.forward);
            if (pole.sqrMagnitude<.0001f) pole=Vector3.Cross(axis,animator.transform.right);
            pole.Normalize();
            elbowHint.position=projected+pole*Mathf.Max(.08f,Mathf.Min(upperLength,lowerLength)*.75f);
            elbowHint.rotation=upper.rotation;

            LastDiagnostic=clamped
                ? "TwoBoneIK active; grip target constrained to the limb's reachable annulus."
                : "TwoBoneIK active; grip target is within anatomical reach.";
        }

        public string BuildDiagnostics()
        {
            return !IsReady ? "Weapon IK unavailable: "+LastDiagnostic :
                LastDiagnostic+"\nAnimator: "+animator.name+
                "\nRigBuilder layers: "+(rigBuilder?rigBuilder.layers.Count:0)+
                "\nGrip marker: "+(activeGripMarker?activeGripMarker.name:"not bound");
        }

        private bool Fail(string reason) { IsReady=false; LastDiagnostic=reason; return false; }

        private void CleanupRig()
        {
            if (embodiment) embodiment.SetWeaponPoseOwned(false);
            if (rigBuilder && rigLayer!=null)
            {
                rigBuilder.layers.Remove(rigLayer);
                if (ownsRigBuilder) rigBuilder.Clear();
                else rigBuilder.Build();
            }
            if (rigRoot) Destroy(rigRoot.gameObject);
            if (rigBuilder && ownsRigBuilder) Destroy(rigBuilder);
            animator=null; anatomy=null; embodiment=null; rigBuilder=null; rig=null;
            supportArm=null; rigLayer=null; rigRoot=null; gripTarget=null; elbowHint=null;
            activeGripMarker=null; ownsRigBuilder=false; IsReady=false;
        }

        private void OnDisable()
        {
            if (supportArm) supportArm.weight=0f;
            if (embodiment) embodiment.SetWeaponPoseOwned(false);
        }

        private void OnEnable()
        {
            if (supportArm && activeGripMarker)
            {
                supportArm.weight=1f;
                if (embodiment) embodiment.SetWeaponPoseOwned(true);
            }
        }

        private void OnDestroy() { CleanupRig(); }
    }
}