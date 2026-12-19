using UnityEngine;

namespace DeadEarth.Input
{
    /// <summary>UI-friendly input adapter. Hook virtual joystick/buttons to these public methods.</summary>
    public sealed class MobileInputService : MonoBehaviour
    {
        public static MobileInputService Instance { get; private set; }
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool FireHeld { get; private set; }
        public bool AimHeld { get; private set; }
        public bool ReloadPressed { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            Move = Vector2.ClampMagnitude(new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"), UnityEngine.Input.GetAxisRaw("Vertical")), 1f);
            SprintHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift);
            if (UnityEngine.Input.GetKeyDown(KeyCode.E)) InteractPressed = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space)) JumpPressed = true;
            FireHeld = UnityEngine.Input.GetMouseButton(0);
            AimHeld = UnityEngine.Input.GetMouseButton(1);
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) ReloadPressed = true;
            if (UnityEngine.Input.GetMouseButton(1))
                LookDelta += new Vector2(UnityEngine.Input.GetAxis("Mouse X"), UnityEngine.Input.GetAxis("Mouse Y"));
#endif
        }

        public void SetMove(Vector2 value) { Move = Vector2.ClampMagnitude(value, 1f); }
        public void AddLookDelta(Vector2 value) { LookDelta += value; }
        public void SetSprint(bool held) { SprintHeld = held; }
        public void SetFire(bool held) { FireHeld = held; }
        public void SetAim(bool held) { AimHeld = held; }
        public void PressReload() { ReloadPressed = true; }
        public bool ConsumeReload() { bool value = ReloadPressed; ReloadPressed = false; return value; }
        public void PressInteract() { InteractPressed = true; }
        public void PressJump() { JumpPressed = true; }

        public bool ConsumeInteract() { bool value = InteractPressed; InteractPressed = false; return value; }
        public bool ConsumeJump() { bool value = JumpPressed; JumpPressed = false; return value; }
        public Vector2 ConsumeLookDelta() { Vector2 value = LookDelta; LookDelta = Vector2.zero; return value; }

        private void OnDisable()
        {
            Move = Vector2.zero; LookDelta = Vector2.zero;
            SprintHeld = false; InteractPressed = false; JumpPressed = false;
            FireHeld = false; AimHeld = false; ReloadPressed = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
