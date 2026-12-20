using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using DeadEarth.Input;
using DeadEarth.UI;

namespace DeadEarth.Tests
{
    public sealed class MobileInputMultiTouchTests
    {
        readonly List<GameObject> controls = new List<GameObject>();
        GameObject inputObject;
        MobileInputService input;
        bool previousRoutedTouch;
        bool hasPreviousRoutingState;

        GameObject CreateControl(string name)
        {
            GameObject control = new GameObject(name);
            controls.Add(control);
            return control;
        }

        [UnityTearDown]
        public IEnumerator RestoreInputAfterTest()
        {
            for (int i = 0; i < controls.Count; i++)
                if (controls[i]) Object.Destroy(controls[i]);
            controls.Clear();

            if (input)
            {
                input.ResetInputs();
                if (hasPreviousRoutingState)
                    input.RoutedTouch = previousRoutedTouch;
            }

            if (inputObject) Object.Destroy(inputObject);
            inputObject = null;
            input = null;
            hasPreviousRoutingState = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EightHudActionsRemainIndependentAcrossEightPointers()
        {
            input = MobileInputService.Instance;
            if (!input)
            {
                inputObject = new GameObject("Multi-touch input test");
                input = inputObject.AddComponent<MobileInputService>();
            }

            previousRoutedTouch = input.RoutedTouch;
            hasPreviousRoutingState = true;
            input.ResetInputs();
            input.RoutedTouch = true;

            var movePad = CreateControl("Move pad test").AddComponent<FieldPad>();
            movePad.Press = held =>
            {
                if (!held) input.ReleaseMoveControl();
            };
            movePad.Move = input.SetMove;

            var jumpPad = CreateControl("Jump pad test").AddComponent<FieldPad>();
            jumpPad.Press = input.SetJump;

            var lookPad = CreateControl("Look pad test").AddComponent<FieldPad>();
            lookPad.Look = true;
            lookPad.Press = held =>
            {
                if (!held) input.ReleaseLookControl();
            };
            lookPad.Move = input.AddLookDelta;

            var sprintPad = CreateControl("Sprint pad test").AddComponent<FieldPad>();
            sprintPad.Press = input.SetSprint;

            var interactPad = CreateControl("Interact pad test").AddComponent<FieldPad>();
            interactPad.Press = held =>
            {
                if (held) input.PressInteract();
            };

            var crouchPad = CreateControl("Crouch pad test").AddComponent<FieldPad>();
            crouchPad.Press = held =>
            {
                if (held) input.ToggleCrouch();
            };

            var firePad = CreateControl("Fire pad test").AddComponent<FieldPad>();
            firePad.Press = input.SetFire;

            var aimPad = CreateControl("Aim pad test").AddComponent<FieldPad>();
            aimPad.Press = input.SetAim;

            movePad.OnPointerDown(Pointer(101, new Vector2(100f, 100f)));
            movePad.OnDrag(Pointer(101, new Vector2(100f, 175f), new Vector2(0f, 75f)));
            jumpPad.OnPointerDown(Pointer(202, new Vector2(200f, 200f)));
            lookPad.OnPointerDown(Pointer(303, new Vector2(300f, 300f)));
            lookPad.OnDrag(Pointer(303, new Vector2(320f, 312f), new Vector2(20f, 12f)));
            sprintPad.OnPointerDown(Pointer(404, new Vector2(400f, 400f)));
            interactPad.OnPointerDown(Pointer(505, new Vector2(500f, 500f)));
            crouchPad.OnPointerDown(Pointer(606, new Vector2(600f, 600f)));
            firePad.OnPointerDown(Pointer(707, new Vector2(700f, 700f)));
            aimPad.OnPointerDown(Pointer(808, new Vector2(800f, 800f)));

            Assert.Greater(input.Move.magnitude, 0.1f,
                "Movement should retain its own touch pointer.");
            Assert.IsTrue(input.JumpHeld,
                "Jump should remain held while seven other controls receive touches.");
            Assert.IsTrue(input.ConsumeJump(),
                "The jump edge should be delivered once while the hold remains active.");
            Assert.Greater(input.LookDelta.magnitude, 0f,
                "Camera-look should keep its own delta stream.");
            Assert.IsTrue(input.SprintHeld,
                "Sprint should remain held independently.");
            Assert.IsTrue(input.ConsumeInteract(),
                "A separate interact tap should not be swallowed by the other pointers.");
            Assert.IsTrue(input.CrouchToggle,
                "Crouch should respond while the other pointers remain active.");
            Assert.IsTrue(input.FireHeld,
                "Firing should remain held independently while jumping.");
            Assert.IsTrue(input.AimHeld,
                "Aiming should remain held independently while jumping and firing.");

            jumpPad.OnPointerUp(Pointer(202, new Vector2(200f, 200f)));
            Assert.IsFalse(input.JumpHeld);
            Assert.IsTrue(input.FireHeld,
                "Releasing the jump pointer must not release the fire pointer.");
            Assert.IsTrue(input.AimHeld,
                "Releasing the jump pointer must not release the aim pointer.");
            Assert.Greater(input.Move.magnitude, 0.1f);
            Assert.Greater(input.LookDelta.magnitude, 0f);
            Assert.IsTrue(input.SprintHeld);
            Assert.IsTrue(input.CrouchToggle);

            firePad.OnPointerUp(Pointer(707, new Vector2(700f, 700f)));
            Assert.IsFalse(input.FireHeld);
            Assert.IsTrue(input.AimHeld,
                "Releasing fire must not release the independently-held aim pointer.");

            aimPad.OnPointerUp(Pointer(808, new Vector2(800f, 800f)));
            Assert.IsFalse(input.AimHeld);

            movePad.OnPointerUp(Pointer(101, new Vector2(100f, 175f)));
            lookPad.OnPointerUp(Pointer(303, new Vector2(320f, 312f)));
            sprintPad.OnPointerUp(Pointer(404, new Vector2(400f, 400f)));
            Assert.AreEqual(Vector2.zero, input.Move);
            Assert.IsFalse(input.SprintHeld);
            Assert.IsTrue(input.CrouchToggle);

            yield return null;
        }

        static PointerEventData Pointer(int id, Vector2 position, Vector2 delta = default)
        {
            return new PointerEventData(null)
            {
                pointerId = id,
                position = position,
                delta = delta
            };
        }
    }
}