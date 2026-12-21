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
            if (catalog.entries == null || catalog.entries.Length != 20)
                errors.Add("Expansion roster must contain exactly 20 entries.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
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
                    string.IsNullOrWhiteSpace(entry.generationPrompt))
                    errors.Add("Incomplete bilingual/visual definition: " + entry.id);
                if (entry.alignment != "ally" && entry.alignment != "hostile")
                    errors.Add("Invalid alignment: " + entry.id);
                if (string.IsNullOrWhiteSpace(entry.hair) || string.IsNullOrWhiteSpace(entry.face) ||
                    string.IsNullOrWhiteSpace(entry.teeth) || string.IsNullOrWhiteSpace(entry.wardrobe) ||
                    string.IsNullOrWhiteSpace(entry.gear))
                    errors.Add("Missing appearance variation: " + entry.id);
            }
            return errors;
        }
    }
}