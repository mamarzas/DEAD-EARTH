using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeadEarth.UI
{
    /// <summary>
    /// Pointer-safe touch pad. Drag surfaces capture one pointer; action buttons track
    /// every active pointer independently so releasing one finger cannot cancel another.
    /// </summary>
    public sealed class FieldPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler
    {
        public Action<bool> Press;
        public Action<int, bool> PointerPress;
        public Action<Vector2> Move;
        public bool Look;

        private readonly HashSet<int> activePointers = new HashSet<int>();
        private int? dragOwner;
        private Vector2 origin;
        private Image image;
        private Color normalColor;
        public bool VisualFeedback { get; set; } = true;

        private bool IsDragSurface => Look || Move != null;
        private bool IsPressed => activePointers.Count > 0;

        private void Awake()
        {
            image = GetComponent<Image>();
            if (image) normalColor = image.color;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!activePointers.Add(e.pointerId)) return;

            if (IsDragSurface)
            {
                // A joystick/look surface has one analog owner. Other fingers remain free
                // to interact with separate controls elsewhere on the screen.
                if (dragOwner.HasValue)
                {
                    activePointers.Remove(e.pointerId);
                    return;
                }

                dragOwner = e.pointerId;
                origin = e.position;
                Press?.Invoke(true);
            }
            else if (PointerPress != null)
            {
                PointerPress(e.pointerId, true);
            }
            else if (activePointers.Count == 1)
            {
                // Legacy button callbacks are edge-triggered across all fingers on this pad.
                Press?.Invoke(true);
            }

            SetVisualState(IsPressed);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragOwner != e.pointerId) return;
            Move?.Invoke(Look
                ? e.delta
                : Vector2.ClampMagnitude((e.position - origin) / Mathf.Max(48, Screen.height * .1f), 1f));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!activePointers.Remove(e.pointerId)) return;

            if (dragOwner == e.pointerId)
            {
                dragOwner = null;
                Press?.Invoke(false);
            }
            else if (PointerPress != null)
            {
                PointerPress(e.pointerId, false);
            }
            else if (!IsDragSurface && activePointers.Count == 0)
            {
                Press?.Invoke(false);
            }

            SetVisualState(IsPressed);
        }

        public void OnEndDrag(PointerEventData e) => OnPointerUp(e);

        private void OnDisable() => ReleaseAll();
        private void OnApplicationFocus(bool focus) { if (!focus) ReleaseAll(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseAll(); }

        private void ReleaseAll()
        {
            if (dragOwner.HasValue)
            {
                Press?.Invoke(false);
                dragOwner = null;
            }
            else if (activePointers.Count > 0)
            {
                if (PointerPress != null)
                {
                    foreach (int pointerId in activePointers)
                        PointerPress(pointerId, false);
                }
                else if (!IsDragSurface)
                {
                    Press?.Invoke(false);
                }
            }

            activePointers.Clear();
            SetVisualState(false);
        }

        private void SetVisualState(bool pressed)
        {
            if (!VisualFeedback) return;
            transform.localScale = pressed ? Vector3.one * .96f : Vector3.one;
            if (image)
                image.color = pressed
                    ? Color.Lerp(normalColor, new Color(.92f, .26f, .095f, .9f), .28f)
                    : normalColor;
        }
    }
}