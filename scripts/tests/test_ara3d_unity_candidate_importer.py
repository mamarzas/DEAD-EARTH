import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class Ara3DUnityCandidateImporterContracts(unittest.TestCase):
    def setUp(self):
        self.source = (ROOT / "Assets/Editor/Ara3DCharacterCandidateImporter.cs").read_text(
            encoding="utf-8"
        )

    def test_importer_is_allowlisted_to_four_archetypes_and_pinned_provenance(self):
        for token in (
            "bt-01-scout", "BT_Scout", "bt-02-rifleman", "BT_Rifleman",
            "bt-03-lookout", "BT_Lookout", "sv-07-radio-amateur", "SV_RadioAmateur",
            "82fbaaa689d6b94fea5c05fda8edea6372c523be", "CC0-1.0 MakeHuman-derived data",
            "batch.productionApprovedCount != 0",
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.source)

    def test_source_copy_and_candidate_prefabs_are_create_only(self):
        self.assertIn("File.Copy(sourceAbsolute, destination, false)", self.source)
        self.assertIn("Existing candidate prefab preserved; no prefab overwrite was attempted.", self.source)
        self.assertIn("candidatePrefabPreserved = true", self.source)
        self.assertNotIn("SaveAsPrefabAsset(instance, identity.", self.source)

    def test_import_is_humanoid_only_and_rejects_generic_fallback(self):
        for token in (
            "ModelImporterAnimationType.Human",
            "ModelImporterAvatarSetup.CreateFromThisModel",
            "animator.avatar.isValid",
            "animator.avatar.isHuman",
            "No SkinnedMeshRenderer imported.",
            "Generic fallback is forbidden",
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.source)

    def test_audit_measures_skin_weights_bindposes_materials_lods_and_clips(self):
        for token in (
            "mesh.bindposes.Length != renderer.bones.Length",
            "mesh.boneWeights",
            "InfluenceCount",
            "VertexAttribute.TexCoord0",
            "VertexAttribute.Normal",
            "VertexAttribute.Tangent",
            "pbrComplete",
            "LODGroup",
            "missingStates",
            "profile.requiredAnimationClips",
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.source)

    def test_missing_listen_and_radio_call_semantics_are_not_fabricated(self):
        start = self.source.index("private static bool HasRequiredClip")
        end = self.source.index("private static string NormalizeClipName", start)
        mapping = self.source[start:end]
        self.assertIn('case "Listen":', mapping)
        self.assertIn('case "RadioCall":', mapping)
        self.assertIn("return false;", mapping)
        self.assertIn("No verified semantic clip", mapping)

    def test_candidate_path_is_not_a_runtime_resources_or_canonical_prefab_path(self):
        self.assertIn('private const string CandidateRoot = "Assets/_Project/Art/Characters/Expansion20";', self.source)
        self.assertNotIn("Assets/Resources/Models", self.source)
        self.assertIn("productionApproved = false", self.source)
        self.assertIn("canonicalCatalogChanged = false", self.source)

    def test_weapon_mount_is_only_a_neutral_review_socket(self):
        self.assertIn('new GameObject("WeaponMount")', self.source)
        self.assertIn("mount.localPosition = Vector3.zero", self.source)
        self.assertIn("weaponMountCalibrated = false", self.source)
        self.assertIn("weapon-specific position/rotation calibration remains unverified", self.source)

    def test_editor_script_has_stable_meta_guid(self):
        meta = (ROOT / "Assets/Editor/Ara3DCharacterCandidateImporter.cs.meta").read_text(
            encoding="utf-8"
        )
        self.assertRegex(meta, r"(?m)^guid: ae71c8d395ba4b5c80f3e7d2a6b9014c$")


if __name__ == "__main__":
    unittest.main()
