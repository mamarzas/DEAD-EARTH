#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Installs the six authored Red Bay one-shot SFX that are already declared by
    /// audio_manifest.json. Only the six whitelisted WAV entries are extracted.
    /// Existing unrelated or artist-authored clips are never overwritten.
    /// </summary>
    public static class RedBayGeneratedSfxInstaller
    {
        private const string ArchiveUrl =
            "https://media.makemancer.com/makemancer/assets/e3dc0ef0-a745-4af8-8f73-2639a9c9648c.zip";
        private const string ArchiveRoot =
            "DEAD_EARTH_RedBay_Generated_Audio_v1_Package/SFX/Generated/";
        private const string ResourceRoot =
            "Assets/Resources/Audio/SFX/Generated";
        private const string AudioManifestPath =
            "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json";
        private const string ReportPath =
            "Documentation/Production/Reports/RedBayGeneratedSfxInstallReport.json";
        private const int DownloadTimeoutMs = 120000;

        private sealed class SfxSpec
        {
            public readonly string Id;
            public readonly string FileName;
            public readonly string ResourcesPath;
            public readonly string Bus;
            public readonly string Sha256;
            public readonly float FallbackDuration;
            public SfxSpec(string id, string fileName, string resourcesPath, string bus,
                string sha256, float fallbackDuration)
            {
                Id = id;
                FileName = fileName;
                ResourcesPath = resourcesPath;
                Bus = bus;
                Sha256 = sha256;
                FallbackDuration = fallbackDuration;
            }
        }

        private static readonly SfxSpec[] Specs =
        {
            new SfxSpec("et_echo_trace_pulse", "DE_EchoTrace_Pulse.wav",
                "SFX/Generated/DE_EchoTrace_Pulse", "ECHO_TRACE",
                "3dddd41bed84fcb4e95c12f5262723cd8bbb3e2fb710323a379e15365db2c0b8", 1.90f),
            new SfxSpec("et_three_impulse", "DE_ThreeImpulse_Signal.wav",
                "SFX/Generated/DE_ThreeImpulse_Signal", "ECHO_TRACE",
                "fdb376ae2fd8a0d214a40c1292763e24e2ce7d5b80720ac95ee1dc44b03c10d8", 2.30f),
            new SfxSpec("et_radio_carrier_lost", "DE_Radio_CarrierLost.wav",
                "SFX/Generated/DE_Radio_CarrierLost", "ECHO_TRACE",
                "2a4171d7a27a5db2564eba614961be0b5f4152e8a9c396605b831a46548c464e", 1.55f),
            new SfxSpec("int_evidence_seal", "DE_Evidence_Seal.wav",
                "SFX/Generated/DE_Evidence_Seal", "INTERACTION",
                "55173751700994aab29d2d3a94ef82b38e1f9f59e84f3a7423f2b0f924ba4d3c", 1.25f),
            new SfxSpec("m_quarantine_gate", "DE_Quarantine_Gate.wav",
                "SFX/Generated/DE_Quarantine_Gate", "MACHINERY",
                "e2ce659f92e1f23460f918145b5876032536dcdcca3965ca75d36d48eced6dcb", 3.10f),
            new SfxSpec("m_relay_power_on", "DE_Relay_PowerOn.wav",
                "SFX/Generated/DE_Relay_PowerOn", "MACHINERY",
                "e36baf1b36a20a111bd68bf9041cb85cf16da0ac77259bdc8201be84f26ec958", 2.80f)
        };

        [Serializable]
        private sealed class AudioManifestData
        {
            public int version;
            public int sampleRate;
            public AudioManifestEntry[] entries;
        }

        [Serializable]
        private sealed class AudioManifestEntry
        {
            public string id;
            public string resourcesPath;
            public string bus;
        }

        private sealed class InstallPlan
        {
            public readonly Dictionary<SfxSpec, byte[]> Payloads =
                new Dictionary<SfxSpec, byte[]>();
            public readonly List<SfxSpec> Missing = new List<SfxSpec>();
            public readonly List<SfxSpec> AlreadyCurrent = new List<SfxSpec>();
            public readonly List<SfxSpec> ReplaceFallbacks = new List<SfxSpec>();
        }

        [MenuItem("DEAD-EARTH/Audio/Install Red Bay Generated SFX Pack v1")]
        public static void Install()
        {
            var affectedPaths = new List<string> { AudioManifestPath, ReportPath };
            foreach (SfxSpec spec in Specs)
                affectedPaths.Add(DestinationPath(spec));

            if (!EditorDestructiveOperationGuard.Confirm(
                "Download and install the six checksum-pinned Red Bay one-shot SFX files, update their audio import settings and refresh the install report. " +
                "Only the listed generated SFX paths are candidates; a second exact-file confirmation is required before replacing known procedural fallback clips.",
                affectedPaths.ToArray()))
                return;

            try
            {
                ValidateManifestContract();
                string tempRoot = Path.Combine(Path.GetTempPath(),
                    "DEAD_EARTH_RedBay_SFX_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempRoot);
                string archivePath = Path.Combine(tempRoot, "RedBaySfxPack.zip");

                try
                {
                    EditorUtility.DisplayProgressBar("Red Bay Audio",
                        "Downloading six verified 48 kHz one-shot cues…", 0.08f);
                    DownloadArchive(archivePath);
                    InstallPlan plan = BuildAndValidatePlan(archivePath);
                    if (plan.ReplaceFallbacks.Count > 0)
                    {
                        string[] names = plan.ReplaceFallbacks.ConvertAll(x => x.FileName).ToArray();
                        bool replace = EditorUtility.DisplayDialog(
                            "Replace procedural fallback audio?",
                            "These existing clips match the exact mono / 48 kHz / duration signatures " +
                            "written by DeadEarthAssetBatchBuilder and will be replaced by the " +
                            "checksummed stereo masters:\n\n" + string.Join("\n", names) +
                            "\n\nUnrelated clips and non-matching files will not be overwritten.",
                            "Replace known fallbacks", "Cancel");
                        if (!replace)
                        {
                            Debug.LogWarning("[Red Bay Audio] Install cancelled; no project audio files were changed.");
                            return;
                        }
                    }

                    CommitFiles(plan, tempRoot);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    ConfigureAudioImporters();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                    List<string> failures = ValidateImportedAssets();
                    if (failures.Count > 0)
                    {
                        WriteReport(false, plan, failures);
                        Debug.LogError("[Red Bay Audio] Imported files failed validation:\n" +
                                       string.Join("\n", failures));
                        return;
                    }

                    WriteReport(true, plan, failures);
                    Debug.Log("[Red Bay Audio] STRUCTURAL PASS: six generated SFX clips are installed " +
                              "at Resources/SFX/Generated, hashes verified, manifest IDs/buses matched, " +
                              "and AudioImporter is configured for preserved 48 kHz stereo Vorbis. " +
                              "Listening mix, gameplay triggers, Play Mode and Android profiling remain separate QA gates.");
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                    TryDeleteDirectory(tempRoot);
                }
            }
            catch (Exception exception)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogError("[Red Bay Audio] Installation failed safely: " + exception);
            }
        }

        [MenuItem("DEAD-EARTH/Audio/Validate Red Bay Generated SFX Pack v1")]
        public static void ValidateOnly()
        {
            try
            {
                ValidateManifestContract();
                List<string> failures = ValidateImportedAssets();
                if (failures.Count == 0)
                    Debug.Log("[Red Bay Audio] VALIDATION PASS: six clips, 48 kHz stereo, four-second duration, " +
                              "hashes, Resource paths, buses and AudioImporter settings passed structural checks.");
                else
                    Debug.LogError("[Red Bay Audio] VALIDATION FAIL:\n" + string.Join("\n", failures));
            }
            catch (Exception exception)
            {
                Debug.LogError("[Red Bay Audio] Validation failed: " + exception);
            }
        }

        private static void DownloadArchive(string destination)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ArchiveUrl);
            request.Method = "GET";
            request.Timeout = DownloadTimeoutMs;
            request.ReadWriteTimeout = DownloadTimeoutMs;
            request.UserAgent = "DEAD-EARTH-Unity-Editor-AudioInstaller/1.0";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            {
                if (response.StatusCode != HttpStatusCode.OK)
                    throw new IOException("Audio archive download returned HTTP " + (int)response.StatusCode);
                using (Stream input = response.GetResponseStream())
                using (FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write))
                {
                    if (input == null) throw new IOException("Audio archive response had no body.");
                    input.CopyTo(output);
                }
            }
            FileInfo info = new FileInfo(destination);
            if (info.Length < 1024 || info.Length > 64L * 1024L * 1024L)
                throw new InvalidDataException("Audio ZIP size is outside the allowed 1 KiB–64 MiB range.");
        }

        private static InstallPlan BuildAndValidatePlan(string archivePath)
        {
            InstallPlan plan = new InstallPlan();
            using (FileStream file = File.OpenRead(archivePath))
            using (ZipArchive zip = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                foreach (SfxSpec spec in Specs)
                {
                    string entryName = ArchiveRoot + spec.FileName;
                    ZipArchiveEntry entry = zip.GetEntry(entryName);
                    if (entry == null)
                        throw new InvalidDataException("Required ZIP entry is missing: " + entryName);
                    if (entry.Length < 1024 || entry.Length > 16L * 1024L * 1024L)
                        throw new InvalidDataException("Unexpected WAV size for " + spec.FileName);

                    byte[] bytes;
                    using (Stream stream = entry.Open())
                    using (MemoryStream memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        bytes = memory.ToArray();
                    }

                    string actualHash = Sha256(bytes);
                    if (!string.Equals(actualHash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("SHA-256 mismatch for " + spec.FileName +
                            ". Expected " + spec.Sha256 + ", got " + actualHash + ".");
                    ValidatePcmWavHeader(bytes, spec.FileName);
                    plan.Payloads.Add(spec, bytes);

                    string destination = DestinationPath(spec);
                    string oggVariant = Path.ChangeExtension(destination, ".ogg");
                    if (File.Exists(oggVariant))
                        throw new IOException("An OGG clip already occupies the same Resources key: " +
                            oggVariant + ". Refusing to create an ambiguous WAV/OGG duplicate.");

                    if (!File.Exists(destination))
                    {
                        plan.Missing.Add(spec);
                        continue;
                    }

                    string existingHash = Sha256(File.ReadAllBytes(destination));
                    if (string.Equals(existingHash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        plan.AlreadyCurrent.Add(spec);
                        continue;
                    }

                    AssetDatabase.ImportAsset(destination.Replace('\\', '/'),
                        ImportAssetOptions.ForceSynchronousImport);
                    AudioClip existingClip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                        destination.Replace('\\', '/'));
                    if (IsKnownProceduralFallback(existingClip, spec))
                    {
                        plan.ReplaceFallbacks.Add(spec);
                        continue;
                    }

                    throw new IOException("Refusing to overwrite non-matching existing audio file: " +
                        destination + ". Existing asset was preserved.");
                }
            }

            AudioManifestData manifest = LoadAudioManifest();
            foreach (SfxSpec spec in Specs)
            {
                AudioManifestEntry entry = Array.Find(manifest.entries ?? Array.Empty<AudioManifestEntry>(),
                    x => x != null && x.id == spec.Id);
                if (entry == null)
                    throw new InvalidDataException("audio_manifest.json has no entry for " + spec.Id);
                if (entry.resourcesPath != spec.ResourcesPath || entry.bus != spec.Bus)
                    throw new InvalidDataException("Manifest contract mismatch for " + spec.Id +
                        ": path=" + entry.resourcesPath + ", bus=" + entry.bus);
            }
            return plan;
        }

        private static void CommitFiles(InstallPlan plan, string tempRoot)
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Audio");
            EnsureFolder("Assets/Resources/Audio/SFX");
            EnsureFolder(ResourceRoot);

            int index = 0;
            foreach (SfxSpec spec in Specs)
            {
                byte[] bytes = plan.Payloads[spec];
                string destination = DestinationPath(spec);
                bool replace = plan.ReplaceFallbacks.Contains(spec);
                bool alreadyCurrent = plan.AlreadyCurrent.Contains(spec);
                if (alreadyCurrent) continue;

                string staged = Path.Combine(tempRoot, spec.FileName + ".verified");
                File.WriteAllBytes(staged, bytes);
                string stagedHash = Sha256(File.ReadAllBytes(staged));
                if (!string.Equals(stagedHash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Staged write hash mismatch for " + spec.FileName);

                if (File.Exists(destination) && !replace)
                    throw new IOException("Destination appeared during installation; refusing to overwrite " + destination);

                File.Copy(staged, destination, replace);
                index++;
                EditorUtility.DisplayProgressBar("Red Bay Audio",
                    "Installed " + index + " / " + Specs.Length + ": " + spec.FileName,
                    0.58f + 0.25f * index / Specs.Length);
            }
        }

        private static void ConfigureAudioImporters()
        {
            foreach (SfxSpec spec in Specs)
            {
                string path = AssetDatabasePath(spec);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                    throw new InvalidOperationException("Unity did not create an AudioImporter for " + path);

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.quality = 0.82f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;
                importer.loadInBackground = false;
                importer.preloadAudioData = true;
                importer.SaveAndReimport();
            }
        }

        private static List<string> ValidateImportedAssets()
        {
            List<string> failures = new List<string>();
            AudioManifestData manifest = LoadAudioManifest();
            if (manifest.sampleRate != 48000)
                failures.Add("Manifest sampleRate is not 48000 Hz.");

            foreach (SfxSpec spec in Specs)
            {
                string assetPath = AssetDatabasePath(spec);
                string filePath = DestinationPath(spec);
                if (!File.Exists(filePath))
                {
                    failures.Add("Missing WAV: " + filePath);
                    continue;
                }

                string hash = Sha256(File.ReadAllBytes(filePath));
                if (!string.Equals(hash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    failures.Add("Installed file hash mismatch: " + spec.FileName);

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                if (clip == null)
                {
                    failures.Add("Unity failed to import AudioClip: " + assetPath);
                    continue;
                }
                if (clip.frequency != 48000)
                    failures.Add(spec.FileName + " imported at " + clip.frequency + " Hz, expected 48000 Hz.");
                if (clip.channels != 2)
                    failures.Add(spec.FileName + " imported with " + clip.channels + " channel(s), expected stereo.");
                if (Mathf.Abs(clip.length - 4.000229f) > 0.025f)
                    failures.Add(spec.FileName + " imported duration is " + clip.length.ToString("F4") +
                                 " s, expected approximately 4.0002 s.");

                AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (importer == null)
                {
                    failures.Add("Missing AudioImporter: " + assetPath);
                    continue;
                }
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate ||
                    settings.loadType != AudioClipLoadType.CompressedInMemory ||
                    settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                    importer.forceToMono || importer.loadInBackground || !importer.preloadAudioData)
                    failures.Add("AudioImporter settings do not match the Red Bay SFX profile: " + spec.FileName);

                AudioManifestEntry entry = Array.Find(manifest.entries ?? Array.Empty<AudioManifestEntry>(),
                    x => x != null && x.id == spec.Id);
                if (entry == null || entry.resourcesPath != spec.ResourcesPath || entry.bus != spec.Bus)
                    failures.Add("audio_manifest contract mismatch for " + spec.Id);
            }
            return failures;
        }

        private static void ValidateManifestContract()
        {
            AudioManifestData manifest = LoadAudioManifest();
            if (manifest.version != 1 || manifest.sampleRate != 48000)
                throw new InvalidDataException("Expected audio_manifest.json version 1 / 48 kHz.");
        }

        private static AudioManifestData LoadAudioManifest()
        {
            if (!File.Exists(AudioManifestPath))
                throw new FileNotFoundException("The existing audio manifest is missing.", AudioManifestPath);
            AudioManifestData manifest = JsonUtility.FromJson<AudioManifestData>(
                File.ReadAllText(AudioManifestPath, Encoding.UTF8));
            if (manifest == null || manifest.entries == null)
                throw new InvalidDataException("audio_manifest.json could not be parsed.");
            return manifest;
        }

        private static bool IsKnownProceduralFallback(AudioClip clip, SfxSpec spec)
        {
            // DeadEarthAssetBatchBuilder writes these six historical fallbacks as mono
            // 48 kHz clips with deterministic, event-specific durations. Only these
            // narrow signatures are eligible for an explicit replacement confirmation.
            return clip != null && clip.frequency == 48000 && clip.channels == 1 &&
                   Mathf.Abs(clip.length - spec.FallbackDuration) <= 0.035f;
        }

        private static void ValidatePcmWavHeader(byte[] bytes, string name)
        {
            if (bytes == null || bytes.Length < 44 ||
                Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE" ||
                Encoding.ASCII.GetString(bytes, 12, 4) != "fmt " ||
                BitConverter.ToUInt16(bytes, 20) != 1 ||
                BitConverter.ToUInt16(bytes, 22) != 2 ||
                BitConverter.ToUInt32(bytes, 24) != 48000 ||
                BitConverter.ToUInt16(bytes, 34) != 16)
                throw new InvalidDataException("WAV format validation failed for " + name +
                    ". Expected stereo 48 kHz PCM16.");
        }

        private static string DestinationPath(SfxSpec spec) =>
            ResourceRoot + "/" + spec.FileName;

        private static string AssetDatabasePath(SfxSpec spec) =>
            DestinationPath(spec).Replace('\\', '/');

        private static string Sha256(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder(digest.Length * 2);
                foreach (byte value in digest) builder.Append(value.ToString("x2"));
                return builder.ToString();
            }
        }

        private static void WriteReport(bool passed, InstallPlan plan, List<string> failures)
        {
            string reportFullPath = Path.GetFullPath(
                Path.Combine(Directory.GetCurrentDirectory(), ReportPath));
            string reportDirectory = Path.GetDirectoryName(reportFullPath);
            if (!string.IsNullOrEmpty(reportDirectory))
                Directory.CreateDirectory(reportDirectory);
            StringBuilder json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"pack\": \"Red Bay Generated SFX Pack v1\",");
            json.AppendLine("  \"installedAtUtc\": \"" + DateTime.UtcNow.ToString("o") + "\",");
            json.AppendLine("  \"structuralPass\": " + (passed ? "true" : "false") + ",");
            json.AppendLine("  \"sampleRateHz\": 48000,");
            json.AppendLine("  \"channels\": 2,");
            json.AppendLine("  \"durationSeconds\": 4.000229,");
            json.AppendLine("  \"installedOrAlreadyCurrent\": " +
                (plan == null ? 0 : plan.Missing.Count + plan.ReplaceFallbacks.Count + plan.AlreadyCurrent.Count) + ",");
            json.AppendLine("  \"failedChecks\": [");
            for (int i = 0; i < failures.Count; i++)
                json.AppendLine("    \"" + EscapeJson(failures[i]) + "\"" +
                    (i + 1 == failures.Count ? "" : ","));
            json.AppendLine("  ]");
            json.AppendLine("}");
            File.WriteAllText(reportFullPath, json.ToString(), Encoding.UTF8);
            AssetDatabase.Refresh(ImportAssetOptions.Default);
        }

        private static string EscapeJson(string value) =>
            (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"")
                .Replace("\r", "\\r").Replace("\n", "\\n");

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
                throw new InvalidOperationException("Cannot create folder: " + path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void TryDeleteDirectory(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, true); }
            catch (Exception exception) { Debug.LogWarning("[Red Bay Audio] Could not clean temporary data: " + exception.Message); }
        }
    }
}
#endif
