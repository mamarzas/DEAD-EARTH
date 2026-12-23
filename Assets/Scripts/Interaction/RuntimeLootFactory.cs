using UnityEngine;

/// <summary>
/// Creates readable field-loot meshes without relying on unverified third-party prefabs.
/// Every pickup uses the existing WorldLootPickup, InventoryService and AdventureSaveSystem path.
/// </summary>
public static class RuntimeLootFactory
{
    static Material caseMaterial;
    static Material lidMaterial;
    static Material whiteMaterial;
    static Material redMaterial;
    static Material darkMaterial;
    static Material oliveMaterial;
    static Material amberMaterial;
    static Material paperMaterial;
    static Material bottleMaterial;
    static Material metalMaterial;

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

        Part(root.transform, "Case body", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f),
            new Vector3(0.76f, 0.30f, 0.54f), caseMaterial);
        Part(root.transform, "Raised lid", PrimitiveType.Cube, new Vector3(0f, 0.405f, 0f),
            new Vector3(0.79f, 0.095f, 0.57f), lidMaterial);
        Part(root.transform, "White medical panel", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f),
            new Vector3(0.40f, 0.018f, 0.32f), whiteMaterial);
        Part(root.transform, "Medical cross vertical", PrimitiveType.Cube, new Vector3(0f, 0.473f, 0f),
            new Vector3(0.065f, 0.012f, 0.22f), redMaterial);
        Part(root.transform, "Medical cross horizontal", PrimitiveType.Cube, new Vector3(0f, 0.474f, 0f),
            new Vector3(0.22f, 0.012f, 0.065f), redMaterial);
        Part(root.transform, "Handle left", PrimitiveType.Cube, new Vector3(-0.12f, 0.52f, 0f),
            new Vector3(0.045f, 0.14f, 0.055f), darkMaterial);
        Part(root.transform, "Handle right", PrimitiveType.Cube, new Vector3(0.12f, 0.52f, 0f),
            new Vector3(0.045f, 0.14f, 0.055f), darkMaterial);
        Part(root.transform, "Handle grip", PrimitiveType.Cube, new Vector3(0f, 0.59f, 0f),
            new Vector3(0.28f, 0.045f, 0.055f), darkMaterial);
        Part(root.transform, "Front latch", PrimitiveType.Cube, new Vector3(0f, 0.28f, -0.277f),
            new Vector3(0.12f, 0.075f, 0.025f), whiteMaterial);

        WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
        pickup.Configure("chapter01.fieldkit.001", "field-medkit",
            "Field Medical Kit", "کیت کمک‌های اولیه", 1);
        return pickup;
    }

    public static WorldLootPickup CreateCatalogPickup(Transform parent, Vector3 position,
        float yaw, string pickupId, string itemId, int quantity, float[] dimensions,
        string animationFamily = null)
    {
        if (string.IsNullOrWhiteSpace(pickupId) || string.IsNullOrWhiteSpace(itemId))
            return null;

        EnsureMaterials();
        float width = dimensions != null && dimensions.Length == 3 ? Mathf.Clamp(dimensions[0], .04f, 1.5f) : .24f;
        float height = dimensions != null && dimensions.Length == 3 ? Mathf.Clamp(dimensions[1], .025f, 1.2f) : .12f;
        float depth = dimensions != null && dimensions.Length == 3 ? Mathf.Clamp(dimensions[2], .04f, 1.5f) : .18f;

        GameObject root = new GameObject("Loot | " + itemId + " | " + pickupId);
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = position;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        BoxCollider pickupCollider = root.AddComponent<BoxCollider>();
        pickupCollider.center = new Vector3(0f, height * .5f, 0f);
        pickupCollider.size = new Vector3(width * 1.18f, height * 1.35f, depth * 1.18f);

        switch (itemId)
        {
            case "field-medkit":
                Part(root.transform, "Trauma pouch body", PrimitiveType.Cube, Vector3.up * height * .42f,
                    new Vector3(width, height * .76f, depth), caseMaterial);
                Part(root.transform, "Raised protective lid", PrimitiveType.Cube, Vector3.up * height * .82f,
                    new Vector3(width * .98f, height * .16f, depth * .98f), lidMaterial);
                Part(root.transform, "Medical label", PrimitiveType.Cube, Vector3.up * height * .93f,
                    new Vector3(width * .48f, height * .035f, depth * .42f), whiteMaterial);
                Part(root.transform, "Medical cross vertical", PrimitiveType.Cube, Vector3.up * height * .955f,
                    new Vector3(width * .075f, height * .018f, depth * .30f), redMaterial);
                Part(root.transform, "Medical cross horizontal", PrimitiveType.Cube, Vector3.up * height * .958f,
                    new Vector3(width * .25f, height * .018f, depth * .075f), redMaterial);
                Part(root.transform, "Handle grip", PrimitiveType.Cube, Vector3.up * height * 1.08f,
                    new Vector3(width * .42f, height * .10f, depth * .10f), darkMaterial);
                Part(root.transform, "Front latch", PrimitiveType.Cube,
                    new Vector3(0f, height * .45f, -depth * .51f),
                    new Vector3(width * .16f, height * .18f, depth * .045f), whiteMaterial);
                break;

            case "rifle-ammo-556":
                Part(root.transform, "Magazine body", PrimitiveType.Cube, Vector3.up * height * .45f,
                    new Vector3(width * .72f, height * .9f, depth), oliveMaterial);
                Part(root.transform, "Magazine feed lip", PrimitiveType.Cube, Vector3.up * height * .94f,
                    new Vector3(width * .78f, height * .10f, depth * .94f), metalMaterial);
                Part(root.transform, "Witness window", PrimitiveType.Cube, Vector3.up * height * .5f,
                    new Vector3(width * .08f, height * .42f, depth * .035f), amberMaterial);
                break;

            case "flare-stick":
                Part(root.transform, "Signal flare tube", PrimitiveType.Cylinder, Vector3.up * height * .5f,
                    new Vector3(width * .42f, height * .5f, depth * .42f), redMaterial);
                Part(root.transform, "Flare cap", PrimitiveType.Cylinder, Vector3.up * height * .94f,
                    new Vector3(width * .44f, height * .06f, depth * .44f), whiteMaterial);
                break;

            case "field-evidence-reel":
                Part(root.transform, "Evidence recorder shell", PrimitiveType.Cube, Vector3.up * height * .45f,
                    new Vector3(width, height * .88f, depth), darkMaterial);
                Part(root.transform, "Amber status window", PrimitiveType.Cube, Vector3.up * height * .94f,
                    new Vector3(width * .26f, height * .04f, depth * .24f), amberMaterial);
                Part(root.transform, "Tamper seal", PrimitiveType.Cube,
                    new Vector3(width * .35f, height * .98f, 0f),
                    new Vector3(width * .12f, height * .025f, depth * .72f), redMaterial);
                break;

            case "water-ration":
                Part(root.transform, "Water flask", PrimitiveType.Cylinder, Vector3.up * height * .48f,
                    new Vector3(width * .72f, height * .48f, depth * .72f), bottleMaterial);
                Part(root.transform, "Flask neck", PrimitiveType.Cylinder, Vector3.up * height * .90f,
                    new Vector3(width * .32f, height * .12f, depth * .32f), bottleMaterial);
                Part(root.transform, "Flask cap", PrimitiveType.Cylinder, Vector3.up * height * 1.04f,
                    new Vector3(width * .36f, height * .055f, depth * .36f), oliveMaterial);
                break;

            case "battery-cell":
                Part(root.transform, "Rugged battery body", PrimitiveType.Cube, Vector3.up * height * .43f,
                    new Vector3(width, height * .84f, depth), oliveMaterial);
                Part(root.transform, "Positive terminal", PrimitiveType.Cube,
                    new Vector3(-width * .22f, height * .91f, 0f),
                    new Vector3(width * .18f, height * .16f, depth * .26f), metalMaterial);
                Part(root.transform, "Negative terminal", PrimitiveType.Cube,
                    new Vector3(width * .22f, height * .91f, 0f),
                    new Vector3(width * .18f, height * .16f, depth * .26f), metalMaterial);
                Part(root.transform, "Inspection stripe", PrimitiveType.Cube, Vector3.up * height * .70f,
                    new Vector3(width * .94f, height * .045f, depth * .035f), amberMaterial);
                break;

            case "field-notes":
                Part(root.transform, "Notebook cover", PrimitiveType.Cube, Vector3.up * height * .38f,
                    new Vector3(width, height * .76f, depth), oliveMaterial);
                Part(root.transform, "Exposed paper block", PrimitiveType.Cube, Vector3.up * height * .79f,
                    new Vector3(width * .90f, height * .10f, depth * .92f), paperMaterial);
                Part(root.transform, "Notebook spine", PrimitiveType.Cube,
                    new Vector3(-width * .43f, height * .43f, 0f),
                    new Vector3(width * .08f, height * .82f, depth * 1.02f), darkMaterial);
                break;

            default:
                Part(root.transform, "Field supply package", PrimitiveType.Cube, Vector3.up * height * .5f,
                    new Vector3(width, height, depth), oliveMaterial);
                break;
        }

        WorldLootPickup pickup = root.AddComponent<WorldLootPickup>();
        string english, persian;
        DisplayNames(itemId, out english, out persian);
        pickup.Configure(pickupId, itemId, english, persian, quantity,
            string.IsNullOrWhiteSpace(animationFamily) ? DefaultAnimationFamily(itemId) : animationFamily,
            PickupDuration(itemId));
        return pickup;
    }

    static string DefaultAnimationFamily(string itemId)
    {
        switch (itemId)
        {
            case "field-medkit": return "Pickup_CompactCase";
            case "rifle-ammo-556": return "Pickup_Magazine";
            case "field-evidence-reel":
            case "field-notes": return "Pickup_Evidence";
            default: return "Pickup_SmallItem";
        }
    }

    static float PickupDuration(string itemId)
    {
        switch (itemId)
        {
            case "field-medkit": return .92f;
            case "field-evidence-reel": return .78f;
            case "field-notes": return .72f;
            case "battery-cell": return .68f;
            case "rifle-ammo-556": return .43f;
            case "flare-stick":
            case "water-ration": return .52f;
            default: return .62f;
        }
    }

    static void DisplayNames(string itemId, out string english, out string persian)
    {
        switch (itemId)
        {
            case "field-medkit": english = "Field Medical Kit"; persian = "کیت کمک‌های اولیه"; break;
            case "rifle-ammo-556": english = "5.56 mm Magazine"; persian = "خشاب ۵٫۵۶ میلی‌متری"; break;
            case "flare-stick": english = "Marine Signal Flare"; persian = "منور دریایی"; break;
            case "field-evidence-reel": english = "Evidence Recorder"; persian = "ضبط‌کننده مدرک"; break;
            case "water-ration": english = "Water Ration"; persian = "سهمیه آب"; break;
            case "battery-cell": english = "Field Battery Cell"; persian = "باتری میدانی"; break;
            case "field-notes": english = "Field Notebook"; persian = "دفترچه میدانی"; break;
            default: english = itemId; persian = itemId; break;
        }
    }

    static void EnsureMaterials()
    {
        if (caseMaterial) return;
        caseMaterial = CreateMaterial(new Color(.13f,.23f,.20f));
        lidMaterial = CreateMaterial(new Color(.19f,.33f,.28f));
        whiteMaterial = CreateMaterial(new Color(.91f,.93f,.88f));
        redMaterial = CreateMaterial(new Color(.78f,.13f,.10f));
        darkMaterial = CreateMaterial(new Color(.055f,.075f,.07f));
        oliveMaterial = CreateMaterial(new Color(.22f,.27f,.17f));
        amberMaterial = CreateMaterial(new Color(.95f,.48f,.10f));
        paperMaterial = CreateMaterial(new Color(.72f,.68f,.54f));
        bottleMaterial = CreateMaterial(new Color(.24f,.37f,.34f));
        metalMaterial = CreateMaterial(new Color(.40f,.42f,.39f));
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

    static void Part(Transform parent, string partName, PrimitiveType primitive,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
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
        if (renderer)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }
}
