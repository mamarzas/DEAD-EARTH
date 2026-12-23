#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Non-destructive audit of authored prefab dimensions. It reports measured bounds and
/// root scale; it never rewrites model transforms or colliders automatically.
/// </summary>
public static class WorldScaleAuditTools
{
    [MenuItem("DEAD-EARTH/Production/Export World Scale Audit CSV")]
    public static void ExportWorldScaleAudit()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs", "Assets/Resources/Models" });
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("asset_path,width_m,height_m,depth_m,root_scale_x,root_scale_y,root_scale_z,renderer_count,collider_count,notes");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (!root) continue;

            try
            {
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
                bool hasBounds = false;
                Bounds bounds = default;
                foreach (Renderer renderer in renderers)
                {
                    if (!renderer || !renderer.enabled) continue;
                    Bounds localBounds = renderer.bounds;
                    if (!hasBounds) { bounds = localBounds; hasBounds = true; }
                    else bounds.Encapsulate(localBounds);
                }

                Vector3 size = hasBounds ? bounds.size : Vector3.zero;
                Vector3 scale = root.transform.localScale;
                string notes = hasBounds ? "" : "NO_RENDERER_BOUNDS";
                if (Mathf.Abs(scale.x - 1f) > 0.001f || Mathf.Abs(scale.y - 1f) > 0.001f || Mathf.Abs(scale.z - 1f) > 0.001f)
                    notes += (notes.Length > 0 ? ";" : "") + "NON_UNIT_ROOT_SCALE_REVIEW";
                csv.Append('"').Append(path.Replace("\"", "\"\"")).Append('"').Append(',')
                    .Append(size.x.ToString("F4")).Append(',')
                    .Append(size.y.ToString("F4")).Append(',')
                    .Append(size.z.ToString("F4")).Append(',')
                    .Append(scale.x.ToString("F4")).Append(',')
                    .Append(scale.y.ToString("F4")).Append(',')
                    .Append(scale.z.ToString("F4")).Append(',')
                    .Append(renderers.Length).Append(',')
                    .Append(colliders.Length).Append(',')
                    .Append('"').Append(notes).Append('"').AppendLine();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        string output = Path.Combine(Application.dataPath, "../Documentation/QA/world_scale_audit.csv");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, csv.ToString(), new UTF8Encoding(true));
        AssetDatabase.Refresh();
        Debug.Log("World scale audit exported to " + output + ". Review measured bounds before changing any prefab.");
    }
}
#endif