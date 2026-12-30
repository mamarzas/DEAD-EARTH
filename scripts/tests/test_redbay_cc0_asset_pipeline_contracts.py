"""Static architecture contracts for the Red Bay CC0 Unity Editor pipeline.

These tests protect source verification, deterministic placement guards,
transactional scene replacement and the distinction between static and Editor evidence.
"""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/RedBayOpenWorldBuilder.cs"
PIPELINE = ROOT / "Assets/Editor/RedBayCC0AssetPipeline.cs"
AUDIT = ROOT / "Assets/Editor/RedBayOpenWorldAudit.cs"
EDITOR_TESTS = ROOT / "Assets/Tests/EditMode/RedBayCc0AssetPipelineTests.cs"
WORKFLOW = ROOT / ".github/workflows/unity-ci.yml"


class RedBayCc0AssetPipelineContracts(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.pipeline = PIPELINE.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")
        cls.editor_tests = EDITOR_TESTS.read_text(encoding="utf-8")
        cls.workflow = WORKFLOW.read_text(encoding="utf-8")

    def test_hash_and_prefab_preflight_precedes_world_replacement(self):
        verify = self.builder.index("RedBayCC0AssetPipeline.EnsurePrefabsBuilt();")
        destroy = self.builder.index('GameObject previousWorld = GameObject.Find("RED BAY | 1 km Open World");')
        self.assertLess(verify, destroy)

    def test_35_assets_install_before_navmesh_bake(self):
        install = self.builder.index("RedBayCC0AssetPipeline.InstallIntoWorld(root.transform, terrain)")
        bake = self.builder.index("NavMeshData navData = BakeNavMesh(data, navMeshSource, additionalNavSources);")
        self.assertLess(install, bake)
        self.assertIn("supplementalCc0Count", self.builder)

    def test_three_source_lods_and_explicit_cull_tail(self):
        self.assertIn("var lods = new LOD[4];", self.pipeline)
        self.assertIn("lods[3] = new LOD(0.004f, new Renderer[0]);", self.pipeline)
        self.assertIn("group.SetLODs(lods);", self.pipeline)
        self.assertIn("ValidateLodBounds(candidate.id, i, referenceBounds, bounds);", self.pipeline)

    def test_rebuild_preserves_existing_prefab_asset_guid(self):
        start = self.pipeline.index("private static void BuildLodPrefab(Candidate candidate)")
        end = self.pipeline.index("private static void ValidatePlacement(", start)
        method = self.pipeline[start:end]
        self.assertIn("PrefabUtility.SaveAsPrefabAsset(root, path)", method)
        self.assertNotIn("AssetDatabase.DeleteAsset(path)", method)

    def test_metadata_preflight_does_not_import_or_mutate_the_scene(self):
        start = self.pipeline.index("public static void PreflightSourcesMenu()")
        end = self.pipeline.index('[MenuItem("DEAD-EARTH/Production/Verify + Build CC0 Asset Prefabs")]', start)
        method = self.pipeline[start:end]
        self.assertIn("ValidateCatalog(registry, placement)", method)
        self.assertIn("VerifySourcePayload(candidate, source)", method)
        self.assertNotIn("AssetDatabase.ImportAsset", method)
        self.assertNotIn("AssetDatabase.CreateAsset", method)
        self.assertNotIn("MarkSceneDirty", method)
        self.assertNotIn("SaveAssets", method)

    def test_catalog_is_fail_closed_on_rights_hashes_paths_and_runtime_state(self):
        start = self.pipeline.index("private static HashSet<string> ValidateCatalog(")
        end = self.pipeline.index("private static bool IsSafeId(", start)
        method = self.pipeline[start:end]
        for invariant in (
            'candidate.license.spdx != "CC0-1.0"',
            "candidate.license.evidenceUrl",
            "candidate.sourcePage",
            'candidate.sourceIntegrity.version != "v1"',
            "candidate.runtimePromotionAllowed",
            "candidate.imported",
            "IsSafeSourceTarget(candidate.integrationTarget)",
            "IsSha256(source.sha256)",
            "requiredIds.SetEquals(modelIds)",
            "spec.expectedWorldInstances",
        ):
            self.assertIn(invariant, method)

    def test_all_source_hashes_are_verified_before_any_glb_import_or_prefab_rewrite(self):
        start = self.pipeline.index("public static int EnsurePrefabsBuilt()")
        end = self.pipeline.index("public static int InstallIntoWorld(", start)
        method = self.pipeline[start:end]
        verify = method.index("VerifySourcePayload(candidate, source);")
        first_import = method.index("ValidateAndImportSource(candidate);")
        first_prefab = method.index("BuildLodPrefab(candidate);")
        self.assertLess(verify, first_import)
        self.assertLess(first_import, first_prefab)
        self.assertIn("CountUniqueTriangles(model)", self.pipeline)
        self.assertIn("maximumTriangles", self.pipeline)
        self.assertIn("lod0.triangles <= lod1.triangles", self.pipeline)
        self.assertIn("FileAttributes.ReparsePoint", self.pipeline)
        self.assertIn('candidate.format == "PBR texture set"', self.pipeline)
        self.assertIn("candidate.status != \"DISCOVERED_NOT_DOWNLOADED\"", self.pipeline)

    def test_scene_installation_uses_a_staged_transaction_and_restores_old_root(self):
        start = self.pipeline.index("public static int InstallIntoWorld(")
        end = self.pipeline.index("private static bool TryResolvePlacement(", start)
        method = self.pipeline[start:end]
        self.assertIn("ValidateDressingRoot(previousRoot, expected, \"existing\")", method)
        self.assertIn("StagingRootName", method)
        self.assertIn("RollbackRootName", method)
        self.assertIn("ValidateDressingRoot(stagingRoot.transform, expected, \"staged\")", method)
        self.assertIn("ValidateDressingRoot(stagingRoot.transform, expected, \"replacement\")", method)
        self.assertIn("previousRoot.gameObject.SetActive(false)", method)
        validator_start = self.pipeline.index("private static void ValidateDressingRoot(")
        validator_end = self.pipeline.index("private static void ValidateAndImportSource(", validator_start)
        validator = self.pipeline[validator_start:validator_end]
        self.assertIn("group.fadeMode != LODFadeMode.CrossFade", validator)
        self.assertIn("group.animateCrossFading", validator)
        self.assertIn("renderer.sharedMaterials", validator)
        self.assertIn("renderer.bounds", validator)
        self.assertIn("cullThreshold >= previousThreshold", validator)
        self.assertIn("previousRoot.gameObject.SetActive(true)", method)
        self.assertIn("dimensionsMeters", self.pipeline)
        self.assertIn("HasFootprintClearance(candidate, placement", self.pipeline)
        self.assertIn("IsFootprintSeparated", self.pipeline)
        self.assertIn("MinimumFootprintClearanceM = 0.25f", self.pipeline)
        static_geometry_start = self.pipeline.index("private static void ValidateAuthoredStaticPlacementGeometry(")
        static_geometry_end = self.pipeline.index("private static bool IsSafeId(", static_geometry_start)
        static_geometry = self.pipeline[static_geometry_start:static_geometry_end]
        self.assertIn("DistanceToPolyline(placement, route.points)", static_geometry)
        self.assertIn("RiverCenterX(placement.z)", static_geometry)
        self.assertIn("HasFootprintClearance(candidate, placement", static_geometry)
        self.assertIn("spec.minimumSupplementalInstanceSpacingM", static_geometry)
        self.assertGreater(method.index("ValidateDressingRoot(stagingRoot.transform, expected, \"replacement\")"),
                           method.index("previousRoot.gameObject.SetActive(false)"))
        self.assertGreater(method.index("DestroyImmediate(previousRoot.gameObject)"),
                           method.index("ValidateDressingRoot(stagingRoot.transform, expected, \"replacement\")"))

    def test_install_refuses_orphaned_rollback_or_staging_roots(self):
        start = self.pipeline.index("public static int InstallIntoWorld(")
        end = self.pipeline.index("private static bool TryResolvePlacement(", start)
        method = self.pipeline[start:end]
        guard = method.index("Transform unexpectedRollback")
        stage = method.index("stagingRoot = new GameObject(StagingRootName)")
        self.assertLess(guard, stage)
        self.assertIn("unexpectedRollback || unexpectedStaging", method)

    def test_unity_editmode_suite_covers_preflight_prefabs_install_and_rollback(self):
        for contract in (
            "RedBayCC0AssetPipeline.EnsurePrefabsBuilt()",
            "SourcePreflightIsReadOnlyAndDoesNotMutateTheActiveScene",
            "EveryModelFamilyProducesThreeOrderedLodsAndAnEmptyCullTail",
            "RebuildingNativeLodPrefabsPreservesEveryExistingAssetGuid",
            "UnpackPrefabInstance",
            "WorldInstallIsIdempotentAndRejectsAnOrphanedStagingRootWithoutLosingTheCurrentMap",
            "StagingFailureFromAnUnexpectedColliderPreservesTheExistingCanonicalRoot",
            "EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)",
            "RedBayCC0AssetPipeline.InstallIntoWorld(world.transform, terrain)",
            "PrefabUtility.SaveAsPrefabAsset(prefabContents, damagedPrefabPath)",
            "RedBayCC0AssetPipeline.EnsurePrefabsBuilt();",
        ):
            self.assertIn(contract, self.editor_tests)

    def test_final_world_audit_counts_cc0_checks_and_validates_lod_quality(self):
        cc0_checks = self.audit.index('Check("CC0 supplemental scene instances"')
        summary = self.audit.index('report.AppendLine("## Summary")')
        self.assertGreater(summary, cc0_checks)
        for contract in (
            "lod.screenRelativeTransitionHeight",
            "group.fadeMode == LODFadeMode.CrossFade",
            "group.animateCrossFading",
            'Check("CC0 renderer and material bindings"',
            'Check("CC0 finite non-zero renderer bounds"',
            'Check("CC0 static visibility flags"',
            'Check("CC0 collision isolation"',
        ):
            self.assertIn(contract, self.audit)

    def test_unity_validation_persists_generated_cc0_prefabs_and_import_metadata(self):
        self.assertIn("Assets/Generated/RedBayCC0 \\", self.workflow)
        self.assertIn("find Assets -type f -name '*.meta' -print0", self.workflow)
        self.assertIn("Unity is the sole authority for GUID generation", self.workflow)

    def test_install_is_visual_only_and_fails_closed_on_clearance(self):
        self.assertIn("ComputeSha256(absolute)", self.pipeline)
        self.assertIn("DistanceToPolyline(placement, route.points)", self.pipeline)
        self.assertIn("RiverCenterX(placement.z)", self.pipeline)
        self.assertIn("SampleSlopeDegrees(terrain, placement.x, placement.z)", self.pipeline)
        self.assertIn("HasTerrainTreeClearance", self.pipeline)
        self.assertIn("GetComponentsInChildren<Collider>(true)", self.pipeline)
        self.assertIn("Collider[] cc0Colliders", self.audit)
        self.assertIn("cc0Instances == 35", self.audit)
        self.assertIn("cc0Colliders.Length == 0", self.audit)


if __name__ == "__main__":
    unittest.main()
