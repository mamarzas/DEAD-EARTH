using UnityEngine;

/// <summary>
/// Creates a correctly scaled field medical pouch from built-in primitives.
/// All dimensions are metres because one Unity unit represents one metre.
/// </summary>
public static class RuntimeLootFactory
{
    static Material caseMaterial;
    static Material lidMaterial;
    static Material whiteMaterial;
    static Material redMaterial;
    static Material darkMaterial;

    // Realistic soft medical pouch envelope: 340 x 160 x 240 mm.
    const float Width = 0.34f;
    const float Height = 0.16f;
    const float Depth = 0.24f;

    public static WorldLootPickup CreateFieldMedkit(Transform parent, Vector3 position)
    {
        GameObject root = new GameObject("Field Medical Pouch Pickup");
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, 18f, 0f);

        BoxCollider pickupCollider = root.AddComponent<BoxCollider>();
        pickupCollider.center = new Vector3(0f, Height * 0.5f, 0f);
        pickupCollider.size = new Vector3(Width, Height, Depth);

        EnsureMaterials();

        Part(root.transform, "Pouch body", new Vector3(0f, 0.052f, 0f),
            new Vector3(Width * 0.98f, 0.104f, Depth * 0.98f), caseMaterial);
        Part(root.transform, "Top flap", new Vector3(0f, 0.116f, 0f),
            new Vector3(Width, 0.044f, Depth), lidMaterial);
        Part(root.transform, "Medical patch", new Vector3(0f, 0.141f, -Depth * 0.08f),
            new Vector3(0.105f, 0.006f, 0.082f), whiteMaterial);
        Part(root.transform, "Cross vertical", new Vector3(0f, 0.145f, -Depth * 0.08f),
            new Vector3(0.014f, 0.004f, 0.058f), redMaterial);
        Part(root.transform, "Cross horizontal", new Vector3(0f, 0.145f, -Depth * 0.08f),
            new Vector3(0.058f, 0.004f, 0.014f), redMaterial);
        Part(root.transform, "Front webbing", new Vector3(0f, 0.074f, -Depth * 0.505f),
            new Vector3(Width * 0.72f, 0.018f, 0.008f), darkMaterial);
        Part(root.transform, "Pull tab", new Vector3(0f, 0.124f, -Depth * 0.54f),
            new Vector3(0.035f, 0.022f, 0.012f), redMaterial);

        WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
        pickup.Configure(
            "chapter01.fieldkit.001",
            "field-medkit",
            "Field Medical Kit",
            "کیف کمک‌های اولیه",
            1);

        return pickup;
    }

    static void EnsureMaterials()
    {
        if (caseMaterial) return;
        caseMaterial = CreateMaterial(new Color(0.13f, 0.23f, 0.20f));
        lidMaterial = CreateMaterial(new Color(0.19f, 0.33f, 0.28f));
        whiteMaterial = CreateMaterial(new Color(0.91f, 0.93f, 0.88f));
        redMaterial = CreateMaterial(new Color(0.78f, 0.13f, 0.10f));
        darkMaterial = CreateMaterial(new Color(0.055f, 0.075f, 0.07f));
    }

    static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) return null;

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    static void Part(Transform parent, string partName, Vector3 localPosition,
        Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = localScale;

        Collider collider = part.GetComponent<Collider>();
        if (collider)
        {
            collider.enabled = false;
            Object.Destroy(collider);
        }

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer && material) renderer.sharedMaterial = material;
    }
}