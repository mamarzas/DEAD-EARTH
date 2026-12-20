using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DeadEarth.Settings;

namespace DeadEarth.Input
{
    /// <summary>Single source of truth for touch UI, fallback touch and desktop input.</summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class MobileInputService : MonoBehaviour
    {
        public static MobileInputService Instance { get; private set; }

        [Header("Fallback touch zones")]
        [SerializeField, Range(0.25f, 0.6f)] private float leftZoneWidth = 0.48f;
        [SerializeField, Range(0.25f, 0.7f)] private float stickZoneHeight = 0.62f;
        [SerializeField, Min(30f)] private float stickRadius = 110f;
        [SerializeField, Range(0f, 0.4f)] private float moveDeadZone = 0.10f;

        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld => uiSprintHeld || desktopSprintHeld || sprintTouchPointers.Count > 0;
        public bool InteractPressed { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool JumpHeld => directJumpHeld || jumpTouchPointers.Count > 0;
        public bool FireHeld => uiFireHeld || desktopFireHeld || fireTouchPointers.Count > 0;
        public bool AimHeld => uiAimHeld || desktopAimHeld || aimTouchPointers.Count > 0;
        public int ActiveSprintPointerCount => sprintTouchPointers.Count;
        public int ActiveFirePointerCount => fireTouchPointers.Count;
        public int ActiveAimPointerCount => aimTouchPointers.Count;
        public int ActiveJumpPointerCount => jumpTouchPointers.Count;
        public bool ReloadPressed { get; private set; }
        public bool RoutedTouch { get; set; }
        private bool crouchToggle, forcedCrouch;
        public bool Crouch => crouchToggle || forcedCrouch;
        public bool CrouchToggle => crouchToggle;
        public void SetForcedCrouch(bool value) => forcedCrouch = value;

        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 moveOrigin;
        private bool uiOwnsMove;
        private bool uiOwnsLook;
        private bool uiSprintHeld, uiFireHeld, uiAimHeld, directJumpHeld;
        private bool desktopSprintHeld, desktopFireHeld, desktopAimHeld;
        private readonly HashSet<int> sprintTouchPointers = new HashSet<int>();
        private readonly HashSet<int> fireTouchPointers = new HashSet<int>();
        private readonly HashSet<int> aimTouchPointers = new HashSet<int>();
        private readonly HashSet<int> jumpTouchPointers = new HashSet<int>();
        private bool hasApplicationFocus = true;
        private bool applicationPaused;
        private bool componentDisabled;
        private float nextHapticTime;
        private bool InputSuspended => !hasApplicationFocus || applicationPaused || componentDisabled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            hasApplicationFocus = Application.isFocused;
        }

        private void OnEnable() => componentDisabled = false;

        private void Update()
        {
            if (InputSuspended)
            {
                ResetInputs();
                return;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (!uiOwnsMove)
                Move = Vector2.ClampMagnitude(new Vector2(
                    UnityEngine.Input.GetAxisRaw("Horizontal"),
                    UnityEngine.Input.GetAxisRaw("Vertical")), 1f);

            desktopSprintHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift);
            desktopFireHeld = UnityEngine.Input.GetMouseButton(0);
            desktopAimHeld = UnityEngine.Input.GetMouseButton(1);

            if (UnityEngine.Input.GetKeyDown(KeyCode.E)) PressInteract();
            SetJump(UnityEngine.Input.GetKey(KeyCode.Space));
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) PressReload();
            if (UnityEngine.Input.GetKeyDown(KeyCode.C)) ToggleCrouch();

            if (desktopAimHeld || UnityEngine.Input.GetMouseButton(2))
                LookDelta += new Vector2(
                    UnityEngine.Input.GetAxis("Mouse X"),
                    UnityEngine.Input.GetAxis("Mouse Y")) * 8f;
#else
            desktopSprintHeld = desktopFireHeld = desktopAimHeld = false;
#endif

            // FieldUI routes mobile touches through EventSystem-backed FieldPad controls.
            // Raw touch zones are only a fallback for scenes without routed UI controls.
            if (!RoutedTouch && Application.isMobilePlatform)
                ReadTouches();
        }

        private void ReadTouches()
        {
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);

                if (touch.phase == TouchPhase.Began)
                {
                    if (EventSystem.current != null &&
                        EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                        continue;

                    if (moveFinger < 0 && IsMoveZone(touch.position))
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (lookFinger < 0 && IsLookZone(touch.position))
                    {
                        lookFinger = touch.fingerId;
                    }
                }

                if (touch.fingerId == moveFinger)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        moveFinger = -1;
                        if (!uiOwnsMove) Move = Vector2.zero;
                    }
                    else if (!uiOwnsMove)
                    {
                        Vector2 raw = (touch.position - moveOrigin) / Mathf.Max(30f, stickRadius);
                        Move = Vector2.ClampMagnitude(raw * CurrentJoystickScale(), 1f);
                        if (Move.magnitude < CurrentDeadZone()) Move = Vector2.zero;
                    }
                }

                if (touch.fingerId == lookFinger)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        lookFinger = -1;
                    else if (!uiOwnsLook)
                        LookDelta += touch.deltaPosition;
                }
            }
        }

        private float CurrentDeadZone()
        {
            GameSettingsService service = GameSettingsService.Instance;
            return service ? service.Current.joystickDeadZone : moveDeadZone;
        }

        private float CurrentJoystickScale()
        {
            GameSettingsService service = GameSettingsService.Instance;
            return service ? service.Current.joystickScale : 1f;
        }

        private bool IsMoveZone(Vector2 position)
        {
            bool leftHanded = GameSettingsService.Instance &&
                              GameSettingsService.Instance.Current.leftHandedLayout;
            bool movementSide = leftHanded
                ? position.x >= Screen.width * (1f - leftZoneWidth)
                : position.x <= Screen.width * leftZoneWidth;
            return movementSide && position.y <= Screen.height * stickZoneHeight;
        }

        private bool IsLookZone(Vector2 position)
        {
            bool leftHanded = GameSettingsService.Instance &&
                              GameSettingsService.Instance.Current.leftHandedLayout;
            return leftHanded
                ? position.x < Screen.width * (1f - leftZoneWidth)
                : position.x > Screen.width * leftZoneWidth;
        }

        public void SetMove(Vector2 value)
        {
            if (InputSuspended) return;
            uiOwnsMove = true;
            Move = Vector2.ClampMagnitude(value * CurrentJoystickScale(), 1f);
            if (Move.magnitude < CurrentDeadZone()) Move = Vector2.zero;
        }

        public void ReleaseMoveControl()
        {
            uiOwnsMove = false;
            Move = Vector2.zero;
            moveFinger = -1;
        }

        public void AddLookDelta(Vector2 value)
        {
            if (InputSuspended) return;
            uiOwnsLook = true;
            LookDelta += value;
        }

        public void ReleaseLookControl()
        {
            uiOwnsLook = false;
            lookFinger = -1;
        }

        public void SetSprint(bool held) => uiSprintHeld = !InputSuspended && held;
        public void SetFire(bool held) => uiFireHeld = !InputSuspended && held;
        public void SetAim(bool held) => uiAimHeld = !InputSuspended && held;

        // Pointer IDs are tracked per action. A finger releasing jump cannot release fire,
        // aim or another finger still holding the same action.
        public void SetSprintPointer(int pointerId, bool held) =>
            UpdatePointerSource(sprintTouchPointers, pointerId, held);

        public void SetFirePointer(int pointerId, bool held) =>
            UpdatePointerSource(fireTouchPointers, pointerId, held);

        public void SetAimPointer(int pointerId, bool held) =>
            UpdatePointerSource(aimTouchPointers, pointerId, held);

        public void SetJumpPointer(int pointerId, bool held)
        {
            bool wasHeld = JumpHeld;
            UpdatePointerSource(jumpTouchPointers, pointerId, held);
            if (!wasHeld && JumpHeld) JumpPressed = true;
        }

        private void UpdatePointerSource(HashSet<int> sources, int pointerId, bool held)
        {
            if (held && !InputSuspended) sources.Add(pointerId);
            else sources.Remove(pointerId);
        }

        public void HapticPulse()
        {
            GameSettingsService service = GameSettingsService.Instance;
            if (!Application.isMobilePlatform || !service ||
                !service.Current.vibrationEnabled || Time.unscaledTime < nextHapticTime)
                return;
            nextHapticTime = Time.unscaledTime + 0.25f;
            Handheld.Vibrate();
        }

        public void SetJump(bool held)
        {
            bool wasHeld = JumpHeld;
            directJumpHeld = !InputSuspended && held;
            if (!wasHeld && JumpHeld) JumpPressed = true;
        }
        public void ToggleCrouch() { if (!InputSuspended) crouchToggle = !crouchToggle; }
        public void PressInteract() { if (!InputSuspended) InteractPressed = true; }
        public void PressJump() { if (!InputSuspended) JumpPressed = true; }
        public void PressReload() { if (!InputSuspended) ReloadPressed = true; }

        public bool ConsumeReload()
        {
            bool value = ReloadPressed;
            ReloadPressed = false;
            return value;
        }

        public bool ConsumeInteract()
        {
            bool value = InteractPressed;
            InteractPressed = false;
            return value;
        }

        public bool ConsumeJump()
        {
            bool value = JumpPressed;
            JumpPressed = false;
            return value;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 value = LookDelta;
            LookDelta = Vector2.zero;
            return value;
        }

        /// <summary>Immediately releases every held input when changing state or losing focus.</summary>
        public void ResetInputs()
        {
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            uiOwnsMove = uiOwnsLook = false;
            uiSprintHeld = uiFireHeld = uiAimHeld = false;
            desktopSprintHeld = desktopFireHeld = desktopAimHeld = false;
            InteractPressed = JumpPressed = ReloadPressed = false;
            directJumpHeld = false;
            sprintTouchPointers.Clear();
            fireTouchPointers.Clear();
            aimTouchPointers.Clear();
            jumpTouchPointers.Clear();
            crouchToggle = forcedCrouch = false;
            moveFinger = lookFinger = -1;
            moveOrigin = Vector2.zero;
        }

        private void OnApplicationFocus(bool focused)
        {
            hasApplicationFocus = focused;
            if (!focused) ResetInputs();
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            if (paused) ResetInputs();
        }

        private void OnDisable()
        {
            componentDisabled = true;
            ResetInputs();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}