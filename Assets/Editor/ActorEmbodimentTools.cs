#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DeadEarth.Characters;

public static class ActorEmbodimentTools
{
    [MenuItem("DEAD-EARTH/Characters/Validate selected anatomy rigs")]
    private static void ValidateSelectedRigs()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0)
        {
            Debug.LogWarning("Select one or more character roots or model instances first.");
            return;
        }

        for (int i = 0; i < selected.Length; i++)
        {
            GameObject actor = selected[i];
            if (!actor)
                continue;

            Animator animator = actor.GetComponentInChildren<Animator>(true);
            Animation legacy = actor.GetComponentInChildren<Animation>(true);
            Transform skeleton = animator ? animator.transform :
                legacy ? legacy.transform : actor.transform;

            ActorAnatomyRig rig = ActorAnatomyRig.Build(
                skeleton, animator, ActorSpecies.Auto, actor.name);

            string report = rig.BuildReport();
            if (rig.MappedBoneCount == 0)
                Debug.LogError("[DEAD-EARTH] No semantic bones found for '" +
                    actor.name + "'. Check the rig hierarchy and bone naming.", actor);
            else if (rig.Completeness < 0.65f)
                Debug.LogWarning("[DEAD-EARTH] Partial anatomy mapping for '" +
                    actor.name + "'. Review the missing landmarks and rig aliases.\n" + report, actor);
            else
                Debug.Log("[DEAD-EARTH] Anatomy validation for '" + actor.name + "':\n" +
                    report, actor);
        }
    }

    [MenuItem("DEAD-EARTH/Characters/Add procedural body driver to selected scene actors")]
    private static void AddDriverToSelected()
    {
        GameObject[] selected = Selection.gameObjects;
        int added = 0;

        for (int i = 0; i < selected.Length; i++)
        {
            GameObject actor = selected[i];
            if (!actor || PrefabUtility.IsPartOfPrefabAsset(actor))
                continue;

            if (actor.GetComponent<ActorEmbodiment>())
                continue;

            Undo.AddComponent<ActorEmbodiment>(actor);
            if (actor.scene.IsValid())
                EditorSceneManager.MarkSceneDirty(actor.scene);
            added++;
        }

        Debug.Log("[DEAD-EARTH] Added procedural body drivers to " + added +
            " selected scene actor(s). Prefab assets are left unchanged.");
    }

    [MenuItem("DEAD-EARTH/Characters/Add procedural body driver to selected scene actors", true)]
    private static bool CanAddDriver()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}
#endif