using UnityEngine;
using DeadEarth.Survival;

/// <summary>
/// Creates a small, readable field medical case from built-in primitives.
/// This keeps the prototype independent of unverified third-party model packs.
/// </summary>
public static class RuntimeLootFactory
{
    static Material caseMaterial;
    static Material lidMaterial;
    static Material whiteMaterial;
    static Material redMaterial;
    static Material darkMaterial;

    public static WorldLootPickup CreateFieldMedkit(Transform parent, Vector3 position)
    {
        GameObject root = new GameObject("Field Medical Kit Pickup");
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, 18f, 0f);

        BoxCollider pickupCollider = root.AddComponent<BoxCollider>();
        pickupCollider.center = new Vector3(0f, 0.30f, 0f);
        pickupCollider.size = new Vector3(0.92f, 0.70f, 0.68f);

        EnsureMaterials();

        Part(root.transform, "Case body", new Vector3(0f, 0.22f, 0f),
            new Vector3(0.76f, 0.30f, 0.54f), caseMaterial);
        Part(root.transform, "Raised lid", new Vector3(0f, 0.405f, 0f),
            new Vector3(0.79f, 0.095f, 0.57f), lidMaterial);
        Part(root.transform, "White medical panel", new Vector3(0f, 0.46f, 0f),
            new Vector3(0.40f, 0.018f, 0.32f), whiteMaterial);
        Part(root.transform, "Medical cross vertical", new Vector3(0f, 0.473f, 0f),
            new Vector3(0.065f, 0.012f, 0.22f), redMaterial);
        Part(root.transform, "Medical cross horizontal", new Vector3(0f, 0.474f, 0f),
            new Vector3(0.22f, 0.012f, 0.065f), redMaterial);

        Part(root.transform, "Handle left", new Vector3(-0.12f, 0.52f, 0f),
            new Vector3(0.045f, 0.14f, 0.055f), darkMaterial);
        Part(root.transform, "Handle right", new Vector3(0.12f, 0.52f, 0f),
            new Vector3(0.045f, 0.14f, 0.055f), darkMaterial);
        Part(root.transform, "Handle grip", new Vector3(0f, 0.59f, 0f),
            new Vector3(0.28f, 0.045f, 0.055f), darkMaterial);

        Part(root.transform, "Front latch", new Vector3(0f, 0.28f, -0.277f),
            new Vector3(0.12f, 0.075f, 0.025f), whiteMaterial);

        WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
        pickup.Configure(
            "chapter01.fieldkit.001",
            "field-medkit",
            "Field Medical Kit",
            "کیت کمک‌های اولیه",
            1);

        return pickup;
    }

    public static WorldLootPickup CreateFieldPickup(Transform parent, Vector3 position,
        string stablePickupId, string itemId, string englishName, string persianName, int quantity = 1)
    {
        GameObject root = new GameObject("Field Pickup - " + itemId);
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        EnsureMaterials();
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, .18f, 0f);
        collider.size = new Vector3(.38f, .34f, .30f);
        Part(root.transform, "Pickup casing", new Vector3(0f, .17f, 0f),
            new Vector3(.30f, .25f, .22f), darkMaterial);
        Part(root.transform, "Pickup label", new Vector3(0f, .18f, -.115f),
            new Vector3(.16f, .12f, .012f), whiteMaterial);
        Part(root.transform, "Pickup marker", new Vector3(0f, .18f, -.124f),
            new Vector3(.045f, .09f, .012f), redMaterial);
        WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
        pickup.Configure(stablePickupId, itemId, englishName, persianName, quantity);
        return pickup;
    }

    public static AdaptiveSupplyCache CreateSupplyCache(Transform parent, Vector3 position,
        string stableCacheId, SupplyArchetype archetype, float scarcity = .42f, float generosity = .35f)
    {
        GameObject root = new GameObject("Adaptive Field Supply Cache");
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);

        EnsureMaterials();
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.34f, 0f);
        collider.size = new Vector3(1.05f, 0.72f, 0.82f);
        Part(root.transform, "Supply crate body", new Vector3(0f, .32f, 0f),
            new Vector3(.96f, .58f, .72f), caseMaterial);
        Part(root.transform, "Supply crate lid", new Vector3(0f, .63f, 0f),
            new Vector3(1.02f, .08f, .78f), lidMaterial);
        Part(root.transform, "Front reinforcement", new Vector3(0f, .34f, -.37f),
            new Vector3(.82f, .42f, .035f), darkMaterial);
        Part(root.transform, "Medical marking", new Vector3(0f, .36f, -.393f),
            new Vector3(.25f, .20f, .012f), whiteMaterial);
        Part(root.transform, "Medical cross vertical", new Vector3(0f, .36f, -.402f),
            new Vector3(.045f, .16f, .01f), redMaterial);
        Part(root.transform, "Medical cross horizontal", new Vector3(0f, .36f, -.404f),
            new Vector3(.16f, .045f, .01f), redMaterial);

        AdaptiveSupplyCache cache = root.AddComponent<AdaptiveSupplyCache>();
        cache.Configure(stableCacheId, archetype, scarcity, generosity);
        return cache;
    }

    public static FieldRadio CreateFieldRadio(Transform parent, Vector3 position)
    {
        GameObject root = new GameObject("Field Transceiver");
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        EnsureMaterials();
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, .20f, 0f);
        collider.size = new Vector3(.58f, .46f, .30f);
        Part(root.transform, "Radio body", new Vector3(0f, .20f, 0f),
            new Vector3(.48f, .34f, .24f), darkMaterial);
        Part(root.transform, "Radio display", new Vector3(0f, .25f, -.126f),
            new Vector3(.24f, .12f, .012f), whiteMaterial);
        Part(root.transform, "Radio antenna", new Vector3(.17f, .49f, .02f),
            new Vector3(.025f, .42f, .025f), lidMaterial);
        Part(root.transform, "Radio speaker", new Vector3(-.12f, .20f, -.13f),
            new Vector3(.10f, .16f, .012f), lidMaterial);
        return root.AddComponent<FieldRadio>();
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