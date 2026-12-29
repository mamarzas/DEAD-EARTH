using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>Broad runtime archetypes. This is rig classification, not visual/AI recognition.</summary>
    public enum ActorSpecies
    {
        Auto = 0,
        Human = 1,
        Infected = 2,
        Quadruped = 3,
        Unknown = 4
    }

    /// <summary>Semantic landmarks shared by humanoid and quadruped rigs.</summary>
    public enum ActorBone
    {
        Pelvis, Spine, Chest, Neck, Head, Muzzle,
        LeftUpperArm, LeftLowerArm, LeftHand,
        RightUpperArm, RightLowerArm, RightHand,
        LeftThigh, LeftShin, LeftFoot,
        RightThigh, RightShin, RightFoot,
        FrontLeftThigh, FrontLeftShin, FrontLeftFoot,
        FrontRightThigh, FrontRightShin, FrontRightFoot,
        HindLeftThigh, HindLeftShin, HindLeftFoot,
        HindRightThigh, HindRightShin, HindRightFoot,
        TailBase, TailMid, TailTip,
        LeftEye, RightEye
    }

    /// <summary>
    /// Resolves an imported skeleton once, then exposes stable semantic bone slots.
    /// Supports Unity Humanoid avatars and common naming conventions on Generic/GLB rigs.
    /// It deliberately does not pretend to infer anatomy from mesh pixels.
    /// </summary>
    public sealed class ActorAnatomyRig
    {
        private sealed class SlotDefinition
        {
            public readonly ActorBone Bone;
            public readonly string[] Aliases;

            public SlotDefinition(ActorBone bone, params string[] aliases)
            {
                Bone = bone;
                Aliases = aliases;
            }
        }

        private static readonly SlotDefinition[] Definitions =
        {
            new SlotDefinition(ActorBone.Pelvis, "hips", "pelvis", "hip"),
            new SlotDefinition(ActorBone.Spine, "spine", "lowerback", "lumbar"),
            new SlotDefinition(ActorBone.Chest, "upperchest", "chest", "thorax", "spine02", "spine2", "spine3"),
            new SlotDefinition(ActorBone.Neck, "neck", "cervical"),
            new SlotDefinition(ActorBone.Head, "head", "skull"),
            new SlotDefinition(ActorBone.Muzzle, "muzzle", "snout", "nose"),
            new SlotDefinition(ActorBone.LeftEye, "lefteye", "eyeleft", "eyel", "eyeballleft", "lefteyeball"),
            new SlotDefinition(ActorBone.RightEye, "righteye", "eyeright", "eyer", "eyeballright", "righteyeball"),

            new SlotDefinition(ActorBone.LeftUpperArm, "leftupperarm", "upperarmleft", "lupperarm", "upperarml", "leftarm", "arml", "lefthumerus"),
            new SlotDefinition(ActorBone.LeftLowerArm, "leftlowerarm", "leftforearm", "lowerarmleft", "forearmleft", "llowerarm", "lforearm", "forearml", "lowerarml"),
            new SlotDefinition(ActorBone.LeftHand, "lefthand", "handleft", "lhand", "handl", "leftwrist", "wristl"),
            new SlotDefinition(ActorBone.RightUpperArm, "rightupperarm", "upperarmright", "rupperarm", "upperarmr", "rightarm", "armr", "righthumerus"),
            new SlotDefinition(ActorBone.RightLowerArm, "rightlowerarm", "rightforearm", "lowerarmright", "forearmright", "rlowerarm", "rforearm", "forearmr", "lowerarmr"),
            new SlotDefinition(ActorBone.RightHand, "righthand", "handright", "rhand", "handr", "rightwrist", "wristr"),

            new SlotDefinition(ActorBone.LeftThigh, "leftupleg", "leftupperleg", "leftthigh", "thighleft", "uplegleft", "lthigh", "thighl", "lupperleg", "upperlegl"),
            new SlotDefinition(ActorBone.LeftShin, "leftleg", "leftlowerleg", "leftcalf", "leftshin", "calfleft", "shinleft", "lcalf", "lshin", "calfl", "shinl"),
            new SlotDefinition(ActorBone.LeftFoot, "leftfoot", "footleft", "lfoot", "footl", "leftankle", "anklel"),
            new SlotDefinition(ActorBone.RightThigh, "rightupleg", "rightupperleg", "rightthigh", "thighright", "uplegright", "rthigh", "thighr", "rupperleg", "upperlegr"),
            new SlotDefinition(ActorBone.RightShin, "rightleg", "rightlowerleg", "rightcalf", "rightshin", "calfright", "shinright", "rcalf", "rshin", "calfr", "shinr"),
            new SlotDefinition(ActorBone.RightFoot, "rightfoot", "footright", "rfoot", "footr", "rightankle", "ankler"),

            new SlotDefinition(ActorBone.FrontLeftThigh, "frontleftupperleg", "leftfrontupperleg", "leftforeleg", "forelegleft", "frontleftleg", "leftfrontleg", "forelegl", "lforeleg", "flupperleg", "upperlegfl"),
            new SlotDefinition(ActorBone.FrontLeftShin, "frontleftlowerleg", "leftfrontlowerleg", "leftforecalf", "frontleftshin", "leftfrontshin", "foreleglowerl", "fllowerleg"),
            new SlotDefinition(ActorBone.FrontLeftFoot, "frontleftfoot", "leftfrontfoot", "leftforepaw", "forepawleft", "flpaw", "pawfl"),
            new SlotDefinition(ActorBone.FrontRightThigh, "frontrightupperleg", "rightfrontupperleg", "rightforeleg", "forelegright", "frontrightleg", "rightfrontleg", "forelegr", "rforeleg", "frupperleg", "upperlegfr"),
            new SlotDefinition(ActorBone.FrontRightShin, "frontrightlowerleg", "rightfrontlowerleg", "rightforecalf", "frontrightshin", "rightfrontshin", "foreleglowerr", "frrlowerleg"),
            new SlotDefinition(ActorBone.FrontRightFoot, "frontrightfoot", "rightfrontfoot", "rightforepaw", "forepawright", "frpaw", "pawfr"),
            new SlotDefinition(ActorBone.HindLeftThigh, "hindleftupperleg", "lefthindupperleg", "leftrearleg", "rearlegleft", "hindleftleg", "lefthindleg", "hindlegl", "backlegl", "hlupperleg", "upperleghl"),
            new SlotDefinition(ActorBone.HindLeftShin, "hindleftlowerleg", "lefthindlowerleg", "leftrearcalf", "hindleftshin", "hindleglowerl", "hllowerleg"),
            new SlotDefinition(ActorBone.HindLeftFoot, "hindleftfoot", "lefthindfoot", "leftrearpaw", "rearpawleft", "hlpaw", "pawhl"),
            new SlotDefinition(ActorBone.HindRightThigh, "hindrightupperleg", "righthindupperleg", "rightrearleg", "rearlegright", "hindrightleg", "righthindleg", "hindlegr", "backlegr", "hrupperleg", "upperleghr"),
            new SlotDefinition(ActorBone.HindRightShin, "hindrightlowerleg", "righthindlowerleg", "rightrearcalf", "hindrightshin", "hindleglowerr", "hrlowerleg"),
            new SlotDefinition(ActorBone.HindRightFoot, "hindrightfoot", "righthindfoot", "rightrearpaw", "rearpawright", "hrpaw", "pawhr"),

            new SlotDefinition(ActorBone.TailBase, "tailbase", "tailroot", "tail1", "tail"),
            new SlotDefinition(ActorBone.TailMid, "tailmid", "tailmiddle", "tail2"),
            new SlotDefinition(ActorBone.TailTip, "tailtip", "tailend", "tail3")
        };

        private readonly Dictionary<ActorBone, Transform> bones = new Dictionary<ActorBone, Transform>();
        private readonly List<Transform> fingerBones = new List<Transform>();

        public ActorSpecies Species { get; private set; } = ActorSpecies.Unknown;
        public float Completeness { get; private set; }
        public int MappedBoneCount => bones.Count;
        public IReadOnlyList<Transform> FingerBones => fingerBones;

        private ActorAnatomyRig() { }

        public Transform Get(ActorBone bone)
        {
            return bones.TryGetValue(bone, out Transform value) ? value : null;
        }

        public IEnumerable<KeyValuePair<ActorBone, Transform>> MappedBones => bones;

        public static ActorAnatomyRig Build(
            Transform skeletonRoot,
            Animator animator = null,
            ActorSpecies preferredSpecies = ActorSpecies.Auto,
            string identity = null)
        {
            var result = new ActorAnatomyRig();
            if (!skeletonRoot)
                return result;

            Transform searchRoot = skeletonRoot;
            if (animator && animator.isHuman)
                result.MapHumanoid(animator);

            Transform[] hierarchy = searchRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < Definitions.Length; i++)
            {
                SlotDefinition definition = Definitions[i];
                if (result.bones.ContainsKey(definition.Bone))
                    continue;

                Transform match = FindBestMatch(hierarchy, definition.Aliases);
                if (match)
                    result.bones.Add(definition.Bone, match);
            }

            // Ajax's committed GLB uses a verified reversed spine suffix order:
            // Hips -> Spine02 -> Spine01 -> Spine -> neck. For a Generic fallback,
            // correct these two semantic channels explicitly; other character rigs
            // continue using the shared alias table unchanged.
            if ((!animator || !animator.isHuman) &&
                (string.Equals(identity, "Ajax", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(identity, "AjaxRigged", StringComparison.OrdinalIgnoreCase)))
                result.MapAjaxGenericSpineChain(hierarchy);

            result.CollectFingerBones(hierarchy, animator);
            result.Species = DetectSpecies(skeletonRoot.name, identity, animator, result.bones);
            if (preferredSpecies != ActorSpecies.Auto && preferredSpecies != ActorSpecies.Unknown)
                result.Species = preferredSpecies;

            int expected = 17;
            int mappedCore = result.Species == ActorSpecies.Quadruped
                ? CountQuadrupedCore(result.bones)
                : CountHumanoidCore(result.bones);
            result.Completeness = expected == 0 ? 0f : Mathf.Clamp01(mappedCore / (float)expected);
            return result;
        }

        private void MapAjaxGenericSpineChain(Transform[] hierarchy)
        {
            Transform lowerSpine = null;
            Transform upperSpine = null;
            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform candidate = hierarchy[i];
                if (!candidate)
                    continue;

                if (candidate.name == "Spine02")
                    lowerSpine = candidate;
                else if (candidate.name == "Spine01")
                    upperSpine = candidate;
            }

            if (lowerSpine)
                bones[ActorBone.Spine] = lowerSpine;
            if (upperSpine)
                bones[ActorBone.Chest] = upperSpine;
        }

        private static int CountHumanoidCore(Dictionary<ActorBone, Transform> mapped)
        {
            ActorBone[] core =
            {
                ActorBone.Pelvis, ActorBone.Spine, ActorBone.Chest, ActorBone.Neck, ActorBone.Head,
                ActorBone.LeftUpperArm, ActorBone.LeftLowerArm, ActorBone.LeftHand,
                ActorBone.RightUpperArm, ActorBone.RightLowerArm, ActorBone.RightHand,
                ActorBone.LeftThigh, ActorBone.LeftShin, ActorBone.LeftFoot,
                ActorBone.RightThigh, ActorBone.RightShin, ActorBone.RightFoot
            };

            int count = 0;
            for (int i = 0; i < core.Length; i++)
                if (mapped.ContainsKey(core[i])) count++;
            return count;
        }

        private static int CountQuadrupedCore(Dictionary<ActorBone, Transform> mapped)
        {
            ActorBone[] core =
            {
                ActorBone.Pelvis, ActorBone.Spine, ActorBone.Chest, ActorBone.Neck, ActorBone.Head,
                ActorBone.FrontLeftThigh, ActorBone.FrontLeftShin, ActorBone.FrontLeftFoot,
                ActorBone.FrontRightThigh, ActorBone.FrontRightShin, ActorBone.FrontRightFoot,
                ActorBone.HindLeftThigh, ActorBone.HindLeftShin, ActorBone.HindLeftFoot,
                ActorBone.HindRightThigh, ActorBone.HindRightShin, ActorBone.HindRightFoot
            };

            int count = 0;
            for (int i = 0; i < core.Length; i++)
                if (mapped.ContainsKey(core[i])) count++;
            return count;
        }

        private void MapHumanoid(Animator animator)
        {
            MapHumanoidBone(animator, ActorBone.Pelvis, HumanBodyBones.Hips);
            MapHumanoidBone(animator, ActorBone.Spine, HumanBodyBones.Spine);
            MapHumanoidBone(animator, ActorBone.Chest, HumanBodyBones.Chest);
            if (!Get(ActorBone.Chest))
                MapHumanoidBone(animator, ActorBone.Chest, HumanBodyBones.UpperChest);
            MapHumanoidBone(animator, ActorBone.Neck, HumanBodyBones.Neck);
            MapHumanoidBone(animator, ActorBone.Head, HumanBodyBones.Head);
            MapHumanoidBone(animator, ActorBone.LeftEye, HumanBodyBones.LeftEye);
            MapHumanoidBone(animator, ActorBone.RightEye, HumanBodyBones.RightEye);
            MapHumanoidBone(animator, ActorBone.LeftUpperArm, HumanBodyBones.LeftUpperArm);
            MapHumanoidBone(animator, ActorBone.LeftLowerArm, HumanBodyBones.LeftLowerArm);
            MapHumanoidBone(animator, ActorBone.LeftHand, HumanBodyBones.LeftHand);
            MapHumanoidBone(animator, ActorBone.RightUpperArm, HumanBodyBones.RightUpperArm);
            MapHumanoidBone(animator, ActorBone.RightLowerArm, HumanBodyBones.RightLowerArm);
            MapHumanoidBone(animator, ActorBone.RightHand, HumanBodyBones.RightHand);
            MapHumanoidBone(animator, ActorBone.LeftThigh, HumanBodyBones.LeftUpperLeg);
            MapHumanoidBone(animator, ActorBone.LeftShin, HumanBodyBones.LeftLowerLeg);
            MapHumanoidBone(animator, ActorBone.LeftFoot, HumanBodyBones.LeftFoot);
            MapHumanoidBone(animator, ActorBone.RightThigh, HumanBodyBones.RightUpperLeg);
            MapHumanoidBone(animator, ActorBone.RightShin, HumanBodyBones.RightLowerLeg);
            MapHumanoidBone(animator, ActorBone.RightFoot, HumanBodyBones.RightFoot);
        }

        private void MapHumanoidBone(Animator animator, ActorBone slot, HumanBodyBones humanBone)
        {
            if (bones.ContainsKey(slot))
                return;

            Transform resolved = animator.GetBoneTransform(humanBone);
            if (resolved)
                bones.Add(slot, resolved);
        }

        private void CollectFingerBones(Transform[] hierarchy, Animator animator)
        {
            if (animator && animator.isHuman)
            {
                HumanBodyBones[] humanFingers =
                {
                    HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal,
                    HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
                    HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
                    HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
                    HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
                    HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal,
                    HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
                    HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
                    HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
                    HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal
                };

                for (int i = 0; i < humanFingers.Length; i++)
                {
                    Transform finger = animator.GetBoneTransform(humanFingers[i]);
                    if (finger && !fingerBones.Contains(finger))
                        fingerBones.Add(finger);
                }
            }

            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform candidate = hierarchy[i];
                if (!candidate || !LooksLikeFinger(candidate.name) || fingerBones.Contains(candidate))
                    continue;
                fingerBones.Add(candidate);
            }
        }

        private static Transform FindBestMatch(Transform[] hierarchy, string[] aliases)
        {
            Transform best = null;
            int bestScore = 0;
            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform candidate = hierarchy[i];
                if (!candidate)
                    continue;

                string normalized = Normalize(candidate.name);
                for (int a = 0; a < aliases.Length; a++)
                {
                    string alias = aliases[a];
                    int score = 0;
                    if (normalized == alias)
                        score = 1000 + alias.Length;
                    else if (normalized.EndsWith(alias, StringComparison.Ordinal))
                        score = 700 + alias.Length;
                    else if (normalized.Contains(alias))
                        score = 300 + alias.Length;

                    if (score > bestScore)
                    {
                        best = candidate;
                        bestScore = score;
                    }
                }
            }

            return best;
        }

        private static ActorSpecies DetectSpecies(
            string rootName,
            string identity,
            Animator animator,
            Dictionary<ActorBone, Transform> mapped)
        {
            bool hasFront =
                mapped.ContainsKey(ActorBone.FrontLeftThigh) ||
                mapped.ContainsKey(ActorBone.FrontRightThigh) ||
                mapped.ContainsKey(ActorBone.FrontLeftFoot) ||
                mapped.ContainsKey(ActorBone.FrontRightFoot);
            bool hasHind =
                mapped.ContainsKey(ActorBone.HindLeftThigh) ||
                mapped.ContainsKey(ActorBone.HindRightThigh) ||
                mapped.ContainsKey(ActorBone.HindLeftFoot) ||
                mapped.ContainsKey(ActorBone.HindRightFoot);

            string label = (rootName ?? string.Empty) + " " + (identity ?? string.Empty);
            string key = label.ToLowerInvariant();
            bool animalNamed = key.Contains("dog") || key.Contains("canine") ||
                key.Contains("wolf") || key.Contains("animal") || key.Contains("quadruped") ||
                key.Contains("beast") || key.Contains("k9");
            if (hasFront && hasHind || animalNamed)
                return ActorSpecies.Quadruped;

            bool infectedNamed = key.Contains("zombie") || key.Contains("infected") ||
                key.Contains("undead") || key.Contains("walker");
            if (infectedNamed)
                return ActorSpecies.Infected;

            if ((animator && animator.isHuman) ||
                mapped.ContainsKey(ActorBone.Pelvis) ||
                mapped.ContainsKey(ActorBone.Head))
                return ActorSpecies.Human;

            return ActorSpecies.Unknown;
        }

        private static bool LooksLikeFinger(string name)
        {
            string key = Normalize(name);
            bool digit = key.Contains("thumb") || key.Contains("index") ||
                key.Contains("middle") || key.Contains("ring") ||
                key.Contains("little") || key.Contains("pinky");
            bool numberedSegment = key.EndsWith("1", StringComparison.Ordinal) ||
                key.EndsWith("2", StringComparison.Ordinal) ||
                key.EndsWith("3", StringComparison.Ordinal);
            bool segment = key.Contains("proximal") || key.Contains("intermediate") ||
                key.Contains("distal") || key.Contains("finger") || numberedSegment;
            return digit && segment;
        }

        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = char.ToLowerInvariant(value[i]);
                if (char.IsLetterOrDigit(c))
                    builder.Append(c);
            }
            return builder.ToString();
        }

        public string BuildReport()
        {
            var builder = new StringBuilder(256);
            builder.Append("Species: ").Append(Species)
                .Append(" | mapped: ").Append(MappedBoneCount)
                .Append(" | fingers: ").Append(fingerBones.Count)
                .Append(" | completeness: ").Append((Completeness * 100f).ToString("0")).Append("%");

            foreach (KeyValuePair<ActorBone, Transform> pair in bones)
                builder.Append("\n  ").Append(pair.Key).Append(" -> ").Append(pair.Value ? pair.Value.name : "(missing)");

            if (fingerBones.Count == 0)
                builder.Append("\n  Finger articulation unavailable: no named finger joints were found.");

            return builder.ToString();
        }
    }
}