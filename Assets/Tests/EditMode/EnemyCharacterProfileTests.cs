using System.Collections.Generic;
using DeadEarth.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyCharacterProfileTests
    {
        [Test]
        public void ChapterOneCatalogHasFiftyUniqueBilingualProfilesWithOperationalIdentity()
        {
            TextAsset asset = Resources.Load<TextAsset>("EnemyProfiles/Chapter01");
            Assert.IsNotNull(asset);
            EnemyCharacterProfileBook book = EnemyCharacterProfileBook.Parse(asset.text);
            Assert.AreEqual(2, book.version);
            Assert.AreEqual(50, book.profiles.Length);

            var ids = new HashSet<string>();
            var callSigns = new HashSet<string>();
            var names = new HashSet<string>();
            foreach (EnemyCharacterProfile profile in book.profiles)
            {
                Assert.IsNotNull(profile);
                Assert.IsTrue(ids.Add(profile.id), "Duplicate profile ID: " + profile.id);
                Assert.IsTrue(callSigns.Add(profile.callSign), "Duplicate call sign: " + profile.callSign);
                Assert.IsTrue(names.Add(profile.displayNameEn), "Duplicate display name: " + profile.displayNameEn);
                Assert.IsNotEmpty(profile.callSign);
                Assert.IsNotEmpty(profile.displayNameEn);
                Assert.IsNotEmpty(profile.displayNameFa);
                Assert.IsNotEmpty(profile.biographyEn);
                Assert.IsNotEmpty(profile.biographyFa);
                Assert.IsNotEmpty(profile.taskEn);
                Assert.IsNotEmpty(profile.taskFa);
                Assert.IsNotEmpty(profile.archetypeId);
                Assert.IsNotEmpty(profile.squadId);
                Assert.AreEqual("redbay-command", profile.commandGroupId);
                Assert.IsNotEmpty(profile.knowledgeTier);
                Assert.IsNotEmpty(profile.routineStyle);
                Assert.GreaterOrEqual(profile.routinePauseMin, 0f);
                Assert.GreaterOrEqual(profile.routinePauseMax, profile.routinePauseMin);
                Assert.GreaterOrEqual(profile.riskTolerance, 0f);
                Assert.LessOrEqual(profile.riskTolerance, 1f);
                Assert.GreaterOrEqual(profile.teamTrust, 0f);
                Assert.LessOrEqual(profile.teamTrust, 1f);
                Assert.IsNotEmpty(profile.suspiciousEn);
                Assert.IsNotEmpty(profile.suspiciousFa);
                Assert.IsNotEmpty(profile.contactEn);
                Assert.IsNotEmpty(profile.contactFa);
                Assert.IsNotEmpty(profile.woundedEn);
                Assert.IsNotEmpty(profile.woundedFa);
                Assert.IsNotEmpty(profile.lostEn);
                Assert.IsNotEmpty(profile.lostFa);
                if (profile.isCommander)
                    Assert.AreEqual("unit", profile.knowledgeTier);
            }
        }

        [Test]
        public void ProfileLookupIsStable()
        {
            EnemyCharacterProfileBook book = EnemyCharacterProfileBook.Parse(
                @"{""profiles"":[{""id"":""river.c"",""callSign"":""KITE""}]}");
            Assert.AreEqual("KITE", book.Find("river.c").callSign);
            Assert.IsNull(book.Find("missing"));
        }
    }
}