using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Characters
{
    [Serializable]
    public sealed class CharacterArchetypeCatalogData
    {
        public int version = 1;
        public string visualStyle;
        public string setting;
        public CharacterArchetypeDefinition[] entries = Array.Empty<CharacterArchetypeDefinition>();
    }

    [Serializable]
    public sealed class CharacterArchetypeDefinition
    {
        public string id, displayNameEn, displayNameFa, faction, alignment, role, gender;
        public string baseModelKey, prefabPath, hair, facialHair, face, teeth, wardrobe, gear, silhouette;
        public string narrative, gameplayIdentity, assetState, generationPrompt;
        public string skinEnhancerDirective, modelCandidateRef;
        public string backstory, motivation, secret, characterArc, voiceProfile, combatBehavior;
    }

    public static class CharacterArchetypeCatalog
    {
        public const string ResourceKey = "CharacterArchetypes/Expansion20";

        public static CharacterArchetypeCatalogData Load()
        {
            TextAsset asset = Resources.Load<TextAsset>(ResourceKey);
            return asset == null ? null : JsonUtility.FromJson<CharacterArchetypeCatalogData>(asset.text);
        }

        public static List<string> Validate(CharacterArchetypeCatalogData catalog)
        {
            var errors = new List<string>();
            if (catalog == null) { errors.Add("Character archetype catalog is missing or invalid JSON."); return errors; }
            if (catalog.version != 1) errors.Add("Unsupported character archetype catalog version.");
            if (catalog.entries == null || catalog.entries.Length != 34)
                errors.Add("Expansion roster must contain exactly 34 entries.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var prefabPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var factionCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (catalog.entries == null) return errors;
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry == null) { errors.Add("Roster contains a null entry."); continue; }
                if (string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id))
                    errors.Add("Missing or duplicate character id: " + entry.id);
                if (string.IsNullOrWhiteSpace(entry.displayNameEn) ||
                    string.IsNullOrWhiteSpace(entry.displayNameFa) ||
                    string.IsNullOrWhiteSpace(entry.faction) ||
                    string.IsNullOrWhiteSpace(entry.role) ||
                    string.IsNullOrWhiteSpace(entry.baseModelKey) ||
                    string.IsNullOrWhiteSpace(entry.generationPrompt) ||
                    string.IsNullOrWhiteSpace(entry.narrative) ||
                    string.IsNullOrWhiteSpace(entry.assetState) ||
                    string.IsNullOrWhiteSpace(entry.backstory) ||
                    string.IsNullOrWhiteSpace(entry.motivation) ||
                    string.IsNullOrWhiteSpace(entry.secret) ||
                    string.IsNullOrWhiteSpace(entry.characterArc) ||
                    string.IsNullOrWhiteSpace(entry.voiceProfile) ||
                    string.IsNullOrWhiteSpace(entry.combatBehavior))
                    errors.Add("Incomplete bilingual/story/visual/behavior definition: " + entry.id);
                if ((entry.faction == "BLACKTIDE" || entry.faction == "SURVIVORS") &&
                    (string.IsNullOrWhiteSpace(entry.skinEnhancerDirective) ||
                     string.IsNullOrWhiteSpace(entry.generationPrompt) ||
                     entry.generationPrompt.IndexOf("Skin Enhancer", StringComparison.OrdinalIgnoreCase) < 0))
                    errors.Add("Human character prompt is missing the final Skin Enhancer microdetail pass: " + entry.id);
                if (entry.alignment != "ally" && entry.alignment != "hostile")
                    errors.Add("Invalid alignment: " + entry.id);
                if (entry.faction != "BLACKTIDE" && entry.faction != "SURVIVORS" && entry.faction != "INFECTED")
                    errors.Add("Unknown faction: " + entry.id);
                else
                    factionCounts[entry.faction] = factionCounts.TryGetValue(entry.faction, out int count) ? count + 1 : 1;
                if (string.IsNullOrWhiteSpace(entry.prefabPath) ||
                    !entry.prefabPath.StartsWith("Assets/_Project/Art/Characters/Expansion20/", StringComparison.Ordinal))
                    errors.Add("Prefab path is outside the expansion asset boundary: " + entry.id);
                else if (!prefabPaths.Add(entry.prefabPath))
                    errors.Add("Duplicate prefab path: " + entry.prefabPath);
                if (string.IsNullOrWhiteSpace(entry.hair) || string.IsNullOrWhiteSpace(entry.facialHair) ||
                    string.IsNullOrWhiteSpace(entry.face) || string.IsNullOrWhiteSpace(entry.teeth) ||
                    string.IsNullOrWhiteSpace(entry.wardrobe) || string.IsNullOrWhiteSpace(entry.gear) ||
                    string.IsNullOrWhiteSpace(entry.silhouette))
                    errors.Add("Missing appearance variation: " + entry.id);
                if (!string.IsNullOrEmpty(entry.id) && entry.id.IndexOf("ajax", StringComparison.OrdinalIgnoreCase) >= 0)
                    errors.Add("Expansion roster must not contain or replace the Ajax hero: " + entry.id);
            }
            if (catalog.entries.Length == 34)
            {
                if (!factionCounts.TryGetValue("BLACKTIDE", out int blacktide) || blacktide != 20)
                    errors.Add("Expected exactly 20 BLACKTIDE characters.");
                if (!factionCounts.TryGetValue("SURVIVORS", out int survivors) || survivors != 7)
                    errors.Add("Expected exactly 7 SURVIVORS characters.");
                if (!factionCounts.TryGetValue("INFECTED", out int infected) || infected != 7)
                    errors.Add("Expected exactly 7 INFECTED characters.");
            }
            return errors;
        }
    }
}