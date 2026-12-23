#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Creates correctly scaled greybox radio/crate prefabs with real colliders and animated pivots.</summary>
public static class WorldPropPrefabBuilder
{
    const string Output = "Assets/Prefabs/World/Generated";

    [MenuItem("DEAD-EARTH/Production/Generate Real-Scale Radio And Crate Prefabs")]
    public static void Generate()
    {
        Directory.CreateDirectory(Output);
        CreateRadio();
        CreateCrate("SmallToolCrate", new Vector3(0.42f, 0.24f, 0.28f), 0);
        CreateCrate("MediumSupplyCrate", new Vector3(0.60f, 0.35f, 0.40f), 1);
        CreateCrate("HeavyAmmoChest", new Vector3(0.80f, 0.45f, 0.55f), 2);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated 4 real-scale world prop prefabs in " + Output);
    }

    static void CreateRadio()
    {
        Vector3 size = new Vector3(0.28f, 0.18f, 0.16f);
        GameObject root = new GameObject("RadioTransceiver_Tabletop");
        root.transform.position = Vector3.zero;
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        box.size = size;

        Material body = Mat(new Color(0.16f, 0.20f, 0.17f));
        Material dark = Mat(new Color(0.035f, 0.045f, 0.04f));
        Material screen = Mat(new Color(0.18f, 0.34f, 0.28f));
        Material metal = Mat(new Color(0.38f, 0.40f, 0.36f));

        Cube(root.transform, "Radio body", new Vector3(0f, 0.078f, 0f), new Vector3(0.28f, 0.15f, 0.16f), body);
        Cube(root.transform, "Display bezel", new Vector3(-0.035f, 0.16f, -0.035f), new Vector3(0.10f, 0.012f, 0.07f), dark);
        Cube(root.transform, "Display glass", new Vector3(-0.035f, 0.167f, -0.035f), new Vector3(0.075f, 0.004f, 0.048f), screen);
        Cube(root.transform, "Speaker grille", new Vector3(0.075f, 0.16f, 0f), new Vector3(0.085f, 0.008f, 0.11f), dark);
        Cube(root.transform, "Handset cradle", new Vector3(0.085f, 0.17f, 0.035f), new Vector3(0.10f, 0.018f, 0.025f), metal);

        GameObject knobPivot = new GameObject("RadioPowerChannelKnob_Pivot");
        knobPivot.transform.SetParent(root.transform, false);
        knobPivot.transform.localPosition = new Vector3(-0.105f, 0.16f, 0.035f);
        GameObject knob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        knob.name = "Power channel knob";
        knob.transform.SetParent(knobPivot.transform, false);
        knob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        knob.transform.localScale = new Vector3(0.022f, 0.009f, 0.022f);
        SetMat(knob, metal);
        RemoveCollider(knob);

        GameObject antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        antenna.name = "Short radio antenna";
        antenna.transform.SetParent(root.transform, false);
        antenna.transform.localPosition = new Vector3(0.105f, 0.17f, 0.045f);
        antenna.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        antenna.transform.localScale = new Vector3(0.004f, 0.065f, 0.004f);
        SetMat(antenna, metal);
        RemoveCollider(antenna);

        WorldContainerInteractable interaction = root.AddComponent<WorldContainerInteractable>();
        SerializedObject so = new SerializedObject(interaction);
        so.FindProperty("objectId").stringValue = "radio.transceiver";
        so.FindProperty("promptEnglish").stringValue = "Switch radio";
        so.FindProperty("promptPersian").stringValue = "روشن کردن رادیو";
        so.FindProperty("motion").enumValueIndex = 2;
        so.FindProperty("movingPart").objectReferenceValue = knobPivot.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        SavePrefab(root, "RadioTransceiver_Tabletop");
    }

    static void CreateCrate(string name, Vector3 size, int tier)
    {
        GameObject root = new GameObject(name);
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        box.size = size;

        Material wood = Mat(tier == 2 ? new Color(0.22f, 0.24f, 0.21f) : new Color(0.30f, 0.27f, 0.20f));
        Material metal = Mat(new Color(0.13f, 0.16f, 0.15f));
        Cube(root.transform, "Crate lower body", new Vector3(0f, size.y * 0.34f, 0f),
            new Vector3(size.x, size.y * 0.68f, size.z), wood);

        GameObject hinge = new GameObject("Lid_HingePivot");
        hinge.transform.SetParent(root.transform, false);
        hinge.transform.localPosition = new Vector3(0f, size.y * 0.68f, size.z * 0.5f);
        GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "Hinged lid";
        lid.transform.SetParent(hinge.transform, false);
        lid.transform.localPosition = new Vector3(0f, size.y * 0.16f, -size.z * 0.5f);
        lid.transform.localScale = new Vector3(size.x, size.y * 0.32f, size.z);
        SetMat(lid, wood);
        RemoveCollider(lid);

        float band = Mathf.Min(0.025f, size.x * 0.05f);
        Cube(root.transform, "Front latch", new Vector3(0f, size.y * 0.64f, -size.z * 0.505f),
            new Vector3(size.x * 0.14f, size.y * 0.12f, 0.012f), metal);

        WorldContainerInteractable interaction = root.AddComponent<WorldContainerInteractable>();
        SerializedObject so = new SerializedObject(interaction);
        so.FindProperty("objectId").stringValue = "container." + name.ToLowerInvariant();
        so.FindProperty("promptEnglish").stringValue = "Open crate";
        so.FindProperty("promptPersian").stringValue = "باز کردن جعبه";
        so.FindProperty("motion").enumValueIndex = 0;
        so.FindProperty("movingPart").objectReferenceValue = hinge.transform;
        so.FindProperty("openEuler").vector3Value = new Vector3(-92f, 0f, 0f);
        so.FindProperty("duration").floatValue = tier == 2 ? 0.95f : 0.78f;
        so.ApplyModifiedPropertiesWithoutUndo();
        SavePrefab(root, name);
    }

    static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        SetMat(part, material);
        RemoveCollider(part);
        return part;
    }

    static Material Mat(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    static void SetMat(GameObject go, Material material)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer) renderer.sharedMaterial = material;
    }

    static void RemoveCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider) Object.DestroyImmediate(collider);
    }

    static void SavePrefab(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, Output + "/" + name + ".prefab");
        Object.DestroyImmediate(root);
    }
}
#endif