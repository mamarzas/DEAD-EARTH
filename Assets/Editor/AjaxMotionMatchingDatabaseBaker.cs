#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadEarth.Characters;
using DeadEarth.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Samples only the pinned, imported Humanoid animation clips against the
    /// staged AjaxRigged Avatar and writes an offline Motion Matching feature asset.
    /// No source clips or active player prefab are modified.
    /// </summary>
    public static class AjaxMotionMatchingDatabaseBaker
    {
        private const string CandidatePrefabPath =
            "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string AnimationFbxPath =
            "Assets/ArtSource/Animations/Quaternius/UAL1_Standard.fbx";
        private const string ControllerPath = "Assets/Animations/AjaxProduction.controller";
        private const string DatabasePath =
            "Assets/Animations/MotionMatching/AjaxMotionMatchingDatabase.asset";
        private const float SampleRate = 30f;
        private const int MaximumSamples = 20000;
        private const float MinimumScale = 0.025f;

        private static readonly HumanBodyBones[] CandidatePoseBones =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Chest,
            HumanBodyBones.UpperChest,
            HumanBodyBones.Neck,
            HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot
        };

        private sealed class ClipBake
        {
            public AnimationClip Clip;
            public string StateName;
            public int ActionTag;
            public float ReferenceSpeed;
            public int FirstSample;
            public int SampleCount;
            public Vector3 Direction;
            public int LeftFootFeatureOffset;
            public int RightFootFeatureOffset;
        }

        public static bool LastBuildSucceeded { get; private set; }
        public static int LastClipCount { get; private set; }
        public static int LastSampleCount { get; private set; }

        [MenuItem("DEAD-EARTH/Characters/Bake Ajax Motion Matching Database")]
        public static void BakeForAjaxCandidate()
        {
            LastBuildSucceeded = false;
            LastClipCount = 0;
            LastSampleCount = 0;

            if (!string.Equals(
                AssetDatabase.GetAssetPath(Selection.activeObject),
                CandidatePrefabPath,
                StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError("[Motion Matching] Select the exact non-active AjaxRigged source prefab first.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Sample the pinned Quaternius CC0 Humanoid clips against AjaxRigged and regenerate " +
                "the Motion Matching database and MM_* Animator states. The active Ajax prefab, " +
                "original clips, meshes, materials and animation source files are read-only.",
                CandidatePrefabPath, AnimationFbxPath, ControllerPath, DatabasePath))
                return;

            try
            {
                BakeDatabase();
            }
            catch (Exception exception)
            {
                Debug.LogError("[Motion Matching] Database bake failed safely: " + exception);
            }
        }

        public static void BakeForAjaxCandidateBatch()
        {
            LastBuildSucceeded = false;
            LastClipCount = 0;
            LastSampleCount = 0;

            if (!Application.isBatchMode ||
                !string.Equals(
                    Environment.GetEnvironmentVariable("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS"),
                    "1", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Batch Motion Matching bake requires Unity batch mode and explicit destructive-operation authorization.");

            BakeDatabase();
        }

        private static void BakeDatabase()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CandidatePrefabPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(AnimationFbxPath);
            if (!prefab || !controller || !fbx)
                throw new InvalidOperationException(
                    "AjaxRigged prefab, AjaxProduction.controller or pinned Quaternius FBX is missing.");

            GameObject prefabContents = PrefabUtility.LoadPrefabContents(CandidatePrefabPath);
            GameObject sampleRoot = null;
            try
            {
                Animator prefabAnimator = prefabContents.GetComponentInChildren<Animator>(true);
                if (!prefabAnimator || !prefabAnimator.avatar ||
                    !prefabAnimator.avatar.isValid || !prefabAnimator.avatar.isHuman)
                    throw new InvalidOperationException("The candidate needs a valid Humanoid Avatar.");

                Transform prefabAnimatorRoot = prefabAnimator.transform;
                Transform sampleAnimatorRoot;
                Animator sampleAnimator;
                sampleRoot = UnityEngine.Object.Instantiate(prefabContents);
                sampleRoot.name = "DE_MotionMatchingBake_Transient";
                sampleAnimator = sampleRoot.GetComponentInChildren<Animator>(true);
                if (!sampleAnimator || !sampleAnimator.avatar ||
                    !sampleAnimator.avatar.isValid || !sampleAnimator.avatar.isHuman)
                    throw new InvalidOperationException("Transient sample object lost its Humanoid Avatar.");
                sampleAnimatorRoot = sampleAnimator.transform;
                sampleAnimator.runtimeAnimatorController = null;
                sampleAnimator.applyRootMotion = false;

                List<HumanBodyBones> poseBones = CandidatePoseBones
                    .Where(bone => prefabAnimator.GetBoneTransform(bone) != null &&
                                   sampleAnimator.GetBoneTransform(bone) != null)
                    .ToList();
                if (poseBones.Count < 12 ||
                    !poseBones.Contains(HumanBodyBones.Hips) ||
                    !poseBones.Contains(HumanBodyBones.LeftFoot) ||
                    !poseBones.Contains(HumanBodyBones.RightFoot))
                    throw new InvalidOperationException(
                        "Ajax Humanoid bone coverage is below the Motion Matching minimum; no placeholder joints are allowed.");

                List<AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(AnimationFbxPath)
                    .OfType<AnimationClip>()
                    .Where(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(clip => clip.name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                List<ClipBake> selected = SelectLocomotionClips(clips);
                if (selected.Count < 3)
                    throw new InvalidOperationException(
                        "At least Walk, Jog/Run and Crouch locomotion clips are required. Found: " +
                        string.Join(", ", selected.Select(item => item.Clip.name)));

                int poseDimension = poseBones.Count * 6;
                int velocityDimension = poseDimension;
                const int trajectoryDimension = 9;
                List<float[]> rawPoseRows = new List<float[]>();
                List<float[]> rawVelocityRows = new List<float[]>();
                List<float[]> rawTrajectoryRows = new List<float[]>();
                List<MotionMatchingSampleRecord> samples =
                    new List<MotionMatchingSampleRecord>();

                for (int clipIndex = 0; clipIndex < selected.Count; clipIndex++)
                {
                    ClipBake item = selected[clipIndex];
                    item.FirstSample = samples.Count;
                    item.SampleCount = Mathf.FloorToInt(
                        item.Clip.length * SampleRate) + 1;

                    if (item.Clip.length < (1f / SampleRate) || item.Clip.length > 30f ||
                        item.SampleCount < 2 || samples.Count + item.SampleCount > MaximumSamples)
                        throw new InvalidOperationException(
                            "Locomotion clip duration/sample budget rejected: " + item.Clip.name);

                    item.LeftFootFeatureOffset = poseBones.IndexOf(HumanBodyBones.LeftFoot) * 6;
                    item.RightFootFeatureOffset = poseBones.IndexOf(HumanBodyBones.RightFoot) * 6;

                    List<Vector3> leftFootPositions = new List<Vector3>(item.SampleCount);
                    List<Vector3> rightFootPositions = new List<Vector3>(item.SampleCount);
                    List<float[]> clipPoseRows = new List<float[]>(item.SampleCount);

                    // Rebind between independent clips so unanimated muscle channels
                    // cannot inherit the previous take's last sampled pose.
                    sampleAnimator.Rebind();
                    sampleAnimator.Update(0f);

                    PlayableGraph sampleGraph = PlayableGraph.Create(
                        "DE_AjaxMotionMatchingBake_" + item.Clip.name);
                    try
                    {
                        sampleGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        AnimationPlayableOutput output = AnimationPlayableOutput.Create(
                            sampleGraph, "AjaxMotionMatchingBake", sampleAnimator);
                        AnimationClipPlayable clipPlayable =
                            AnimationClipPlayable.Create(sampleGraph, item.Clip);
                        output.SetSourcePlayable(clipPlayable);
                        sampleGraph.Play();

                        for (int sampleIndex = 0; sampleIndex < item.SampleCount; sampleIndex++)
                        {
                            float time = sampleIndex / SampleRate;
                            clipPlayable.SetTime(time);
                            sampleGraph.Evaluate(0f);

                            float[] pose = CapturePose(
                                sampleAnimatorRoot, sampleAnimator, poseBones);
                            clipPoseRows.Add(pose);
                            leftFootPositions.Add(sampleAnimatorRoot.InverseTransformPoint(
                                sampleAnimator.GetBoneTransform(HumanBodyBones.LeftFoot).position));
                            rightFootPositions.Add(sampleAnimatorRoot.InverseTransformPoint(
                                sampleAnimator.GetBoneTransform(HumanBodyBones.RightFoot).position));

                            Vector3 localDirection = item.Direction.normalized;
                            float[] trajectory = BuildTrajectory(
                                localDirection * item.ReferenceSpeed);
                            rawPoseRows.Add(pose);
                            rawTrajectoryRows.Add(trajectory);
                            samples.Add(new MotionMatchingSampleRecord(
                                clipIndex, time, item.Clip.length,
                                item.ActionTag, MotionContactMask.None));
                        }
                    }
                    finally
                    {
                        if (sampleGraph.IsValid())
                            sampleGraph.Destroy();
                    }

                    float leftMin = float.PositiveInfinity;
                    float rightMin = float.PositiveInfinity;
                    for (int scan = 0; scan < item.SampleCount; scan++)
                    {
                        leftMin = Mathf.Min(leftMin, leftFootPositions[scan].y);
                        rightMin = Mathf.Min(rightMin, rightFootPositions[scan].y);
                    }

                    for (int sampleIndex = 0; sampleIndex < item.SampleCount; sampleIndex++)
                    {
                        int previous = Mathf.Max(0, sampleIndex - 1);
                        int next = Mathf.Min(item.SampleCount - 1, sampleIndex + 1);
                        float elapsed = Mathf.Max(
                            0.0001f, (next - previous) / SampleRate);
                        float[] velocity = new float[velocityDimension];
                        float[] before = clipPoseRows[previous];
                        float[] after = clipPoseRows[next];
                        for (int feature = 0; feature < velocityDimension; feature++)
                            velocity[feature] = (after[feature] - before[feature]) / elapsed;
                        rawVelocityRows.Add(velocity);

                        Vector3 leftVelocity = (leftFootPositions[next] -
                            leftFootPositions[previous]) / elapsed;
                        Vector3 rightVelocity = (rightFootPositions[next] -
                            rightFootPositions[previous]) / elapsed;
                        Vector3 leftRootLocal = leftFootPositions[sampleIndex];
                        Vector3 rightRootLocal = rightFootPositions[sampleIndex];

                        MotionContactMask contacts = MotionContactMask.None;
                        if (leftRootLocal.y <= leftMin + 0.045f &&
                            leftVelocity.magnitude <= 0.22f)
                            contacts |= MotionContactMask.LeftFoot;
                        if (rightRootLocal.y <= rightMin + 0.045f &&
                            rightVelocity.magnitude <= 0.22f)
                            contacts |= MotionContactMask.RightFoot;

                        MotionMatchingSampleRecord current = samples[
                            item.FirstSample + sampleIndex];
                        samples[item.FirstSample + sampleIndex] =
                            new MotionMatchingSampleRecord(
                                current.clipIndex, current.timeSeconds,
                                current.clipDurationSeconds, current.actionTag, contacts);
                    }
                }

                float[] poseMeans, poseScales;
                float[] velocityMeans, velocityScales;
                float[] trajectoryMeans, trajectoryScales;
                float[] normalizedPose = NormalizeFeatures(
                    rawPoseRows, poseDimension, out poseMeans, out poseScales);
                float[] normalizedVelocity = NormalizeFeatures(
                    rawVelocityRows, velocityDimension,
                    out velocityMeans, out velocityScales);
                float[] normalizedTrajectory = NormalizeFeatures(
                    rawTrajectoryRows, trajectoryDimension,
                    out trajectoryMeans, out trajectoryScales);

                MotionMatchingClipRecord[] clipRecords = selected.Select(item =>
                    new MotionMatchingClipRecord
                    {
                        clip = item.Clip,
                        stateName = item.StateName,
                        actionTag = item.ActionTag,
                        durationSeconds = item.Clip.length,
                        firstSample = item.FirstSample,
                        sampleCount = item.SampleCount
                    }).ToArray();

                string rigSignature = BuildRigSignature(prefabAnimator.avatar, poseBones);
                Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath) ?? "Assets/Animations/MotionMatching");
                MotionMatchingDatabase database =
                    AssetDatabase.LoadAssetAtPath<MotionMatchingDatabase>(DatabasePath);
                if (!database)
                {
                    database = ScriptableObject.CreateInstance<MotionMatchingDatabase>();
                    AssetDatabase.CreateAsset(database, DatabasePath);
                }

                database.SetBakedData(
                    rigSignature, SampleRate, poseBones.ToArray(),
                    clipRecords, samples.ToArray(),
                    poseDimension, velocityDimension, trajectoryDimension,
                    normalizedPose, normalizedVelocity, normalizedTrajectory,
                    poseMeans, poseScales, velocityMeans, velocityScales,
                    trajectoryMeans, trajectoryScales);
                if (!database.Validate(out string validationError))
                    throw new InvalidOperationException(
                        "Baked Motion Matching database failed validation: " + validationError);

                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                foreach (ChildAnimatorState state in machine.states.ToArray())
                {
                    if (state.state && state.state.name.StartsWith(
                        "MM_", StringComparison.Ordinal))
                        machine.RemoveState(state.state);
                }

                foreach (ClipBake item in selected)
                {
                    AnimatorState state = machine.AddState(item.StateName);
                    state.motion = item.Clip;
                    state.speed = 1f;
                    state.writeDefaultValues = true;
                }

                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                ActorMotionMatchingRuntime runtime =
                    prefabAnimator.GetComponent<ActorMotionMatchingRuntime>();
                if (!runtime)
                    runtime = Undo.AddComponent<ActorMotionMatchingRuntime>(prefabAnimator.gameObject);
                runtime.Bind(database);
                EditorUtility.SetDirty(runtime);

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(
                    prefabContents, CandidatePrefabPath);
                if (!savedPrefab)
                    throw new InvalidOperationException(
                        "Unity failed to save Motion Matching references on the Ajax candidate.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                LastClipCount = selected.Count;
                LastSampleCount = samples.Count;
                LastBuildSucceeded = true;

                Debug.Log(
                    "[Motion Matching] Database baked from imported CC0 clips. " +
                    "clips=" + LastClipCount +
                    ", samples=" + LastSampleCount +
                    ", poseBones=" + poseBones.Count +
                    ", featureDimensions=" + poseDimension + "/" +
                    velocityDimension + "/" + trajectoryDimension +
                    ", rigSignature=" + rigSignature +
                    ". Contact masks are kinematic heuristics and require footage/PlayMode review.");

                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog(
                        "Ajax Motion Matching database baked",
                        "Clips: " + LastClipCount +
                        "\nSamples: " + LastSampleCount +
                        "\nPose bones: " + poseBones.Count +
                        "\nDatabase: " + DatabasePath +
                        "\n\nContact masks are estimated from foot height/velocity and must be reviewed against the source footage.",
                        "OK");
            }
            finally
            {
                if (sampleRoot)
                    UnityEngine.Object.DestroyImmediate(sampleRoot);
                if (prefabContents)
                    PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }

        private static List<ClipBake> SelectLocomotionClips(List<AnimationClip> clips)
        {
            List<ClipBake> result = new List<ClipBake>();
            HashSet<string> states = new HashSet<string>(StringComparer.Ordinal);
            foreach (AnimationClip clip in clips)
            {
                string semantic = SemanticClipName(clip.name);
                string key = semantic.ToLowerInvariant();
                int actionTag;
                float speed;
                Vector3 direction;

                if (key.Contains("crouch") &&
                    (key.Contains("walk") || key.Contains("fwd") ||
                     key.Contains("forward") || key.Contains("back") ||
                     key.Contains("left") || key.Contains("right")))
                {
                    actionTag = 3;
                    speed = 1.15f;
                    direction = ParseDirection(key);
                }
                else if (key.Contains("sprint") && key.Contains("loop"))
                {
                    actionTag = 2;
                    speed = 5.0f;
                    direction = ParseDirection(key);
                }
                else if ((key.Contains("jog") || key.Contains("run")) && key.Contains("loop"))
                {
                    actionTag = 2;
                    speed = 3.8f;
                    direction = ParseDirection(key);
                }
                else if (key.Contains("walk") && key.Contains("loop") && !key.Contains("crouch"))
                {
                    actionTag = 1;
                    speed = 2.2f;
                    direction = ParseDirection(key);
                }
                else
                {
                    continue;
                }

                string stateName = "MM_" + SanitizeStateName(semantic);
                if (!states.Add(stateName))
                    continue;

                result.Add(new ClipBake
                {
                    Clip = clip,
                    StateName = stateName,
                    ActionTag = actionTag,
                    ReferenceSpeed = speed,
                    Direction = direction
                });
            }

            return result;
        }

        private static Vector3 ParseDirection(string semanticName)
        {
            if (semanticName.Contains("back"))
                return Vector3.back;
            if (semanticName.Contains("left"))
                return Vector3.left;
            if (semanticName.Contains("right"))
                return Vector3.right;
            return Vector3.forward;
        }

        private static float[] CapturePose(
            Transform root, Animator animator, List<HumanBodyBones> bones)
        {
            float[] result = new float[bones.Count * 6];
            Quaternion inverseRoot = Quaternion.Inverse(root.rotation);
            int cursor = 0;
            foreach (HumanBodyBones boneId in bones)
            {
                Transform bone = animator.GetBoneTransform(boneId);
                if (!bone)
                    throw new InvalidOperationException(
                        "Humanoid pose sampling lost bone " + boneId + ".");

                Vector3 position = root.InverseTransformPoint(bone.position);
                Vector3 rotation = QuaternionToRotationVector(
                    inverseRoot * bone.rotation);
                result[cursor++] = position.x;
                result[cursor++] = position.y;
                result[cursor++] = position.z;
                result[cursor++] = rotation.x;
                result[cursor++] = rotation.y;
                result[cursor++] = rotation.z;
            }

            return result;
        }

        private static float[] BuildTrajectory(Vector3 velocity)
        {
            const float h0 = 0.20f;
            const float h1 = 0.40f;
            const float h2 = 0.60f;
            return new[]
            {
                velocity.x * h0, velocity.z * h0, 0f,
                velocity.x * h1, velocity.z * h1, 0f,
                velocity.x * h2, velocity.z * h2, 0f
            };
        }

        private static float[] NormalizeFeatures(
            List<float[]> rows, int dimension,
            out float[] means, out float[] scales)
        {
            int rowCount = rows.Count;
            if (rowCount == 0)
                throw new InvalidOperationException("Cannot normalize an empty feature matrix.");

            means = new float[dimension];
            scales = new float[dimension];
            double[] sums = new double[dimension];
            double[] squared = new double[dimension];

            for (int row = 0; row < rowCount; row++)
            {
                float[] values = rows[row];
                if (values.Length != dimension)
                    throw new InvalidOperationException("Feature row dimension changed during bake.");
                for (int column = 0; column < dimension; column++)
                {
                    double value = values[column];
                    if (double.IsNaN(value) || double.IsInfinity(value))
                        throw new InvalidOperationException("Non-finite Motion Matching feature detected.");
                    sums[column] += value;
                    squared[column] += value * value;
                }
            }

            for (int column = 0; column < dimension; column++)
            {
                double mean = sums[column] / rowCount;
                double variance = Math.Max(0d, squared[column] / rowCount - mean * mean);
                means[column] = (float)mean;
                scales[column] = Mathf.Max(MinimumScale, (float)Math.Sqrt(variance));
            }

            float[] normalized = new float[rowCount * dimension];
            for (int row = 0; row < rowCount; row++)
            {
                for (int column = 0; column < dimension; column++)
                {
                    normalized[row * dimension + column] =
                        Mathf.Clamp((rows[row][column] - means[column]) /
                            scales[column], -6f, 6f);
                }
            }

            return normalized;
        }

        private static Vector3 QuaternionToRotationVector(Quaternion rotation)
        {
            rotation.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f)
                angleDegrees -= 360f;
            if (axis.sqrMagnitude < 0.000001f ||
                float.IsNaN(angleDegrees) || float.IsInfinity(angleDegrees))
                return Vector3.zero;
            return axis.normalized * (angleDegrees * Mathf.Deg2Rad);
        }

        private static string BuildRigSignature(
            Avatar avatar, List<HumanBodyBones> bones)
        {
            return (avatar ? avatar.name : "MissingAvatar") + "|" +
                string.Join(",", bones.Select(bone => bone.ToString()));
        }

        private static string SemanticClipName(string importedName)
        {
            if (string.IsNullOrEmpty(importedName))
                return string.Empty;
            string[] segments = importedName.Split('|');
            for (int i = segments.Length - 1; i >= 0; i--)
            {
                string segment = segments[i].Trim();
                if (segment.Length == 0 ||
                    string.Equals(segment, "baselayer", StringComparison.OrdinalIgnoreCase))
                    continue;
                return segment;
            }
            return importedName.Trim();
        }

        private static string SanitizeStateName(string value)
        {
            char[] chars = value.Select(character =>
                char.IsLetterOrDigit(character) ? character : '_').ToArray();
            string result = new string(chars).Trim('_');
            return string.IsNullOrEmpty(result) ? "Clip" : result;
        }
    }
}
#endif
