using System;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.UI;

namespace DeadEarth.Story
{
    public sealed class Mission0101EvidenceDefinition
    {
        public readonly string Id;
        public readonly string ActionId;
        public readonly string Model;
        public readonly Vector3 Position;
        public readonly float Yaw;
        public readonly float Scale;
        public readonly Vector3 ColliderSize;
        public readonly string TitleEn;
        public readonly string TitleFa;
        public readonly string DetailEn;
        public readonly string DetailFa;

        public Mission0101EvidenceDefinition(
            string id, string actionId, string model, Vector3 position,
            float yaw, float scale, Vector3 colliderSize,
            string titleEn, string titleFa, string detailEn, string detailFa)
        {
            Id = id;
            ActionId = actionId;
            Model = model;
            Position = position;
            Yaw = yaw;
            Scale = scale;
            ColliderSize = colliderSize;
            TitleEn = titleEn;
            TitleFa = titleFa;
            DetailEn = detailEn;
            DetailFa = detailFa;
        }
    }

    /// <summary>
    /// Optional, non-objective evidence placed along the 01-01 shoreline.
    /// Every clue is discoverable independently; none blocks mission completion.
    /// </summary>
    public static class Mission0101EvidenceCatalog
    {
        public static readonly Mission0101EvidenceDefinition[] All =
        {
            new Mission0101EvidenceDefinition(
                "evidence.0101.rescue_marker",
                "mission.0101.evidence.rescue_marker",
                "Mast",
                new Vector3(-12f, 0f, 17f),
                16f, .72f, new Vector3(1.05f, 2.0f, 1.05f),
                "Damaged rescue marker",
                "نشانگر امداد مخدوش",
                "The marker's service plate carries a dispatch time eleven minutes before the helicopter's recorded impact. The paint is fresh; the salt corrosion is not.",
                "روی پلاک نشانگر، زمان اعزام یازده دقیقه پیش از زمان ثبت‌شدهٔ برخورد بالگرد حک شده است. رنگ تازه است؛ خوردگی نمک قدیمی است."),

            new Mission0101EvidenceDefinition(
                "evidence.0101.fishing_crate",
                "mission.0101.evidence.fishing_crate",
                "Crate",
                new Vector3(-12f, 0f, 29f),
                43f, .88f, new Vector3(1.35f, 1.1f, 1.25f),
                "Civilian fishing crate",
                "صندوق ماهیگیری غیرنظامی",
                "A family name has been scraped from the lid. Beneath the new military packing straw are wet fishing weights and a torn harbour receipt.",
                "نام یک خانواده از روی درِ صندوق تراشیده شده است. زیر پوشال بسته‌بندی نظامی، وزنه‌های ماهیگیری خیس و رسید پارهٔ بندر دیده می‌شود."),

            new Mission0101EvidenceDefinition(
                "evidence.0101.evacuation_notice",
                "mission.0101.evidence.evacuation_notice",
                "Map",
                new Vector3(-12f, 0f, 44f),
                268f, .78f, new Vector3(1.15f, .75f, .55f),
                "Evacuation notice",
                "اعلامیهٔ تخلیه",
                "The public notice says the southern shore was cleared at 04:00. Its paper stock is newer than the rain damage around it, and the route stamp was applied twice.",
                "اعلامیه می‌گوید ساحل جنوبی ساعت ۰۴:۰۰ تخلیه شده است. کاغذ از آثار باران اطرافش تازه‌تر است و مهر مسیر دو بار روی آن خورده است."),

            new Mission0101EvidenceDefinition(
                "evidence.0101.cutoff_radio",
                "mission.0101.evidence.cutoff_radio",
                "Radio",
                new Vector3(11f, 0f, 48f),
                191f, .78f, new Vector3(.9f, .72f, .72f),
                "Cut-off portable radio",
                "بی‌سیم نیمه‌خاموش",
                "The last saved burst ends after the words 'south gate'. The channel counter shows a transmission was received, but no reply was logged.",
                "آخرین پیام ذخیره‌شده پس از عبارت «دروازهٔ جنوبی» قطع می‌شود. شمارندهٔ کانال دریافت پیام را نشان می‌دهد، اما پاسخی ثبت نشده است.")
        };
    }

    public sealed class Mission0101EvidenceClue : MonoBehaviour, IInteractable, IActorEmbodimentCue
    {
        private Mission0101EvidenceDefinition definition;
        private bool discovered;
        private bool discoveredThisInteraction;

        public event Action<Mission0101EvidenceDefinition> Discovered;
        public string EvidenceId => definition != null ? definition.Id : string.Empty;
        public bool IsDiscovered => discovered;
        public ActorAction EmbodiedAction => ActorAction.Inspect;
        public float EmbodiedDuration => 1.15f;
        public bool EmbodiedCueValid => discoveredThisInteraction;
        public Transform EmbodiedFocusTarget => transform;

        public void Configure(Mission0101EvidenceDefinition item)
        {
            definition = item;
            if (definition == null)
            {
                Debug.LogError("Mission 01-01 evidence clue requires a definition.", this);
                enabled = false;
                return;
            }

            BoxCollider box = GetComponent<BoxCollider>();
            if (!box) box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.up * (definition.ColliderSize.y * .5f);
            box.size = definition.ColliderSize;

            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            discovered = save != null && save.Current.campaignEvidenceIds != null &&
                Array.IndexOf(save.Current.campaignEvidenceIds, definition.Id) >= 0;
            box.enabled = !discovered;
        }

        public string GetPrompt()
        {
            if (definition == null) return string.Empty;
            return discovered
                ? FieldUI.L("FIELD NOTE RECORDED", "یادداشت میدانی ثبت شده")
                : FieldUI.L("EXAMINE  /  " + definition.TitleEn,
                    "بررسی  /  " + definition.TitleFa);
        }

        public void Interact(GameObject actor)
        {
            discoveredThisInteraction = false;
            if (discovered || definition == null || !actor ||
                !AdventureSaveSystem.Instance || CampaignDirector.Instance == null)
                return;

            if (!CampaignDirector.Instance.DiscoverEvidence(definition.Id, 1))
            {
                AdventureSaveSystem saveSystem = AdventureSaveSystem.Instance;
                AdventureSaveData save = saveSystem.Current;
                discovered = save.campaignEvidenceIds != null &&
                    Array.IndexOf(save.campaignEvidenceIds, definition.Id) >= 0;
                if (discovered)
                {
                    // Normalize saves made before the world-action marker existed.
                    saveSystem.TryCompleteWorldAction(definition.ActionId);
                    saveSystem.SaveImmediate();
                    BoxCollider box = GetComponent<BoxCollider>();
                    if (box) box.enabled = false;
                }
                return;
            }

            AdventureSaveSystem saveSystem = AdventureSaveSystem.Instance;
            saveSystem.TryCompleteWorldAction(definition.ActionId);
            saveSystem.SaveImmediate();
            discovered = true;
            discoveredThisInteraction = true;
            BoxCollider discoveredCollider = GetComponent<BoxCollider>();
            if (discoveredCollider) discoveredCollider.enabled = false;
            Discovered?.Invoke(definition);
        }
    }
}
