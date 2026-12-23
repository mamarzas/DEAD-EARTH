using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Input;
using DeadEarth.Inventory;
using DeadEarth.UI;

namespace DeadEarth.Survival
{
    /// <summary>Handheld transceiver interaction with battery cost, signal simulation and randomized intel.</summary>
    public sealed class FieldRadio : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(0f, 1f)] float baseSignal = .72f;
        [SerializeField, Min(1)] int batteryCost = 1;
        static readonly string[] Callsigns = { "Cypher", "North Relay", "Echo-7", "Medix", "Redbay Control" };
        static readonly string[] Messages =
        {
            "A patrol has changed its route. Avoid the exposed road.",
            "Medical supplies were reported near the old checkpoint.",
            "The eastern relay is silent. Do not trust its beacon.",
            "A survivor convoy was seen moving through the low ground.",
            "Enemy communications are active. Keep radio traffic brief."
        };
        static readonly string[] Persian =
        {
            "گشت دشمن مسیر خود را تغییر داده است. از جاده باز دوری کنید.",
            "گزارش شده تجهیزات پزشکی نزدیک ایست بازرسی قدیمی وجود دارد.",
            "رله شرقی خاموش است. به نشانگر آن اعتماد نکنید.",
            "یک کاروان بازماندگان در مسیر پست حرکت می‌کند.",
            "ارتباطات دشمن فعال است. مکالمات رادیویی را کوتاه نگه دارید."
        };
        string lastMessage = "No transmission";
        float nextTransmission;

        public string GetPrompt() => FieldUI.L("USE FIELD RADIO  /  BATTERY 1", "استفاده از رادیو  /  باتری ۱");

        public void Interact(GameObject actorObject)
        {
            if (Time.time < nextTransmission || !actorObject) return;
            FieldActor actor = actorObject.GetComponent<FieldActor>();
            if (!actor) actor = actorObject.GetComponentInParent<FieldActor>();
            if (!actor || !actor.Inventory) return;
            if (!actor.Inventory.Remove("battery-cell", batteryCost)) return;
            int index = Random.Range(0, Messages.Length);
            float obstruction = Mathf.Clamp01((actor.transform.position.y < 1f ? .08f : .22f) + Random.Range(0f, .38f));
            float quality = Mathf.Clamp01(baseSignal - obstruction);
            lastMessage = quality < .24f
                ? FieldUI.L("STATIC: SIGNAL TOO WEAK", "پارازیت: سیگنال بسیار ضعیف است")
                : FieldUI.L(Callsigns[index] + ": " + Messages[index], Callsigns[index] + ": " + Persian[index]);
            nextTransmission = Time.time + Random.Range(18f, 42f);
            MobileInputService.Instance?.HapticPulse();
            if (actor.InventoryPanel) actor.InventoryPanel.ShowNotice(lastMessage);
            Debug.Log("[FIELD RADIO] " + lastMessage, this);
        }
    }
}
