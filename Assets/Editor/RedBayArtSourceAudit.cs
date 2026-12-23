#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Read-only integrity check for generated Red Bay concept references.
    /// This does not create prefabs, modify scenes, or claim that 2D references are runtime assets.
    /// </summary>
    public static class RedBayArtSourceAudit
    {
        private const string Root = "Assets/ArtSource/RedBay/ConceptSheets";

        private static readonly string[] Required =
        {
            "CaspianFisherHouse_Concept_2x2.jpg",
            "FishingNetShed_Concept_MultiView.jpg",
            "QuarantineCheckpoint_Concept_2x2.jpg",
            "FieldClinic_Concept_2x2.jpg",
            "HyrcanianRangerShelter_Concept_2x2.jpg",
            "CoastalWarehouse_Concept_2x2.jpg",
            "WaterPumpHouse_Concept_2x2.jpg",
            "CoastalRelayMast_Concept_2x2.jpg",
            "CaspianFishingSkiff_Concept_2x2.jpg",
            "FieldRadio_Concept_2x2.jpg"
        };

        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Art Sources")]
        public static void ValidateSources()
        {
            int found = 0;
            int missing = 0;
            int invalid = 0;

            foreach (string fileName in Required)
            {
                string path = Root + "/" + fileName;
                if (!File.Exists(path))
                {
                    Debug.LogError("[Red Bay Art Audit] Missing source image: " + path);
                    missing++;
                    continue;
                }

                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null)
                {
                    Debug.LogError("[Red Bay Art Audit] Unity could not import texture: " + path);
                    invalid++;
                    continue;
                }

                if (texture.width < 512 || texture.height < 512)
                    Debug.LogWarning("[Red Bay Art Audit] Low-resolution reference: " + path);

                if (path.StartsWith("Assets/Resources/", System.StringComparison.Ordinal))
                {
                    Debug.LogError("[Red Bay Art Audit] Art references must remain outside Resources: " + path);
                    invalid++;
                    continue;
                }

                found++;
            }

            if (missing == 0 && invalid == 0)
                Debug.Log("[Red Bay Art Audit] PASS: " + found +
                          " concept references imported. This is a source-art check only; " +
                          "it does not certify meshes, prefabs, PBR maps, LODs, colliders, gameplay or performance.");
            else
                Debug.LogError("[Red Bay Art Audit] FAIL: found=" + found +
                               ", missing=" + missing + ", invalid=" + invalid);

            Debug.LogWarning("[Red Bay Art Audit] All listed images are reference sheets, not runtime 3D assets. " +
                             "Do not attach them to gameplay objects or use them as facade textures.");
        }
    }
}
#endif
