using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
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
            StringAssert.Contains("\"startDelaySeconds\": 0.85", impulsesEntry);
            StringAssert.Contains("\"transitionSeconds\": 9.0", blacktideEntry);

            string director = File.ReadAllText(Path.Combine(Application.dataPath,
                "Scripts/Audio/DeadEarthAudioDirector.cs"));
            StringAssert.Contains("incoming.PlayScheduled(scheduledStart)", director);
            StringAssert.Contains("activeMusicRequestKey", director);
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