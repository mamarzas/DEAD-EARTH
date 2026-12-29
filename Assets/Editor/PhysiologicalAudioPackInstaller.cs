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
    /// Installs only the sixteen checksum-pinned physiological clips referenced by
    /// NeuroBodyAudio. Unknown audio is never overwritten and no scene/runtime mapping changes.
    /// </summary>
    public static class PhysiologicalAudioPackInstaller
    {
        private const string ArchiveUrl =
            "https://d2ol7oe51mr4n9.cloudfront.net/user_3JtD94FKMKgTaCZUmE6EppR4DAv/b6d7be1d-68b9-4d70-add4-724f1f508152.zip";
        private const string ArchiveRoot = "DEAD_EARTH_Physiological_Audio_v1_Package/";
        private const string NeuroBodyAudioPath = "Assets/Scripts/Audio/NeuroBodyAudio.cs";
        private const string ReportPath = "Documentation/Production/Reports/PhysiologicalAudioInstallReport.json";
        private const int DownloadTimeoutMs = 120000;
        private const long MaxArchiveBytes = 32L * 1024L * 1024L;
        private const long MaxWavBytes = 8L * 1024L * 1024L;
        private const long MaxManifestBytes = 512L * 1024L;

        private sealed class ClipSpec
        {
            public readonly string FileName;
            public readonly string ResourcePath;
            public readonly string Category;
            public readonly bool Loop;
            public readonly string Sha256;
            public readonly float Duration;
            public readonly int TargetBpm;
            public ClipSpec(string fileName, string folder, string category, bool loop,
                string sha256, float duration, int targetBpm = 0)
            {
                FileName = fileName + ".wav";
                ResourcePath = "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/" + folder + "/" + fileName + ".wav";
                Category = category;
                Loop = loop;
                Sha256 = sha256;
                Duration = duration;
                TargetBpm = targetBpm;
            }
        }

        private static readonly ClipSpec[] Specs =
        {
            new ClipSpec("BR_Calm_Nasal_Loop", "BREATHING", "breathing", true,
                "7da23c3eeaca489c888ac7d75d1a0b33678615b093533c45ae0e7f47253be93c", 8.0f),
            new ClipSpec("BR_PostRun_Loop", "BREATHING", "breathing", true,
                "07aba5a890ef9608958630098dcbc7a49672a5a4531361ec8eb3845c191b8d01", 6.0f),
            new ClipSpec("BR_Aiming_Loop", "BREATHING", "breathing", true,
                "8ed384049a9bec81091c68c53a3457b730f6d94f9382deb61644c06ca3fa1c1b", 10.0f),
            new ClipSpec("BR_Stealth_Loop", "BREATHING", "breathing", true,
                "abbf0a1ce292556e5bc0ae557c5bbf2f906169afba8af1726fefebc3808d7c49", 15.0f),
            new ClipSpec("BR_Combat_Panting_Loop", "BREATHING", "breathing", true,
                "a1788a8705cfed76da99f6c804d8996ea7edaf9675ca26ff4afc1288e44a32ff", 6.0f),
            new ClipSpec("BR_ChestWound_Loop", "BREATHING", "breathing", true,
                "8037c1ec6668860a08f323dcb53bdc5de0b25579b1812612ba621b519430dc5c", 8.0f),
            new ClipSpec("BR_EnvPressure_Loop", "BREATHING", "breathing", true,
                "fcbdcc5fa9d342e5e59297030cdf45fce4e15971394f5695b524f7be8da6bc4f", 10.0f),
            new ClipSpec("BR_DeepBreath", "BREATHING", "breathing", false,
                "288e2670ab617c6e51511c3e3f6c497394459c635ed260a19a728a3ed82f0431", 4.35f),
            new ClipSpec("BR_SuddenGasp", "BREATHING", "breathing", false,
                "3f3f953557d48a3de3f7dc434979a53f0c16e45bd65f08107598f0d83a63255d", 1.05f),
            new ClipSpec("BR_WaterExit_Gasp", "BREATHING", "breathing", false,
                "bbb28e18464eadabf51d9d5251e83e6c041dda8091460b477ebabea7d819041c", 2.05f),
            new ClipSpec("BR_Cough_Short", "BREATHING", "breathing", false,
                "5921690023d2a783b69775ce282d879329693d45114c3674dc26a6ed8946e1f3", 0.92f),
            new ClipSpec("BR_LiftHeavy_Exhale", "BREATHING", "breathing", false,
                "6a9fabe27ed5b49bd3d21dbab4aabf88a9b89b59df882db2e1b5c8f6575b1331", 1.55f),
            new ClipSpec("HB_Resting_60_90BPM_Loop", "HEARTBEAT", "heartbeat", true,
                "d349e52c83513ebd2f92224316081512e7d3b49e6cf5217fb251794266982505", 9.6f, 75),
            new ClipSpec("HB_Active_90_120BPM_Loop", "HEARTBEAT", "heartbeat", true,
                "e7a408c6dcdb954a300b416b3a412fc0ea2266d597a1cb648fe0b9df77da5016", 6.857146f, 105),
            new ClipSpec("HB_HighStress_120_150BPM_Loop", "HEARTBEAT", "heartbeat", true,
                "e9c243e9c9e7fb07ec6f2647d5abd940ac6cd572c539849b465f13e66a06e9cd", 5.333333f, 135),
            new ClipSpec("HB_Critical_150_180BPM_Loop", "HEARTBEAT", "heartbeat", true,
                "df52555bdcd8a46143d7bf3406cc0c0d6cd5144209a044ecb3eaa8c486da5eca", 4.363646f, 165)
        };

        [Serializable]
        private sealed class PackManifest
        {
            public int sample_rate_hz;
            public int channels;
            public string format;
            public ManifestEntry[] entries;
        }

        [Serializable]
        private sealed class ManifestEntry
        {
            public string file;
            public string category;
            public bool loop;
            public string sha256;
            public float duration_seconds;
            public int target_bpm;
            public int beats_per_loop;
            public int sample_rate_hz;
            public int channels;
            public string subtype;
        }

        private sealed class InstallPlan
        {
            public readonly Dictionary<ClipSpec, byte[]> Payloads = new Dictionary<ClipSpec, byte[]>();
            public readonly List<ClipSpec> AlreadyCurrent = new List<ClipSpec>();
            public readonly List<ClipSpec> ToInstall = new List<ClipSpec>();
        }

        private struct WavInfo
        {
            public int SampleRate;
            public int Channels;
            public int BitsPerSample;
            public long DataBytes;
            public double Duration;
        }

        [MenuItem("DEAD-EARTH/Audio/Install Physiological Audio Pack v1")]
        public static void Install()
        {
            var affectedPaths = new List<string> { ReportPath };
            foreach (ClipSpec spec in Specs)
                affectedPaths.Add(spec.ResourcePath);

            if (!EditorDestructiveOperationGuard.Confirm(
                "Download, checksum and install the sixteen physiological WAV masters into Resources. " +
                "Only the whitelisted physiological clip paths and their import metadata are touched; unrelated audio is preserved.",
                affectedPaths.ToArray()))
                return;

            string tempRoot = Path.Combine(Path.GetTempPath(),
                "DEAD_EARTH_Physiological_Audio_" + Guid.NewGuid().ToString("N"));
            List<string> newlyWritten = new List<string>();
            try
            {
                ValidateRuntimeContract();
                Directory.CreateDirectory(tempRoot);
                string archivePath = Path.Combine(tempRoot, "PhysiologicalAudio.zip");

                EditorUtility.DisplayProgressBar("Physiological Audio",
                    "Downloading and verifying the 16-clip audio pack…", 0.06f);
                DownloadArchive(archivePath);

                InstallPlan plan = BuildPlan(archivePath);
                if (plan.ToInstall.Count == 0)
                {
                    // The repository-side materializer may have placed the checksum-pinned WAVs
                    // before Unity opens the project. In that case the files already exist, but
                    // their Unity .meta/AudioImporter settings may still be defaults. Always run
                    // the importer configuration path before validating the all-current case.
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    ConfigureImporters();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                    List<string> checks = ValidateImportedAssets();
                    WriteReport(checks.Count == 0, plan, checks);
                    if (checks.Count == 0)
                        Debug.Log("[DEAD-EARTH Physiological Audio] All 16 clips are current; importer settings and resource validation passed.");
                    else
                        Debug.LogError("[DEAD-EARTH Physiological Audio] Validation failed:\n" +
                                       string.Join("\n", checks));
                    return;
                }

                CommitPlan(plan, tempRoot, newlyWritten);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporters();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                List<string> failures = ValidateImportedAssets();
                if (failures.Count > 0)
                {
                    RollbackNewFiles(newlyWritten);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    WriteReport(false, plan, failures);
                    Debug.LogError("[DEAD-EARTH Physiological Audio] Installation rolled back after import validation failed:\n" +
                                   string.Join("\n", failures));
                    return;
                }

                WriteReport(true, plan, failures);
                Debug.Log("[DEAD-EARTH Physiological Audio] STRUCTURAL PASS: all 16 physiological clips " +
                          "are installed, checksummed, mono 48 kHz PCM24 at source and imported as " +
                          "48 kHz mono Vorbis. Listening QA, state-transition Play Mode and Android profiling remain separate gates.");
            }
            catch (Exception exception)
            {
                RollbackNewFiles(newlyWritten);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.LogError("[DEAD-EARTH Physiological Audio] Installation failed safely: " + exception);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                TryDeleteDirectory(tempRoot);
            }
        }

        [MenuItem("DEAD-EARTH/Audio/Validate Physiological Audio Pack v1")]
        public static void ValidateOnly()
        {
            try
            {
                ValidateRuntimeContract();
                List<string> failures = ValidateImportedAssets();
                if (failures.Count == 0)
                    Debug.Log("[DEAD-EARTH Physiological Audio] VALIDATION PASS: all 16 clips, Resource paths, " +
                              "48 kHz mono settings, durations and SHA-256 values passed.");
                else
                    Debug.LogError("[DEAD-EARTH Physiological Audio] VALIDATION FAIL:\n" +
                                   string.Join("\n", failures));
            }
            catch (Exception exception)
            {
                Debug.LogError("[DEAD-EARTH Physiological Audio] Validation failed: " + exception);
            }
        }

        private static void ValidateRuntimeContract()
        {
            if (!File.Exists(NeuroBodyAudioPath))
                throw new FileNotFoundException("NeuroBodyAudio source is missing.", NeuroBodyAudioPath);

            string source = File.ReadAllText(NeuroBodyAudioPath, Encoding.UTF8);
            foreach (ClipSpec spec in Specs)
            {
                string folder = spec.Category == "heartbeat" ? "HEARTBEAT" : "BREATHING";
                string name = Path.GetFileNameWithoutExtension(spec.FileName);
                string expected = "Load(\"PLAYER/" + folder + "\", \"" + name + "\")";
                if (source.IndexOf(expected, StringComparison.Ordinal) < 0)
                    throw new InvalidDataException("NeuroBodyAudio resource contract changed or is missing: " + expected);
            }

            if (!File.Exists("Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"))
                throw new FileNotFoundException("The canonical DEAD-EARTH audio manifest is missing.",
                    "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json");
        }

        private static void DownloadArchive(string destination)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ArchiveUrl);
            request.Method = "GET";
            request.Timeout = DownloadTimeoutMs;
            request.ReadWriteTimeout = DownloadTimeoutMs;
            request.UserAgent = "DEAD-EARTH-Unity-Editor-PhysiologicalAudioInstaller/1.0";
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

            long size = new FileInfo(destination).Length;
            if (size < 1024 || size > MaxArchiveBytes)
                throw new InvalidDataException("Physiological audio ZIP size is outside the allowed range.");
        }

        private static InstallPlan BuildPlan(string archivePath)
        {
            InstallPlan plan = new InstallPlan();
            using (FileStream file = File.OpenRead(archivePath))
            using (ZipArchive zip = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                ZipArchiveEntry manifestEntry = zip.GetEntry(ArchiveRoot + "manifest.json");
                if (manifestEntry == null || manifestEntry.Length <= 2 || manifestEntry.Length > MaxManifestBytes)
                    throw new InvalidDataException("Physiological audio manifest is missing or oversized.");

                PackManifest manifest;
                using (Stream stream = manifestEntry.Open())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    manifest = JsonUtility.FromJson<PackManifest>(reader.ReadToEnd());

                ValidatePackManifest(manifest);
                if (manifest.entries.Length != Specs.Length)
                    throw new InvalidDataException("Manifest must contain exactly sixteen audio entries.");

                foreach (ClipSpec spec in Specs)
                {
                    string archiveEntryName = ArchiveRoot + spec.ResourcePath;
                    ZipArchiveEntry entry = zip.GetEntry(archiveEntryName);
                    if (entry == null || entry.Length < 1024 || entry.Length > MaxWavBytes)
                        throw new InvalidDataException("Missing or invalid WAV ZIP entry: " + archiveEntryName);

                    ManifestEntry metadata = Array.Find(manifest.entries,
                        x => x != null && x.file == spec.ResourcePath);
                    if (metadata == null)
                        throw new InvalidDataException("Package manifest does not declare " + spec.ResourcePath);
                    ValidateManifestEntry(metadata, spec);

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
                            ". Expected " + spec.Sha256 + ", received " + actualHash + ".");

                    WavInfo wav = ValidatePcm24Wav(bytes, spec.FileName);
                    if (Math.Abs(wav.Duration - spec.Duration) > 0.00004)
                        throw new InvalidDataException(spec.FileName + " duration differs from the pinned pack manifest.");

                    string destination = spec.ResourcePath;
                    string oggPath = Path.ChangeExtension(destination, ".ogg");
                    if (File.Exists(oggPath))
                        throw new IOException("An OGG asset already uses this Resources key: " + oggPath +
                            ". Refusing an ambiguous WAV/OGG duplicate.");

                    if (File.Exists(destination))
                    {
                        string currentHash = Sha256(File.ReadAllBytes(destination));
                        if (string.Equals(currentHash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                            plan.AlreadyCurrent.Add(spec);
                        else
                            throw new IOException("Refusing to overwrite unknown or artist-authored audio: " + destination);
                    }
                    else
                    {
                        plan.ToInstall.Add(spec);
                    }

                    plan.Payloads.Add(spec, bytes);
                }
            }
            return plan;
        }

        private static void ValidatePackManifest(PackManifest manifest)
        {
            if (manifest == null || manifest.entries == null ||
                manifest.sample_rate_hz != 48000 || manifest.channels != 1 ||
                manifest.format != "WAV PCM24")
                throw new InvalidDataException("Expected mono 48 kHz WAV PCM24 physiological pack.");
        }

        private static void ValidateManifestEntry(ManifestEntry entry, ClipSpec spec)
        {
            if (entry.category != spec.Category || entry.loop != spec.Loop ||
                entry.sha256 != spec.Sha256 || entry.sample_rate_hz != 48000 ||
                entry.channels != 1 || entry.subtype != "PCM_24" ||
                Math.Abs(entry.duration_seconds - spec.Duration) > 0.00004)
                throw new InvalidDataException("Manifest contract mismatch for " + spec.FileName + ".");

            if (spec.Category == "heartbeat")
            {
                if (entry.target_bpm != spec.TargetBpm || entry.beats_per_loop != 12 ||
                    Math.Abs(spec.Duration - 720.0 / spec.TargetBpm) > 0.00004)
                    throw new InvalidDataException("Heartbeat BPM/period contract mismatch for " + spec.FileName + ".");
            }
            else if (entry.target_bpm != 0)
            {
                throw new InvalidDataException("Breathing asset unexpectedly declares a BPM target: " + spec.FileName);
            }
        }

        private static WavInfo ValidatePcm24Wav(byte[] bytes, string name)
        {
            if (bytes == null || bytes.Length < 44 ||
                Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
                throw new InvalidDataException("Invalid RIFF/WAVE header for " + name + ".");

            int offset = 12;
            bool foundFormat = false;
            long dataBytes = 0;
            int format = 0, channels = 0, sampleRate = 0, blockAlign = 0, bits = 0;
            while (offset + 8 <= bytes.Length)
            {
                string chunkId = Encoding.ASCII.GetString(bytes, offset, 4);
                uint chunkSize = BitConverter.ToUInt32(bytes, offset + 4);
                long chunkStart = offset + 8L;
                if (chunkStart + chunkSize > bytes.Length)
                    throw new InvalidDataException("WAV chunk exceeds file bounds in " + name + ".");

                if (chunkId == "fmt ")
                {
                    if (chunkSize < 16)
                        throw new InvalidDataException("WAV fmt chunk is truncated in " + name + ".");
                    format = BitConverter.ToUInt16(bytes, offset + 8);
                    channels = BitConverter.ToUInt16(bytes, offset + 10);
                    sampleRate = (int)BitConverter.ToUInt32(bytes, offset + 12);
                    blockAlign = BitConverter.ToUInt16(bytes, offset + 20);
                    bits = BitConverter.ToUInt16(bytes, offset + 22);
                    foundFormat = true;
                }
                else if (chunkId == "data")
                {
                    dataBytes = chunkSize;
                }

                long next = chunkStart + chunkSize + (chunkSize & 1u);
                if (next > int.MaxValue) break;
                offset = (int)next;
            }

            if (!foundFormat || format != 1 || channels != 1 || sampleRate != 48000 ||
                blockAlign != 3 || bits != 24 || dataBytes <= 0 || dataBytes % blockAlign != 0)
                throw new InvalidDataException("Expected mono 48 kHz PCM24 WAV data for " + name + ".");

            return new WavInfo
            {
                SampleRate = sampleRate,
                Channels = channels,
                BitsPerSample = bits,
                DataBytes = dataBytes,
                Duration = (double)dataBytes / (sampleRate * blockAlign)
            };
        }

        private static void CommitPlan(InstallPlan plan, string tempRoot, List<string> newlyWritten)
        {
            foreach (ClipSpec spec in plan.ToInstall)
                EnsureFolder(Path.GetDirectoryName(spec.ResourcePath).Replace('\\', '/'));

            int index = 0;
            foreach (ClipSpec spec in plan.ToInstall)
            {
                string destination = spec.ResourcePath;
                if (File.Exists(destination))
                    throw new IOException("Destination appeared during commit; refusing overwrite: " + destination);

                string staged = Path.Combine(tempRoot, spec.FileName + ".verified");
                byte[] bytes = plan.Payloads[spec];
                File.WriteAllBytes(staged, bytes);
                if (!string.Equals(Sha256(File.ReadAllBytes(staged)), spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Staged-file checksum mismatch for " + spec.FileName);

                File.Copy(staged, destination, false);
                newlyWritten.Add(destination);
                index++;
                EditorUtility.DisplayProgressBar("Physiological Audio",
                    "Installing " + index + " / " + plan.ToInstall.Count + ": " + spec.FileName,
                    0.45f + 0.35f * index / Math.Max(1, plan.ToInstall.Count));
            }
        }

        private static void ConfigureImporters()
        {
            foreach (ClipSpec spec in Specs)
            {
                string path = spec.ResourcePath.Replace('\\', '/');
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                    throw new InvalidOperationException("Unity did not create an AudioImporter for " + path);

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.quality = 0.85f;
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
            foreach (ClipSpec spec in Specs)
            {
                string assetPath = spec.ResourcePath.Replace('\\', '/');
                if (!File.Exists(spec.ResourcePath))
                {
                    failures.Add("Missing WAV: " + spec.ResourcePath);
                    continue;
                }

                string hash = Sha256(File.ReadAllBytes(spec.ResourcePath));
                if (!string.Equals(hash, spec.Sha256, StringComparison.OrdinalIgnoreCase))
                    failures.Add("Installed checksum mismatch: " + spec.FileName);

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                if (clip == null)
                {
                    failures.Add("Unity did not import AudioClip: " + assetPath);
                    continue;
                }
                if (clip.frequency != 48000 || clip.channels != 1)
                    failures.Add(spec.FileName + " imported as " + clip.frequency + " Hz / " +
                        clip.channels + " channels; expected 48000 Hz / mono.");
                if (Mathf.Abs(clip.length - spec.Duration) > 0.025f)
                    failures.Add(spec.FileName + " imported duration is " + clip.length.ToString("F5") +
                        " s; expected " + spec.Duration.ToString("F5") + " s.");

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
                    failures.Add("AudioImporter settings mismatch: " + spec.FileName);
            }
            return failures;
        }

        private static void WriteReport(bool passed, InstallPlan plan, List<string> failures)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), ReportPath));
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            StringBuilder json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"pack\": \"DEAD-EARTH Physiological Audio v1\",");
            json.AppendLine("  \"checkedAtUtc\": \"" + DateTime.UtcNow.ToString("o") + "\",");
            json.AppendLine("  \"structuralPass\": " + (passed ? "true" : "false") + ",");
            json.AppendLine("  \"expectedClips\": " + Specs.Length + ",");
            json.AppendLine("  \"newlyInstalled\": " + (plan == null ? 0 : plan.ToInstall.Count) + ",");
            json.AppendLine("  \"alreadyCurrent\": " + (plan == null ? 0 : plan.AlreadyCurrent.Count) + ",");
            json.AppendLine("  \"sampleRateHz\": 48000,");
            json.AppendLine("  \"channels\": 1,");
            json.AppendLine("  \"sourceFormat\": \"PCM24 WAV\",");
            json.AppendLine("  \"importFormat\": \"Vorbis / CompressedInMemory\",");
            json.AppendLine("  \"failedChecks\": [");
            for (int i = 0; i < failures.Count; i++)
                json.AppendLine("    \"" + EscapeJson(failures[i]) + "\"" +
                    (i + 1 == failures.Count ? "" : ","));
            json.AppendLine("  ]");
            json.AppendLine("}");
            File.WriteAllText(fullPath, json.ToString(), Encoding.UTF8);
            AssetDatabase.Refresh(ImportAssetOptions.Default);
        }

        private static string EscapeJson(string value) =>
            (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"")
                .Replace("\r", "\\r").Replace("\n", "\\n");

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

        private static void RollbackNewFiles(List<string> paths)
        {
            if (paths == null) return;
            for (int i = paths.Count - 1; i >= 0; i--)
            {
                try
                {
                    if (File.Exists(paths[i])) File.Delete(paths[i]);
                    string meta = paths[i] + ".meta";
                    if (File.Exists(meta)) File.Delete(meta);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DEAD-EARTH Physiological Audio] Rollback could not remove " +
                                     paths[i] + ": " + exception.Message);
                }
            }
            paths.Clear();
        }

        private static void TryDeleteDirectory(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, true); }
            catch (Exception exception)
            {
                Debug.LogWarning("[DEAD-EARTH Physiological Audio] Temporary data cleanup failed: " +
                                 exception.Message);
            }
        }
    }
}
#endif
