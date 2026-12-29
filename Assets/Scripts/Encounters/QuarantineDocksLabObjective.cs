using UnityEngine;
using DeadEarth.UI;

namespace DeadEarth.Encounters
{
    public enum QuarantineDocksObjectiveKind
    {
        SignalRelay,
        Detainee,
        Extraction
    }

    /// <summary>Runtime-only interaction marker owned by the Encounter Lab; never a campaign objective.</summary>
    [DisallowMultipleComponent]
    public sealed class QuarantineDocksLabObjective : MonoBehaviour, IInteractable
    {
        private QuarantineDocksEncounterLab owner;
        private QuarantineDocksObjectiveKind kind;
        private string promptEnglish;
        private string promptPersian;
        private Renderer cachedRenderer;
        private Collider cachedCollider;
        private Color originalColor;
        private MaterialPropertyBlock propertyBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public QuarantineDocksObjectiveKind Kind => kind;

        public void Initialize(
            QuarantineDocksEncounterLab encounterOwner,
            QuarantineDocksObjectiveKind objectiveKind,
            string englishPrompt,
            string persianPrompt)
        {
            owner = encounterOwner;
            kind = objectiveKind;
            promptEnglish = englishPrompt;
            promptPersian = persianPrompt;
            cachedRenderer = GetComponentInChildren<Renderer>(true);
            cachedCollider = GetComponent<Collider>();
            propertyBlock = new MaterialPropertyBlock();
            if (cachedRenderer && cachedRenderer.sharedMaterial)
                originalColor = cachedRenderer.sharedMaterial.HasProperty(BaseColorId)
                    ? cachedRenderer.sharedMaterial.GetColor(BaseColorId)
                    : cachedRenderer.sharedMaterial.color;
        }

        public string GetPrompt()
        {
            return FieldUI.L(promptEnglish, promptPersian);
        }

        public void Interact(GameObject actor)
        {
            if (owner)
                owner.InteractObjective(this, actor);
        }

        public void SetAvailable(bool available)
        {
            if (!cachedRenderer)
                cachedRenderer = GetComponentInChildren<Renderer>(true);
            if (!cachedCollider)
                cachedCollider = GetComponent<Collider>();

            if (cachedCollider)
                cachedCollider.enabled = available;
            if (cachedRenderer)
            {
                cachedRenderer.enabled = true;
                Color active = kind == QuarantineDocksObjectiveKind.Extraction
                    ? new Color(0.10f, 0.76f, 0.72f)
                    : new Color(0.96f, 0.48f, 0.15f);
                Color tint = available
                    ? active
                    : Color.Lerp(originalColor, new Color(0.12f, 0.16f, 0.17f), 0.6f);
                cachedRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                cachedRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
