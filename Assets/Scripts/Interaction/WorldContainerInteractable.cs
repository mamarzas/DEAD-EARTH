using System.Collections;
using DeadEarth.Characters;
using DeadEarth.UI;
using UnityEngine;

/// <summary>
/// Reusable world interaction for hinged crates, sliding drawers and field radios.
/// The moving part is animated around a real authored pivot; the root collider remains
/// the physical envelope and is never inflated to make interaction easier.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldContainerInteractable : MonoBehaviour, IInteractable, IActorEmbodimentCue
{
    public enum MotionKind { HingedLid, SlidingDrawer, RadioSwitch }

    [Header("Identity")]
    [SerializeField] string objectId = "world.container";
    [SerializeField] string promptEnglish = "Open";
    [SerializeField] string promptPersian = "باز کردن";
    [SerializeField] MotionKind motion = MotionKind.HingedLid;

    [Header("Moving part")]
    [SerializeField] Transform movingPart;
    [SerializeField] Vector3 openEuler = new Vector3(-92f, 0f, 0f);
    [SerializeField] Vector3 slideOffset = new Vector3(0f, 0f, -0.22f);
    [SerializeField, Min(0.1f)] float duration = 0.72f;
    [SerializeField] AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] AudioSource interactionAudio;

    bool isOpen;
    bool animating;
    Coroutine motionRoutine;
    Vector3 closedPosition;
    Quaternion closedRotation;

    public ActorAction EmbodiedAction => motion == MotionKind.RadioSwitch ? ActorAction.Interact : ActorAction.Search;
    public float EmbodiedDuration => duration;
    public bool EmbodiedCueValid => true;
    public Transform EmbodiedFocusTarget => movingPart ? movingPart : transform;
    public bool IsOpen => isOpen;

    void Awake()
    {
        if (!movingPart)
        {
            Debug.LogError("WorldContainerInteractable requires an authored lid, drawer, or radio-switch pivot.", this);
            enabled = false;
            return;
        }
        closedPosition = movingPart.localPosition;
        closedRotation = movingPart.localRotation;
    }

    public string GetPrompt()
    {
        string action = isOpen ? "Close" : promptEnglish;
        string fa = isOpen ? "بستن" : promptPersian;
        return FieldUI.L(action + "  /  " + objectId, fa + "  /  " + objectId);
    }

    public void Interact(GameObject actor)
    {
        if (animating || !movingPart) return;
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = StartCoroutine(AnimateMotion(!isOpen));
    }

    IEnumerator AnimateMotion(bool opening)
    {
        animating = true;
        Vector3 fromPosition = movingPart.localPosition;
        Quaternion fromRotation = movingPart.localRotation;
        Vector3 toPosition = closedPosition;
        Quaternion toRotation = closedRotation;

        if (opening)
        {
            if (motion == MotionKind.SlidingDrawer)
                toPosition = closedPosition + slideOffset;
            else if (motion == MotionKind.HingedLid)
                toRotation = closedRotation * Quaternion.Euler(openEuler);
            else
                toRotation = closedRotation * Quaternion.Euler(0f, 0f, -28f);
        }

        if (interactionAudio && interactionAudio.clip) interactionAudio.Play();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = ease != null ? ease.Evaluate(t) : t;
            movingPart.localPosition = Vector3.LerpUnclamped(fromPosition, toPosition, eased);
            movingPart.localRotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, eased);
            yield return null;
        }

        movingPart.localPosition = toPosition;
        movingPart.localRotation = toRotation;
        isOpen = opening;
        animating = false;
        motionRoutine = null;
    }

    void OnDisable()
    {
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = null;
        animating = false;
    }
}