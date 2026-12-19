using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.Input
{
    /// <summary>Unified touch and desktop input facade. UI button states are kept separate from fallback input.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MobileInputService : MonoBehaviour
    {
        public static MobileInputService Instance { get; private set; }

        [Header("Touch layout")]
        [SerializeField, Range(0.25f, 0.6f)] private float leftZoneWidth = 0.48f;
        [SerializeField, Range(0.25f, 0.7f)] private float stickZoneHeight = 0.62f;
        [SerializeField, Min(30f)] private float stickRadius = 110f;
        [SerializeField, Min(0f)] private float moveDeadZone = 0.12f;

        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld => uiSprintHeld || desktopSprintHeld;
        public bool InteractPressed { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool FireHeld => uiFireHeld || desktopFireHeld;
        public bool AimHeld => uiAimHeld || desktopAimHeld;
        public bool ReloadPressed { get; private set; }

        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 moveOrigin;
        private bool uiOwnsMove;
        private bool uiOwnsLook;
        private bool uiSprintHeld, uiFireHeld, uiAimHeld;
        private bool desktopSprintHeld, desktopFireHeld, desktopAimHeld;
        private bool hasApplicationFocus = true;
        private bool applicationPaused;
        private bool componentDisabled;
        private bool inputSuspended => !hasApplicationFocus || applicationPaused || componentDisabled;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            hasApplicationFocus = Application.isFocused;
        }

        private void Update()
        {
            if (inputSuspended) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (!uiOwnsMove)
                Move = Vector2.ClampMagnitude(new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"),
                    UnityEngine.Input.GetAxisRaw("Vertical")), 1f);
            desktopSprintHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift);
            desktopFireHeld = UnityEngine.Input.GetMouseButton(0);
            desktopAimHeld = UnityEngine.Input.GetMouseButton(1);
            if (UnityEngine.Input.GetKeyDown(KeyCode.E)) PressInteract();
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space)) PressJump();
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) PressReload();
            if (desktopAimHeld)
                LookDelta += new Vector2(UnityEngine.Input.GetAxis("Mouse X"), UnityEngine.Input.GetAxis("Mouse Y")) * 8f;
#else
            desktopSprintHeld = desktopFireHeld = desktopAimHeld = false;
#endif
            if (Application.isMobilePlatform || UnityEngine.Input.touchCount > 0) ReadTouches();
        }

        private void ReadTouches()
        {
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    if (!uiOwnsMove && moveFinger == -1 && IsMoveZone(touch.position))
                    {
                        moveFinger = touch.fingerId;
                        moveOrigin = touch.position;
                    }
                    else if (!uiOwnsLook && lookFinger == -1 && IsLookZone(touch.position))
                        lookFinger = touch.fingerId;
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
                        Vector2 raw = (touch.position - moveOrigin) / stickRadius;
                        Move = Vector2.ClampMagnitude(raw, 1f);
                        float configuredDeadZone = GameSettingsService.Instance ? GameSettingsService.Instance.Current.joystickDeadZone : moveDeadZone;
                        if (Move.magnitude < configuredDeadZone) Move = Vector2.zero;
                    }
                }

                if (touch.fingerId == lookFinger)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) lookFinger = -1;
                    else if (!uiOwnsLook) LookDelta += touch.deltaPosition;
                }
            }
        }

        private bool IsMoveZone(Vector2 position)
        {
            bool leftHanded = GameSettingsService.Instance && GameSettingsService.Instance.Current.leftHandedLayout;
            bool inMovementSide = leftHanded
                ? position.x >= Screen.width * (1f - leftZoneWidth)
                : position.x <= Screen.width * leftZoneWidth;
            return inMovementSide && position.y <= Screen.height * stickZoneHeight;
        }

        private bool IsLookZone(Vector2 position)
        {
            bool leftHanded = GameSettingsService.Instance && GameSettingsService.Instance.Current.leftHandedLayout;
            return leftHanded
                ? position.x < Screen.width * (1f - leftZoneWidth)
                : position.x > Screen.width * leftZoneWidth;
        }

        public void SetMove(Vector2 value) { uiOwnsMove = true; Move = Vector2.ClampMagnitude(value, 1f); }
        public void ReleaseMoveControl() { uiOwnsMove = false; Move = Vector2.zero; moveFinger = -1; }
        public void AddLookDelta(Vector2 value) { uiOwnsLook = true; LookDelta += value; }
        public void ReleaseLookControl() { uiOwnsLook = false; lookFinger = -1; }
        public void SetSprint(bool held) => uiSprintHeld = held;
        public void SetFire(bool held) => uiFireHeld = held;
        public void SetAim(bool held) => uiAimHeld = held;
        public void PressInteract() => InteractPressed = true;
        public void PressJump() => JumpPressed = true;
        public void PressReload() => ReloadPressed = true;
        public bool ConsumeReload() { bool value = ReloadPressed; ReloadPressed = false; return value; }
        public bool ConsumeInteract() { bool value = InteractPressed; InteractPressed = false; return value; }
        public bool ConsumeJump() { bool value = JumpPressed; JumpPressed = false; return value; }
        public Vector2 ConsumeLookDelta() { Vector2 value = LookDelta; LookDelta = Vector2.zero; return value; }

        private void OnApplicationFocus(bool hasFocus)
        {
            hasApplicationFocus = hasFocus;
            if (!hasFocus) ReleaseAllInputs();
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            if (paused) ReleaseAllInputs();
        }

        private void ReleaseAllInputs()
        {
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            uiOwnsMove = uiOwnsLook = false;
            uiSprintHeld = uiFireHeld = uiAimHeld = false;
            desktopSprintHeld = desktopFireHeld = desktopAimHeld = false;
            InteractPressed = JumpPressed = ReloadPressed = false;
            moveFinger = lookFinger = -1;
        }

        private void OnDisable()
        {
            componentDisabled = true;
            ReleaseAllInputs();
        }

        private void OnEnable() { componentDisabled = false; }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}