#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Read-only visual gallery for Red Bay generated concept references.
    /// The thumbnails are source art, not runtime prefabs or materials.
    /// </summary>
    public sealed class RedBayConceptReferenceGallery : EditorWindow
    {
        private sealed class Entry
        {
            public readonly string Name;
            public readonly string File;
            public readonly string Purpose;

            public Entry(string name, string file, string purpose)
            {
                Name = name;
                File = file;
                Purpose = purpose;
            }
        }

        private const string Root = "Assets/ArtSource/RedBay/ConceptSheets";
        private Vector2 scroll;

        private static readonly Entry[] Entries =
        {
            new Entry("Caspian Fisher Family House", "CaspianFisherHouse_Concept_2x2.jpg", "Rural settlement / shoreline housing"),
            new Entry("Fishing-Net Shed", "FishingNetShed_Concept_MultiView.jpg", "Working shore / boat maintenance"),
            new Entry("Quarantine Checkpoint", "QuarantineCheckpoint_Concept_2x2.jpg", "Security perimeter / access control"),
            new Entry("Field Clinic", "FieldClinic_Concept_2x2.jpg", "Medical support / triage"),
            new Entry("Hyrcanian Ranger Shelter", "HyrcanianRangerShelter_Concept_2x2.jpg", "Forest transition / ranger station"),
            new Entry("Coastal Maintenance Warehouse", "CoastalWarehouse_Concept_2x2.jpg", "Industrial shore / maintenance yard"),
            new Entry("Water-Pump House", "WaterPumpHouse_Concept_2x2.jpg", "Floodplain / water infrastructure"),
            new Entry("Coastal Relay Installation", "CoastalRelayMast_Concept_2x2.jpg", "Communications landmark"),
            new Entry("Caspian Fishing Skiff", "CaspianFishingSkiff_Concept_2x2.jpg", "Shoreline boat reference"),
            new Entry("Field Radio", "FieldRadio_Concept_2x2.jpg", "Handheld evidence / communications prop")
        };

        [MenuItem("DEAD-EARTH/Production/Open Red Bay Concept Gallery")]
        public static void Open()
        {
            RedBayConceptReferenceGallery window =
                GetWindow<RedBayConceptReferenceGallery>("Red Bay Art References");
            window.minSize = new Vector2(760f, 520f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("RED BAY — CONCEPT REFERENCE GALLERY", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "All entries are generated 2D concept/orthographic reference sheets. " +
                "They are not 3D meshes, production textures, prefabs, colliders or runtime scene content. " +
                "Keep them outside Resources until actual game-ready assets have passed the production gates.",
                MessageType.Warning);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (Entry entry in Entries)
            {
                string path = Root + "/" + entry.File;
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                if (texture != null)
                {
                    float aspect = (float)texture.width / Mathf.Max(1, texture.height);
                    float height = Mathf.Clamp(220f / Mathf.Max(0.5f, aspect), 110f, 220f);
                    GUILayout.Label(texture, GUILayout.Width(280f), GUILayout.Height(height));
                }
                else
                {
                    EditorGUILayout.HelpBox("Image missing or not imported: " + path, MessageType.Error);
                }

                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(entry.Name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(entry.Purpose, EditorStyles.wordWrappedLabel);
                EditorGUILayout.SelectableLabel(path, GUILayout.Height(34f));
                if (texture != null)
                    EditorGUILayout.LabelField(texture.width + " × " + texture.height + " px",
                        EditorStyles.miniLabel);
                if (GUILayout.Button("Select source image") && texture != null)
                {
                    Selection.activeObject = texture;
                    EditorGUIUtility.PingObject(texture);
                }
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                GUILayout.Space(4f);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
