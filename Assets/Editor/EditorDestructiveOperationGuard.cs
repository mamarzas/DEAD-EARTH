#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Central confirmation gate for Editor operations that overwrite or remove generated assets
    /// or mutate authored scenes. Set DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS=1 in
    /// automation/CI to make these operations fail closed. Batch operations require the
    /// separate DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1 opt-in.
    /// </summary>
    public static class EditorDestructiveOperationGuard
    {
        private const string DisableEnvironmentVariable =
            "DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS";
        private const string AllowBatchEnvironmentVariable =
            "DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS";

        public static bool Confirm(string operation, params string[] affectedPaths)
        {
            if (string.Equals(
                Environment.GetEnvironmentVariable(DisableEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
            {
                Debug.LogError("[DEAD-EARTH Editor Safety] Blocked destructive operation because " +
                    DisableEnvironmentVariable + "=1: " + operation);
                return false;
            }

            string pathList = affectedPaths == null || affectedPaths.Length == 0
                ? "(no paths were declared)"
                : string.Join("\n", affectedPaths);

            if (Application.isBatchMode)
            {
                bool explicitlyAllowed = string.Equals(
                    Environment.GetEnvironmentVariable(AllowBatchEnvironmentVariable),
                    "1",
                    StringComparison.Ordinal);
                if (!explicitlyAllowed)
                {
                    Debug.LogError("[DEAD-EARTH Editor Safety] Blocked batch-mode destructive operation. " +
                        "Set " + AllowBatchEnvironmentVariable + "=1 only for an explicitly reviewed build job. " +
                        operation + "\nAffected paths:\n" + pathList);
                    return false;
                }

                Debug.LogWarning("[DEAD-EARTH Editor Safety] Explicit batch-mode authorization accepted: " +
                    operation + "\nAffected paths:\n" + pathList);
                return true;
            }

            return EditorUtility.DisplayDialog(
                "Confirm DEAD-EARTH asset operation",
                operation + "\n\nAffected or regenerated paths:\n" + pathList +
                "\n\nTracked assets are not backed up automatically. Ensure the current work is committed or copied before continuing.",
                "Continue", "Cancel");
        }
    }
}
#endif
