import json
import tempfile
import unittest
import sys
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import audit_architecture_contract as architecture_contract
from audit_architecture_contract import audit_repository


class ArchitectureContractTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        self.required_assemblies_patch = patch.object(
            architecture_contract, "REQUIRED_ASSEMBLY_NAMES",
            frozenset({"DeadEarth.Runtime", "DeadEarth.Editor", "DeadEarth.EditTests", "DeadEarth.PlayTests"}),
        )
        self.required_systems_patch = patch.object(
            architecture_contract, "REQUIRED_SYSTEM_IDS",
            frozenset({"app-flow", "campaign", "save"}),
        )
        self.required_assemblies_patch.start()
        self.required_systems_patch.start()
        for relative in (
            "Assets/Scripts",
            "Assets/Editor",
            "Assets/Tests/EditMode",
            "Assets/Tests/PlayMode",
        ):
            (self.root / relative).mkdir(parents=True, exist_ok=True)
        self._write_asmdefs()
        self._write_owner("Assets/Scripts/App/GameFlowController.cs", "DeadEarth.App", "GameFlowController")
        self._write_owner("Assets/Scripts/Story/CampaignDirector.cs", "DeadEarth.Story", "CampaignDirector")
        self._write_owner("Assets/Scripts/Save/AdventureSaveSystem.cs", "", "AdventureSaveSystem")
        self._write_contract()

    def tearDown(self):
        self.required_assemblies_patch.stop()
        self.required_systems_patch.stop()
        self.temp.cleanup()

    def _write_asmdefs(self):
        payloads = {
            "Assets/Scripts/DeadEarth.Runtime.asmdef": {
                "name": "DeadEarth.Runtime", "references": ["UnityEngine.UI"]
            },
            "Assets/Editor/DeadEarth.Editor.asmdef": {
                "name": "DeadEarth.Editor",
                "references": ["DeadEarth.Runtime", "Unity.RenderPipelines.Universal.Runtime"],
                "includePlatforms": ["Editor"]
            },
            "Assets/Tests/EditMode/DeadEarth.EditTests.asmdef": {
                "name": "DeadEarth.EditTests",
                "references": ["DeadEarth.Runtime", "DeadEarth.Editor"],
                "includePlatforms": ["Editor"],
                "optionalUnityReferences": ["TestAssemblies"],
                "autoReferenced": False
            },
            "Assets/Tests/PlayMode/DeadEarth.PlayTests.asmdef": {
                "name": "DeadEarth.PlayTests",
                "references": ["DeadEarth.Runtime", "UnityEngine.UI"],
                "optionalUnityReferences": ["TestAssemblies"],
                "autoReferenced": False
            },
        }
        for relative, data in payloads.items():
            target = self.root / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text(json.dumps(data), encoding="utf-8")

    def _write_owner(self, relative, namespace, class_name):
        target = self.root / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        source = (
            f"namespace {namespace}\n{{\n    public sealed class {class_name} {{ }}\n}}\n"
            if namespace else f"public sealed class {class_name} {{ }}\n"
        )
        target.write_text(source, encoding="utf-8")

    def _write_contract(self):
        contract = {
            "schemaVersion": 1,
            "assemblies": [
                {"name": "DeadEarth.Runtime", "path": "Assets/Scripts/DeadEarth.Runtime.asmdef",
                 "requiredReferences": [], "allowedReferences": ["UnityEngine.UI"], "forbiddenReferences": ["DeadEarth.Editor", "DeadEarth.EditTests", "DeadEarth.PlayTests"],
                 "requiredIncludePlatforms": [], "requiredOptionalUnityReferences": [], "autoReferenced": True},
                {"name": "DeadEarth.Editor", "path": "Assets/Editor/DeadEarth.Editor.asmdef",
                 "requiredReferences": ["DeadEarth.Runtime"], "allowedReferences": ["DeadEarth.Runtime", "Unity.RenderPipelines.Universal.Runtime"], "forbiddenReferences": ["DeadEarth.EditTests", "DeadEarth.PlayTests"],
                 "requiredIncludePlatforms": ["Editor"], "requiredOptionalUnityReferences": [], "autoReferenced": True},
                {"name": "DeadEarth.EditTests", "path": "Assets/Tests/EditMode/DeadEarth.EditTests.asmdef",
                 "requiredReferences": ["DeadEarth.Runtime", "DeadEarth.Editor"], "allowedReferences": ["DeadEarth.Runtime", "DeadEarth.Editor"], "forbiddenReferences": ["DeadEarth.PlayTests"],
                 "requiredIncludePlatforms": ["Editor"], "requiredOptionalUnityReferences": ["TestAssemblies"], "autoReferenced": False},
                {"name": "DeadEarth.PlayTests", "path": "Assets/Tests/PlayMode/DeadEarth.PlayTests.asmdef",
                 "requiredReferences": ["DeadEarth.Runtime"], "allowedReferences": ["DeadEarth.Runtime", "UnityEngine.UI"], "forbiddenReferences": ["DeadEarth.Editor", "DeadEarth.EditTests"],
                 "requiredIncludePlatforms": [], "requiredOptionalUnityReferences": ["TestAssemblies"], "autoReferenced": False},
            ],
            "systems": [
                {"id": "app-flow", "owner": "DeadEarth.App.GameFlowController", "path": "Assets/Scripts/App/GameFlowController.cs"},
                {"id": "campaign", "owner": "DeadEarth.Story.CampaignDirector", "path": "Assets/Scripts/Story/CampaignDirector.cs"},
                {"id": "save", "owner": "AdventureSaveSystem", "path": "Assets/Scripts/Save/AdventureSaveSystem.cs"},
            ],
        }
        path = self.root / "Documentation/Architecture/OWNERSHIP_CONTRACT.json"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(contract), encoding="utf-8")

    def test_accepts_valid_runtime_editor_and_test_assembly_graph(self):
        self.assertEqual([], audit_repository(self.root))

    def test_rejects_runtime_reference_to_editor_or_test_assemblies(self):
        path = self.root / "Assets/Scripts/DeadEarth.Runtime.asmdef"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["references"].append("DeadEarth.Editor")
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("DeadEarth.Runtime" in item and "forbidden" in item.lower() for item in errors), errors)

    def test_requires_editor_assembly_to_be_editor_only_and_depend_on_runtime(self):
        path = self.root / "Assets/Editor/DeadEarth.Editor.asmdef"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["includePlatforms"] = []
        data["references"] = []
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("required reference" in item.lower() for item in errors), errors)
        self.assertTrue(any("includePlatforms" in item for item in errors), errors)

    def test_playmode_tests_cannot_depend_on_editor_or_editmode_assembly(self):
        path = self.root / "Assets/Tests/PlayMode/DeadEarth.PlayTests.asmdef"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["references"].append("DeadEarth.Editor")
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("DeadEarth.PlayTests" in item and "forbidden" in item.lower() for item in errors), errors)

    def test_rejects_missing_canonical_owner(self):
        (self.root / "Assets/Scripts/App/GameFlowController.cs").unlink()
        errors = audit_repository(self.root)
        self.assertTrue(any("GameFlowController" in item for item in errors), errors)

    def test_rejects_duplicate_owner_declaration(self):
        self._write_owner("Assets/Scripts/Legacy/OldFlow.cs", "DeadEarth.App", "GameFlowController")
        errors = audit_repository(self.root)
        self.assertTrue(any("GameFlowController" in item and "exactly once" in item for item in errors), errors)

    def test_rejects_owner_declared_outside_its_canonical_file(self):
        self._write_owner("Assets/Scripts/Legacy/OldCampaign.cs", "DeadEarth.Story", "CampaignDirector")
        (self.root / "Assets/Scripts/Story/CampaignDirector.cs").unlink()
        errors = audit_repository(self.root)
        self.assertTrue(any("CampaignDirector" in item for item in errors), errors)

    def test_rejects_duplicate_or_missing_assembly_names(self):
        path = self.root / "Assets/Editor/DeadEarth.Editor.asmdef"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["name"] = "DeadEarth.Runtime"
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("assembly name" in item.lower() for item in errors), errors)

    def test_contract_cannot_drop_a_required_assembly_boundary(self):
        path = self.root / "Documentation/Architecture/OWNERSHIP_CONTRACT.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["assemblies"] = [a for a in data["assemblies"] if a["name"] != "DeadEarth.PlayTests"]
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("missing required assembly contract" in item.lower() for item in errors), errors)

    def test_contract_cannot_drop_a_required_system_owner(self):
        path = self.root / "Documentation/Architecture/OWNERSHIP_CONTRACT.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["systems"] = [s for s in data["systems"] if s["id"] != "campaign"]
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("missing required system owner" in item.lower() for item in errors), errors)

    def test_rejects_owner_duplicate_in_editor_production_source(self):
        self._write_owner("Assets/Editor/DuplicateFlowOwner.cs", "DeadEarth.App", "GameFlowController")
        errors = audit_repository(self.root)
        self.assertTrue(any("GameFlowController" in item and "exactly once" in item for item in errors), errors)

    def test_rejects_an_unreviewed_dependency_reference(self):
        path = self.root / "Assets/Scripts/DeadEarth.Runtime.asmdef"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["references"].append("VContainer")
        path.write_text(json.dumps(data), encoding="utf-8")
        errors = audit_repository(self.root)
        self.assertTrue(any("unreviewed reference" in item.lower() and "VContainer" in item for item in errors), errors)


if __name__ == "__main__":
    unittest.main()
