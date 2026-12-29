"""Static safety contracts for the optional cloud Unity workstation scripts.

These tests do not claim that a real Windows/Unity environment was exercised.
"""
from pathlib import Path
import json
import hashlib
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "Tools" / "CloudUnityWorkstation"


class CloudUnityWorkstationContractTests(unittest.TestCase):
    def test_initializer_pins_repo_editor_and_limits_lfs_to_runtime_assets(self):
        source = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_text(encoding="utf-8")
        for required in (
            "mamarzas/DEAD-EARTH", "6000.7.1f1",
            "ProjectSettings\\ProjectVersion.txt", "GIT_LFS_SKIP_SMUDGE",
            "'lfs', 'fetch'", "--include=Assets/ArtSource/Characters/Ajax/**", "AssetStaging",
            "Where-Object { $_.Length -lt 1024 }",
        ):
            self.assertIn(required, source)
        for forbidden in ("git reset --hard", "git clean -xfd", "git push"):
            self.assertNotIn(forbidden, source.lower())

    def test_initializer_uses_documented_ready_wait_for_pipeline_domain_reload(self):
        source = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_text(encoding="utf-8")
        self.assertIn("'status', '--until-ready'", source)
        self.assertIn("'wait', 'ready'", source)
        self.assertEqual(source.count("'status', '--until-ready'"), 1)
        self.assertEqual(source.count("'wait', 'ready'"), 1)

    def test_initializer_requires_explicit_pipeline_and_codex_install_switches(self):
        source = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_text(encoding="utf-8")
        for required in (
            "[switch]$InstallPipeline", "if ($InstallPipeline)",
            "[switch]$InstallCodex", "if ($InstallCodex)",
            "'pipeline', 'install'", "'marketplace', 'add', 'Unity-Technologies/unity-agent-plugin'",
            "'add', 'unity@unity-agent-plugin'", "unity preflight --format json", "'license'", "'terms'",
            "com.unity.pipeline", "pipelineServer", "127.0.0.1", "0.8.0",
            "unity --version", "unityCliVersion",
            "@('login')", "@('login', 'status')", "'Unity.CLI'", "'wait', 'ready'",
            "LicenseAndTermsConfirmed", "type YES to continue",
            "'status', '--until-ready'",
        ):
            self.assertIn(required, source)

    def test_playmode_driver_uses_exact_branch_and_proves_live_game_loop(self):
        source = (TOOLS / "Start-PlayMode.ps1").read_text(encoding="utf-8")
        for required in (
            "feature/cloud-unity-workstation-refresh-2026-12-29",
            "pipeline', 'editors", "safeMode", "$DetectedProperty = $SafeModeNode.PSObject.Properties['detected']", "safeMode=null", "$PlayMode -ne 'stopped'",
            "editor.playmode', 'start", "Time.frameCount",
            "playerLoopTicking",
            "'command', 'capture', 'game_view'", "--output-path",
            "pipelineServer", "127.0.0.1", "com.unity.pipeline", "0.8.0",
            "--project-path", "autoTick", "did not prove a live Player Loop", "Unexpected repository origin",
        ):
            self.assertIn(required, source)

    def test_stop_restores_original_editor_tick_and_only_its_session(self):
        source = (TOOLS / "Stop-PlayMode.ps1").read_text(encoding="utf-8")
        for required in (
            "editor.playmode stop", "autoTick",
            "--enabled false", "play-session.json", "startedByScript",
            "worktree branch changed", "unity wait ready",
        ):
            self.assertIn(required, source)

    def test_runbook_has_no_chicken_and_egg_and_preserves_game_context(self):
        source = (ROOT / "Documentation" / "CLOUD_UNITY_WORKSTATION.md").read_text(encoding="utf-8")
        for required in (
            "6000.7.1f1", "URP 17.7.0", "com.unity.pipeline",
            "127.0.0.1", "Chapter 01", "AssetStaging", "main",
            "Play Mode", "Always On", "Codex", "-InstallPipeline",
            "-InstallCodex", "githubusercontent.com/mamarzas/DEAD-EARTH",
            "نباید Merge شود", "CLOUD_UNITY_AGENT_FIRST_RUN.md", "-InstallAndroidModule",
        ):
            self.assertIn(required, source)

    def test_first_run_procedure_requires_canonical_scene_evidence_and_live_interaction(self):
        source = (ROOT / "Documentation" / "CLOUD_UNITY_AGENT_FIRST_RUN.md").read_text(encoding="utf-8")
        for required in (
            "EditorBuildSettings.asset", "Chapter 01", "Time.frameCount",
            "frameCount", "playerLoopTicking", "Shadow Stream",
            "صحنهٔ شروع را حدس نزن", "full-auto",
            "Android", "main",
        ):
            self.assertIn(required, source)

    def test_runbook_explicitly_forbids_public_pipeline_tunnels(self):
        source = (ROOT / "Documentation" / "CLOUD_UNITY_WORKSTATION.md").read_text(encoding="utf-8")
        for required in ("Do not expose Pipeline", "reverse proxy", "railway tunnel", "ssh forwarding"):
            self.assertIn(required.lower(), source.lower())

    def test_helpers_refuse_noncanonical_project_or_unverified_pipeline_binding(self):
        start = (TOOLS / "Start-PlayMode.ps1").read_text(encoding="utf-8")
        init = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_text(encoding="utf-8")
        for source in (start, init):
            self.assertIn("127.0.0.1", source)
            self.assertIn("localhost", source)
            self.assertIn("refusing to assume a safe network binding", source.lower())
        self.assertIn("$ExpectedBranch = 'feature/cloud-unity-workstation-refresh-2026-12-29'", start)
        self.assertIn("$RepositoryBranch = 'feature/cloud-unity-workstation-refresh-2026-12-29'", init)

    def test_initializer_never_mutates_git_history_or_switches_user_branches(self):
        source = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_text(encoding="utf-8").lower()
        for forbidden in ("-Arguments @('reset'", "-Arguments @('clean'", "-Arguments @('checkout'", "-Arguments @('switch'", "-Arguments @('commit'", "-Arguments @('push'"):
            self.assertNotIn(forbidden, source)
        self.assertIn("$dirtyentries = @(& git -c $projectroot status --porcelain", source)


    def test_unity_ci_does_not_fetch_quarantined_staging_lfs(self):
        workflow = (ROOT / ".github" / "workflows" / "unity-ci.yml").read_text(encoding="utf-8")
        boundary = (ROOT / "scripts" / "validate_runtime_lfs_boundary.py").read_text(encoding="utf-8")
        self.assertNotIn("lfs: true", workflow)
        self.assertGreaterEqual(workflow.count("lfs: false"), 3)
        self.assertGreaterEqual(workflow.count("validate_runtime_lfs_boundary.py"), 2)
        self.assertIn("AssetStaging/", boundary)
        self.assertIn("ArtSource/", boundary)
        self.assertIn("Assets/ArtSource/Characters/Ajax/AjaxReference.glb", boundary)
        self.assertIn("Assets/ArtSource/Characters/Ajax/AjaxRigged.glb", boundary)
        self.assertIn("Assets/", boundary)
        self.assertIn('--include="Assets/ArtSource/Characters/Ajax/**"', workflow)
        self.assertIn("git", boundary)
        self.assertIn("lfs", boundary)

    def test_lightning_free_studio_bootstrap_is_branch_scoped_and_static_only(self):
        source = (TOOLS / "Initialize-Lightning-FreeStudio.sh").read_text(encoding="utf-8")
        for required in (
            "feature/cloud-unity-workstation-refresh-2026-12-29",
            "mamarzas/DEAD-EARTH.git",
            "GIT_LFS_SKIP_SMUDGE=1",
            "apt-get install -y git-lfs",
            "git lfs version",
            'git config --local filter.lfs.clean cat',
            'git config --local filter.lfs.smudge cat',
            'git config --local filter.lfs.required false',
            "validate_runtime_lfs_boundary.py",
            "python3 -m unittest discover -s scripts/tests",
            "python3 -m unittest discover -s Tools/tests",
            "validate_campaign_mission_scenes.py",
            "validate_repo.py",
            "git diff --check",
            "git status --porcelain",
        ):
            self.assertIn(required, source)
        for forbidden in ("git reset", "git clean", "git checkout", "git switch", "git commit", "git push", "git lfs install", "noVNC", "ngrok"):
            self.assertNotIn(forbidden, source)
        free_doc = (ROOT / "Documentation" / "FREE_CLOUD_COMPUTE_ASSESSMENT.md").read_text(encoding="utf-8")
        self.assertIn("Lightning AI Free Studio", free_doc)
        self.assertIn('curl -fsSLo "$HOME/Initialize-Lightning-FreeStudio.sh"', free_doc)
        self.assertIn('bash "$HOME/Initialize-Lightning-FreeStudio.sh"', free_doc)
        self.assertIn("اسکریپت را مستقیماً از شبکه به Bash Pipe نکن", free_doc)
        self.assertIn("Lightning را Unity Editor Desktop یا محیط قابل", free_doc)
        self.assertIn("نمی‌نامیم", free_doc)
        self.assertIn("هر 4 ساعت Restart", free_doc)
        self.assertIn("Auto-sleep پیش‌فرض Studio در راهنمای جاری 10 دقیقه Idle است", free_doc)
        self.assertIn("/teamspace/studios/this_studio", free_doc)
        self.assertIn("Named-user license", free_doc)
        self.assertIn("Floating License Server", free_doc)
        self.assertIn("GPU به VM اضافه نمی‌شود", free_doc)
        self.assertIn("Windows Server VM ساخته نمی‌شود", free_doc)


    def test_lightning_unity_host_probe_is_read_only_and_fails_closed(self):
        source = (TOOLS / "Probe-Lightning-Unity-Host.sh").read_text(encoding="utf-8")
        for required in (
            "/etc/os-release", '"24.04"', '"26.04"', "x86_64",
            "/.dockerenv", "/run/.containerenv", "systemd-detect-virt",
            "nvidia-smi --query-gpu=name,driver_version,memory.total",
            "CPU_CORES", "RAM_KIB", "FREE_KIB", "Xorg", "gnome-session",
            "x11vnc", "websockify", "lightning-unity-host-probe.json",
            "candidate-not-validated", "NOT A QUALIFIED UNITY DESKTOP HOST",
            'export PROBE_FAILURES="$FAILURES" PROBE_WARNINGS="$WARNINGS"',
        ):
            self.assertIn(required, source)
        for forbidden in (
            "apt-get install", "curl ", "wget ", "unity install",
            "ngrok", "localhost.run", "git clone", "git push",
        ):
            self.assertNotIn(forbidden, source)
        self.assertIn("container/emulation/compatibility layer", source.lower())

    def test_lightning_ci_rehearses_the_real_bootstrap_without_lfs_or_paid_gpu(self):
        workflow = (ROOT / ".github" / "workflows" / "cloud-unity-workstation-contract.yml").read_text(encoding="utf-8")
        self.assertIn("lightning-free-bootstrap-rehearsal", workflow)
        self.assertIn("DEAD_EARTH_ROOT:", workflow)
        self.assertIn("bash Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh", workflow)
        self.assertIn("lfs: false", workflow)
        self.assertIn("bash -n Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh && bash -n Tools/CloudUnityWorkstation/Probe-Lightning-Unity-Host.sh", workflow)
        self.assertIn("Verify the Unity host probe refuses a runner without a GPU", workflow)
        self.assertIn('"$probe_status" -ne 2', workflow)
        self.assertIn("lightning-unity-host-probe.json", workflow)


    def test_dotnet_roslyn_gate_outputs_are_ignored(self):
        ignore = (ROOT / ".gitignore").read_text(encoding="utf-8")
        self.assertIn("Tools/CSharpSyntaxGate/bin/", ignore)
        self.assertIn("Tools/CSharpSyntaxGate/obj/", ignore)

    def test_runbook_bootstrap_hash_matches_committed_script_bytes(self):
        source = (ROOT / "Documentation" / "CLOUD_UNITY_WORKSTATION.md").read_text(encoding="utf-8")
        script = (TOOLS / "Initialize-CloudUnityWorkstation.ps1").read_bytes()
        match = re.search(r"Initialize-CloudUnityWorkstation\.ps1:\s*`([0-9a-f]{64})`", source)
        self.assertIsNotNone(match, "Runbook must pin the exact bootstrap SHA-256")
        self.assertEqual(match.group(1), hashlib.sha256(script).hexdigest())


    def test_free_compute_assessment_does_not_promote_unverified_gpu_hours(self):
        source = (ROOT / "Documentation" / "FREE_CLOUD_COMPUTE_ASSESSMENT.md").read_text(encoding="utf-8")
        self.assertIn("موجودیِ همان حساب در Billing Dashboard", source)
        self.assertIn("اعتبار تبلیغاتی", source)
        self.assertIn("T4 16GB را 0.55 دلار", source)
        self.assertIn("L4 24GB را 0.79 دلار", source)
        self.assertNotIn("تا 80 ساعت اعتبار GPU رایگان", source)
        self.assertNotIn("75 ساعت T4 16GB", source)


    def test_codespaces_workspace_is_least_privilege_and_never_auto_runs_asset_transfer(self):
        config = json.loads((ROOT / ".devcontainer" / "devcontainer.json").read_text(encoding="utf-8"))
        self.assertIn("CPU-only", config["name"])
        self.assertEqual(config["hostRequirements"]["cpus"], 4)
        self.assertEqual(config["hostRequirements"]["memory"], "16gb")
        self.assertEqual(config["hostRequirements"]["storage"], "32gb")
        self.assertEqual(
            config["postCreateCommand"],
            "bash Tools/CloudUnityWorkstation/Initialize-Codespaces-FreeCPU.sh",
        )
        for key in ("postStartCommand", "onCreateCommand", "updateContentCommand"):
            self.assertNotIn(key, config)
        serialized = json.dumps(config, sort_keys=True)
        self.assertNotIn("DEAD-EARTH-ASSET-STAGING", serialized)
        self.assertNotIn("transfer-staging-lfs-codespaces.sh", serialized)
        self.assertIn("Documentation/CLOUD_UNITY_WORKSTATION.md", serialized)

        bootstrap = (TOOLS / "Initialize-Codespaces-FreeCPU.sh").read_text(encoding="utf-8")
        self.assertIn("git lfs install --local --skip-smudge", bootstrap)
        for forbidden in ("git lfs fetch", "git lfs push", "git push", "transfer-staging-lfs-codespaces.sh"):
            self.assertNotIn(forbidden, bootstrap)



    def test_codespaces_bootstrap_is_rehearsed_on_a_clean_linux_runner(self):
        workflow = (ROOT / ".github" / "workflows" / "cloud-unity-workstation-contract.yml").read_text(encoding="utf-8")
        self.assertIn("codespaces-bootstrap-rehearsal:", workflow)
        self.assertIn("GitHub Codespaces CPU bootstrap rehearsal (clean runner)", workflow)
        self.assertIn("ref: ${{ github.head_ref || github.ref_name }}", workflow)
        self.assertIn("bash Tools/CloudUnityWorkstation/Initialize-Codespaces-FreeCPU.sh", workflow)
        self.assertIn("working_tree_clean", workflow)
        self.assertIn("lfs: false", workflow)
    def test_existing_binary_blobs_are_excluded_from_lfs_filter_until_reviewed_migration(self):
        attributes = (ROOT / ".gitattributes").read_text(encoding="utf-8")
        boundary = (ROOT / "scripts" / "validate_runtime_lfs_boundary.py").read_text(encoding="utf-8")
        for path in (
            "Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/army_character_1.glb",
            "Assets/Resources/Models/AR4.bytes",
            "Assets/Resources/Environment/RedBay/Models/SM_Wall_Straight_4m.fbx",
        ):
            self.assertIn(f"{path} -filter -diff -merge -text", attributes)
        self.assertIn("git check-attr", boundary)
        self.assertIn("filter=lfs but stored as ordinary Git blob", boundary)

if __name__ == "__main__":
    unittest.main()
