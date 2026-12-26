using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using DeadEarth.Audio;
using DeadEarth.UI;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class AssetBatchContractTests
    {
        private static string ManifestPath =>
            Path.Combine(Application.dataPath, "Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json");

        [Test]
        public void InventoryIconIdsAreTwentyUniqueStableNames()
        {
            IReadOnlyList<string> ids = InventoryIconAtlas.AvailableIds;
            Assert.That(ids, Is.Not.Null);
            Assert.That(ids.Count, Is.EqualTo(20));
            Assert.That(ids.Distinct().Count(), Is.EqualTo(20));
            Assert.That(ids, Does.Contain("AmmoCrate"));
            Assert.That(ids, Does.Contain("EvidenceLocker"));
            Assert.That(ids, Does.Contain("FieldMap"));
        }

        [Test]
        public void GeneratedMusicAndStorySfxAreRegistered()
        {
            Assert.That(File.Exists(ManifestPath), Is.True, "Canonical audio manifest must exist.");
            string manifest = File.ReadAllText(ManifestPath);
            string[] ids =
            {
                "mus_three_impulses",
                "mus_blacktide_pressure",
                "et_three_impulse",
                "et_echo_trace_pulse",
                "m_relay_power_on",
                "int_evidence_seal",
                "m_quarantine_gate",
                "et_radio_carrier_lost"
            };

            foreach (string id in ids)
                StringAssert.Contains("\"id\": \"" + id + "\"", manifest, id);
        }

        [Test]
        public void ManifestAudioResourcesResolveDirectlyOrUseAnInstalledFallback()
        {
            Assert.That(File.Exists(ManifestPath), Is.True);
            AudioManifestBook book = JsonUtility.FromJson<AudioManifestBook>(
                File.ReadAllText(ManifestPath));
            Assert.That(book, Is.Not.Null);
            Assert.That(book.entries, Is.Not.Null);
            Dictionary<string, AudioManifestItem> byId = book.entries
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.id))
                .ToDictionary(entry => entry.id, entry => entry);

            foreach (AudioManifestItem entry in book.entries)
            {
                Assert.That(entry, Is.Not.Null);
                Assert.That(entry.resourcesPath, Is.Not.Empty,
                    "Manifest entry must have a Resources path: " + entry.id);
                AudioClip direct = Resources.Load<AudioClip>("Audio/" + entry.resourcesPath);
                if (direct) continue;

                Assert.That(entry.fallbackId, Is.Not.Null.And.Not.Empty,
                    "Missing manifest resource must declare an explicit fallback: " + entry.id);
                Assert.That(byId.ContainsKey(entry.fallbackId), Is.True,
                    "Fallback ID must exist in the same manifest: " + entry.id);
                AudioManifestItem fallback = byId[entry.fallbackId];
                Assert.That(fallback.fallbackId, Is.Null.Or.Empty,
                    "Fallbacks are intentionally one-hop to prevent cycles: " + entry.id);
                AudioClip fallbackClip = Resources.Load<AudioClip>("Audio/" + fallback.resourcesPath);
                Assert.That(fallbackClip, Is.Not.Null,
                    "Fallback resource must be imported and resolvable: " + entry.id +
                    " -> " + entry.fallbackId);
            }
        }

        [Test]
        public void Chapter01ScoreCuesUseDistinctOneShotSchedules()
        {
            Assert.That(File.Exists(ManifestPath), Is.True);
            string manifest = File.ReadAllText(ManifestPath);
            int impulses = manifest.IndexOf("\"id\": \"mus_three_impulses\"");
            int blacktide = manifest.IndexOf("\"id\": \"mus_blacktide_pressure\"");
            Assert.That(impulses, Is.GreaterThanOrEqualTo(0));
            Assert.That(blacktide, Is.GreaterThanOrEqualTo(0));

            string impulsesEntry = manifest.Substring(impulses,
                manifest.IndexOf("}", impulses) - impulses + 1);
            string blacktideEntry = manifest.Substring(blacktide,
                manifest.IndexOf("}", blacktide) - blacktide + 1);
            StringAssert.Contains("\"loop\": false", impulsesEntry);
            StringAssert.Contains("\"loop\": false", blacktideEntry);
            StringAssert.Contains("\"fallbackId\": \"mus_menu\"", impulsesEntry);
            StringAssert.Contains("\"fallbackId\": \"mus_suspense\"", blacktideEntry);
            StringAssert.Contains("\"startDelaySeconds\": 0.85", impulsesEntry);
            StringAssert.Contains("\"transitionSeconds\": 9", blacktideEntry);

            string director = File.ReadAllText(Path.Combine(Application.dataPath,
                "Scripts/Audio/DeadEarthAudioDirector.cs"));
            StringAssert.Contains("incoming.PlayScheduled(scheduledStart)", director);
            StringAssert.Contains("activeMusicRequestKey", director);
            StringAssert.Contains("activeMusic.loop == shouldLoop", director);
        }

        [Test]
        public void GeneratedAudioCuePathsRemainInResources()
        {
            string builderPath = Path.Combine(Application.dataPath, "Editor/DeadEarthAssetBatchBuilder.cs");
            Assert.That(File.Exists(builderPath), Is.True);
            string builder = File.ReadAllText(builderPath);
            StringAssert.Contains("WriteMusic(\"Three_Impulses\",false)", builder);
            StringAssert.Contains("WriteMusic(\"Blacktide_Pressure\",true)", builder);
            StringAssert.Contains("SfxRoot+\"/\"+name+\".wav\"", builder);
            StringAssert.Contains("ConfigureAudioImporters()", builder);
        }
    }
}