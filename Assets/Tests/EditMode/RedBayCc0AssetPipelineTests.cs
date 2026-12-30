#if UNITY_EDITOR
using System;
using DeadEarth.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.Tests
{
    /// <summary>
    /// Real Unity Editor acceptance tests for the Red Bay CC0 source-to-prefab-to-scene path.
    /// These tests require hydrated source GLBs and the pinned glTFast/meshopt packages.
    /// They intentionally create only generated prefabs and temporary in-memory test scenes.
    /// </summary>
    [NonParallelizable]
    public sealed class RedBayCc0AssetPipelineTests
    {
        private const string GeneratedPrefabRoot = "Assets/Generated/RedBayCC0/Prefabs";
        private const string DressingRootName = "RED BAY | CC0 Supplemental Assets";
        private const string StagingRootName = DressingRootName + " | STAGING";
        private const string RollbackRootName = DressingRootName + " | ROLLBACK";

        private static readonly string[] ModelIds =
        {
            "tevy-grey-alder",
            "tevy-european-beech",
            "tevy-harts-tongue-fern",
            "tevy-flat-bottomed-boat",
            "tevy-radio-mast-camp",
            "tevy-granite-river-boulder",
            "tevy-greywacke-river-stone-veined",
            "tevy-fishing-landing-net",
            "tevy-forest-track-barrier"
        };

        [OneTimeSetUp]
        public void BuildVerifiedSourcePrefabs()
        {
            int built = RedBayCC0AssetPipeline.EnsurePrefabsBuilt();
            Assert.That(built, Is.EqualTo(9),
                "All nine SHA-256 verified GLB model families must import and produce native LOD prefabs.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [Test]
        public void SourcePreflightIsReadOnlyAndDoesNotMutateTheActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            bool wasDirty = scene.isDirty;
            string[] rootNames = Array.ConvertAll(scene.GetRootGameObjects(), item => item.name);
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { GeneratedPrefabRoot });
            Array.Sort(rootNames, StringComparer.Ordinal);
            Array.Sort(prefabGuids, StringComparer.Ordinal);

            RedBayCC0AssetPipeline.PreflightSourcesMenu();

            string[] afterRootNames = Array.ConvertAll(scene.GetRootGameObjects(), item => item.name);
            string[] afterPrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { GeneratedPrefabRoot });
            Array.Sort(afterRootNames, StringComparer.Ordinal);
            Array.Sort(afterPrefabGuids, StringComparer.Ordinal);

            CollectionAssert.AreEqual(rootNames, afterRootNames,
                "Preflight must not add, remove or rename active-scene roots.");
            CollectionAssert.AreEqual(prefabGuids, afterPrefabGuids,
                "Preflight must not create or replace generated prefabs.");
            Assert.That(scene.isDirty, Is.EqualTo(wasDirty),
                "Preflight must not dirty the active scene.");
        }

        [Test]
        public void RebuildingNativeLodPrefabsPreservesEveryExistingAssetGuid()
        {
            var before = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string modelId in ModelIds)
            {
                string path = GeneratedPrefabRoot + "/" + modelId + "_LOD.prefab";
                string guid = AssetDatabase.AssetPathToGUID(path);
                Assert.That(guid, Is.Not.Empty, "Generated prefab GUID is missing: " + path);
                before.Add(path, guid);
            }

            Assert.That(RedBayCC0AssetPipeline.EnsurePrefabsBuilt(), Is.EqualTo(9));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (var pair in before)
            {
                Assert.That(AssetDatabase.AssetPathToGUID(pair.Key), Is.EqualTo(pair.Value),
                    "A deterministic rebuild must update prefab content in place without replacing its GUID: " + pair.Key);
            }
        }

        [Test]
        public void EveryModelFamilyProducesThreeOrderedLodsAndAnEmptyCullTail()
        {
            foreach (string modelId in ModelIds)
            {
                string path = GeneratedPrefabRoot + "/" + modelId + "_LOD.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, "Missing generated prefab: " + path);

                LODGroup group = prefab.GetComponent<LODGroup>();
                Assert.That(group, Is.Not.Null, "Missing root LODGroup: " + path);
                LOD[] lods = group.GetLODs();
                Assert.That(lods.Length, Is.EqualTo(4), "Expected three source LODs plus an explicit cull tail.");

                for (int i = 0; i < 3; i++)
                {
                    Assert.That(lods[i].renderers, Is.Not.Null.And.Not.Empty,
                        modelId + " LOD" + i + " must contain renderers.");
                    Assert.That(lods[i].screenRelativeTransitionHeight, Is.GreaterThan(0f));
                    if (i > 0)
                    {
                        Assert.That(lods[i - 1].screenRelativeTransitionHeight,
                            Is.GreaterThan(lods[i].screenRelativeTransitionHeight),
                            "LOD screen thresholds must descend monotonically.");
                    }
                }

                Assert.That(lods[3].renderers == null || lods[3].renderers.Length == 0, Is.True,
                    "Cull tail must contain no renderers.");
                Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty,
                    "Supplementary visual source prefabs must not ship gameplay colliders.");
            }
        }

        [Test]
        public void WorldInstallIsIdempotentAndRejectsAnOrphanedStagingRootWithoutLosingTheCurrentMap()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            GameObject world = new GameObject("CC0 | EditMode Transaction Test");
            TerrainData data = new TerrainData
            {
                heightmapResolution = 33,
                size = new Vector3(1024f, 120f, 1024f)
            };
            GameObject terrainObject = null;
            GameObject orphanStaging = null;

            try
            {
                terrainObject = Terrain.CreateTerrainGameObject(data);
                terrainObject.name = "CC0 | Flat Test Terrain";
                terrainObject.transform.SetParent(world.transform, false);
                terrainObject.transform.localPosition = new Vector3(-512f, 0f, -60f);
                Terrain terrain = terrainObject.GetComponent<Terrain>();
                Assert.That(terrain, Is.Not.Null);

                int firstCount = RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain);
                Assert.That(firstCount, Is.EqualTo(35));

                Transform firstRoot = world.transform.Find(DressingRootName);
                Assert.That(firstRoot, Is.Not.Null);
                Assert.That(firstRoot.childCount, Is.EqualTo(35));
                Assert.That(firstRoot.GetComponentsInChildren<Collider>(true), Is.Empty);
                int firstRootInstanceId = firstRoot.gameObject.GetInstanceID();

                int secondCount = RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain);
                Assert.That(secondCount, Is.EqualTo(35));

                Transform replacementRoot = world.transform.Find(DressingRootName);
                Assert.That(replacementRoot, Is.Not.Null);
                Assert.That(replacementRoot.childCount, Is.EqualTo(35));
                Assert.That(replacementRoot.gameObject.GetInstanceID(), Is.Not.EqualTo(firstRootInstanceId),
                    "A second install must replace the canonical root rather than duplicate it.");
                Assert.That(world.transform.Find(RollbackRootName), Is.Null);
                Assert.That(world.transform.Find(StagingRootName), Is.Null);

                orphanStaging = new GameObject(StagingRootName);
                orphanStaging.transform.SetParent(world.transform, false);
                Transform canonicalBeforeRejectedRun = world.transform.Find(DressingRootName);

                Assert.Throws<InvalidOperationException>(() =>
                    RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain));

                Assert.That(world.transform.Find(DressingRootName), Is.EqualTo(canonicalBeforeRejectedRun),
                    "An orphaned staging root must fail closed without replacing the canonical dressing root.");
                Assert.That(canonicalBeforeRejectedRun.gameObject.activeSelf, Is.True);
                Assert.That(canonicalBeforeRejectedRun.childCount, Is.EqualTo(35));
            }
            finally
            {
                if (previousScene.IsValid() && previousScene.isLoaded)
                    SceneManager.SetActiveScene(previousScene);
                if (world)
                    UnityEngine.Object.DestroyImmediate(world);
                if (data)
                    UnityEngine.Object.DestroyImmediate(data);
                if (testScene.IsValid() && testScene.isLoaded)
                    EditorSceneManager.CloseScene(testScene, true);
            }
        }

        [Test]
        public void StagingFailureFromAnUnexpectedColliderPreservesTheExistingCanonicalRoot()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            GameObject world = new GameObject("CC0 | EditMode Rollback Test");
            TerrainData data = new TerrainData
            {
                heightmapResolution = 33,
                size = new Vector3(1024f, 120f, 1024f)
            };
            GameObject terrainObject = null;
            GameObject prefabContents = null;
            bool contentsLoaded = false;

            const string damagedPrefabPath = GeneratedPrefabRoot + "/tevy-grey-alder_LOD.prefab";
            try
            {
                terrainObject = Terrain.CreateTerrainGameObject(data);
                terrainObject.transform.SetParent(world.transform, false);
                terrainObject.transform.localPosition = new Vector3(-512f, 0f, -60f);
                Terrain terrain = terrainObject.GetComponent<Terrain>();

                Assert.That(RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain), Is.EqualTo(35));
                Transform canonicalBeforeFailure = world.transform.Find(DressingRootName);
                Assert.That(canonicalBeforeFailure, Is.Not.Null);

                // Detach the accepted snapshot from its source prefabs. Editing the
                // generated prefab below must affect the staged replacement only,
                // never retroactively invalidate the previously accepted scene root.
                foreach (Transform acceptedInstance in canonicalBeforeFailure)
                {
                    PrefabUtility.UnpackPrefabInstance(
                        acceptedInstance.gameObject,
                        PrefabUnpackMode.Completely,
                        InteractionMode.AutomatedAction);
                    Assert.That(PrefabUtility.IsPartOfPrefabInstance(acceptedInstance.gameObject), Is.False);
                }

                prefabContents = PrefabUtility.LoadPrefabContents(damagedPrefabPath);
                contentsLoaded = true;
                prefabContents.AddComponent<BoxCollider>();
                PrefabUtility.SaveAsPrefabAsset(prefabContents, damagedPrefabPath);
                PrefabUtility.UnloadPrefabContents(prefabContents);
                prefabContents = null;
                contentsLoaded = false;
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Assert.Throws<InvalidOperationException>(() =>
                    RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain));

                Assert.That(world.transform.Find(DressingRootName), Is.EqualTo(canonicalBeforeFailure),
                    "A failed staging pass must not destroy or replace the previous canonical root.");
                Assert.That(canonicalBeforeFailure.gameObject.activeSelf, Is.True);
                Assert.That(canonicalBeforeFailure.childCount, Is.EqualTo(35));
                Assert.That(world.transform.Find(StagingRootName), Is.Null);
                Assert.That(world.transform.Find(RollbackRootName), Is.Null);
            }
            finally
            {
                if (contentsLoaded && prefabContents)
                    PrefabUtility.UnloadPrefabContents(prefabContents);

                // Restore the canonical generated prefab from immutable, verified GLB sources.
                RedBayCC0AssetPipeline.EnsurePrefabsBuilt();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                if (previousScene.IsValid() && previousScene.isLoaded)
                    SceneManager.SetActiveScene(previousScene);
                if (world)
                    UnityEngine.Object.DestroyImmediate(world);
                if (data)
                    UnityEngine.Object.DestroyImmediate(data);
                if (testScene.IsValid() && testScene.isLoaded)
                    EditorSceneManager.CloseScene(testScene, true);
            }
        }
    }
}
#endif
