using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Story;

namespace DeadEarth.World
{
    /// <summary>
    /// Installs physical Chapter 01 hero landmarks into their actual scaled mission scenes.
    /// Placement is resolved from the active mission layout/objective IDs, then transformed
    /// through the authoritative world profile. Interaction/progression remains with QuietLanding.
    /// </summary>
    public static class RedBayChapter01MissionHeroAssets
    {
        private const string ResourceRoot = "Environment/RedBay/HeroPrefabs/";
        private const string GroupNamePrefix = "Red Bay | Chapter 01 Mission Hero Assets | ";

        private struct InstanceSpec
        {
            public string PrefabName;
            public string ObjectiveId;
            public string InstanceName;
            public float LocalHeight;
            public string NavigationOwner;

            public InstanceSpec(string prefabName, string objectiveId, string instanceName,
                float localHeight, string navigationOwner)
            {
                PrefabName = prefabName;
                ObjectiveId = objectiveId;
                InstanceName = instanceName;
                LocalHeight = localHeight;
                NavigationOwner = navigationOwner;
            }
        }

        public static int Install(
            Transform parent,
            LandingData level,
            CampaignMissionWorldProfile profile,
            List<NavMeshBuildSource> navigationSources)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (navigationSources == null) throw new ArgumentNullException(nameof(navigationSources));

            InstanceSpec[] specs;
            switch (level.missionId)
            {
                case "01-02":
                    specs = new[]
                    {
                        new InstanceSpec(
                            "DE_RB_HoldingAnnex_PF",
                            "forest.free_eldraski",
                            "HERO | Holding Annex / Eldraski",
                            0f,
                            "DE_RB_HoldingAnnex"),
                        new InstanceSpec(
                            "DE_RB_EchoTraceWorkbench_PF",
                            "forest.trace",
                            "STORY | Echo Trace Field Workbench",
                            0f,
                            "EchoTraceWorkbench"),
                        new InstanceSpec(
                            "DE_RB_EchoTraceRecorder_PF",
                            "forest.trace",
                            "HERO | Echo Trace Recorder",
                            .84f,
                            "EchoTraceRecorder")
                    };
                    break;

                case "01-03":
                    specs = new[]
                    {
                        new InstanceSpec(
                            "DE_RB_RiverCaveMouth_PF",
                            "escape.cave",
                            "HERO | River Cave Mouth",
                            0f,
                            "DE_RB_RiverCaveMouth")
                    };
                    break;

                default:
                    return 0;
            }

            string groupName = GroupNamePrefix + level.missionId;
            Transform existing = parent.Find(groupName);
            if (existing)
            {
                Debug.LogWarning("[Red Bay Mission Hero Assets] Runtime landmarks already exist for " +
                    level.missionId + "; duplicate installation was skipped.");
                return 0;
            }

            Transform group = new GameObject(groupName).transform;
            group.SetParent(parent, false);

            int installed = 0;
            foreach (InstanceSpec spec in specs)
            {
                Vector3 missionPosition = FindObjectivePosition(
                    level, profile, spec.ObjectiveId);
                GameObject prefab = Resources.Load<GameObject>(ResourceRoot + spec.PrefabName);
                if (!prefab)
                {
                    UnityEngine.Object.Destroy(group.gameObject);
                    throw new InvalidOperationException(
                        "Required offline Chapter 01 hero prefab is missing from Resources: " +
                        ResourceRoot + spec.PrefabName);
                }

                GameObject instance = UnityEngine.Object.Instantiate(prefab, group, false);
                instance.name = spec.InstanceName;
                instance.transform.localPosition = missionPosition + Vector3.up * spec.LocalHeight;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                CollectNavigationSources(instance.transform, navigationSources, spec.NavigationOwner);
                installed++;
            }

            Debug.Log("[Red Bay Mission Hero Assets] Installed " + installed +
                " objective-aligned hero objects for mission " + level.missionId +
                ". Positions were transformed from MissionLayouts.json by " +
                profile.widthMeters.ToString("F0") + " x " +
                profile.lengthMeters.ToString("F0") + " m world profile. QuietLanding remains the sole interaction/progression owner.");
            return installed;
        }

        private static Vector3 FindObjectivePosition(
            LandingData level,
            CampaignMissionWorldProfile profile,
            string objectiveId)
        {
            if (level.targets != null)
            {
                for (int i = 0; i < level.targets.Length; i++)
                {
                    LandingData.Task target = level.targets[i];
                    if (target != null && string.Equals(
                        target.id, objectiveId, StringComparison.Ordinal))
                        return profile.MapPosition(target.Location);
                }
            }

            throw new InvalidOperationException(
                "Mission " + level.missionId +
                " does not contain required spatial objective '" + objectiveId +
                "' in its validated runtime layout.");
        }

        private static void CollectNavigationSources(
            Transform root,
            List<NavMeshBuildSource> sources,
            string ownerId)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                if (IsLod1(filter.transform, root)) continue;

                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer) continue;

                bool walkableFoundation =
                    ownerId == "DE_RB_HoldingAnnex" &&
                    (filter.gameObject.name == "RaisedConcreteFoundation" ||
                     filter.gameObject.name == "CageConcretePad");

                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = filter.sharedMesh,
                    transform = filter.transform.localToWorldMatrix,
                    area = walkableFoundation ? 0 : 1
                });
            }
        }

        private static bool IsLod1(Transform value, Transform root)
        {
            Transform current = value;
            while (current && current != root)
            {
                if (current.name.StartsWith("LOD1_", StringComparison.Ordinal) ||
                    current.name.StartsWith("LOD1 |", StringComparison.Ordinal))
                    return true;
                current = current.parent;
            }
            return false;
        }
    }
}
