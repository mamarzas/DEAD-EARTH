using UnityEditor;
using UnityEngine;
using DeadEarth.Characters;
using System.Collections.Generic;

namespace DeadEarth.EditorTools
{
    public sealed class CharacterArchetypeCatalogTools : EditorWindow
    {
        Vector2 scroll;
        CharacterArchetypeCatalogData catalog;
        readonly Dictionary<string, bool> prefabExists = new Dictionary<string, bool>();

        [MenuItem("DEAD-EARTH/Characters/20-Character Expansion Validator")]
        static void Open()
        {
            GetWindow<CharacterArchetypeCatalogTools>("Character Expansion");
        }

        void OnEnable() { RefreshCatalog(); }

        void RefreshCatalog()
        {
            catalog = CharacterArchetypeCatalog.Load();
            prefabExists.Clear();
            if (catalog == null || catalog.entries == null) return;
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                prefabExists[entry.id] = !string.IsNullOrEmpty(entry.prefabPath) &&
                    AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath) != null;
            }
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("DEAD-EARTH | 20-character expansion", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Semi-realistic roster definitions are stored as data. A prefab is marked ready only when a real imported model exists at its declared path; this tool never creates fake placeholder characters.", MessageType.Info);
            if (GUILayout.Button("Refresh catalog")) RefreshCatalog();
            if (catalog == null)
            {
                EditorGUILayout.HelpBox("Missing Resources/CharacterArchetypes/Expansion20.json", MessageType.Error);
                return;
            }

            List<string> errors = CharacterArchetypeCatalog.Validate(catalog);
            EditorGUILayout.LabelField("Entries", catalog.entries == null ? "0" : catalog.entries.Length.ToString());
            EditorGUILayout.LabelField("Definition validation", errors.Count == 0 ? "PASS" : "FAIL");
            int ready = 0;
            foreach (bool exists in prefabExists.Values) if (exists) ready++;
            EditorGUILayout.LabelField("Imported model prefabs", ready + " / 20");
            if (errors.Count > 0)
                foreach (string error in errors) EditorGUILayout.HelpBox(error, MessageType.Error);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (catalog.entries != null)
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (entry == null) continue;
                bool exists;
                prefabExists.TryGetValue(entry.id, out exists);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(entry.id + " | " + entry.displayNameEn + " / " + entry.displayNameFa, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(entry.faction + " | " + entry.role + " | " + entry.alignment);
                EditorGUILayout.LabelField("Hair: " + entry.hair);
                EditorGUILayout.LabelField("Teeth: " + entry.teeth);
                EditorGUILayout.LabelField("Model: " + (exists ? "IMPORTED" : "PENDING 3D ASSET"));
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("Validate and write report to Console"))
            {
                if (errors.Count == 0) Debug.Log("DEAD-EARTH 20-character catalog: definitions PASS.");
                else foreach (string error in errors) Debug.LogError(error);
                foreach (CharacterArchetypeDefinition entry in catalog.entries)
                {
                    bool exists;
                    prefabExists.TryGetValue(entry.id, out exists);
                    Debug.Log(entry.id + ": " + (exists ? "model prefab imported" : "model prefab missing at " + entry.prefabPath));
                }
            }
        }
    }
}