using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeadEarth.UI
{
    public sealed class FieldPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler
    {
        public Action<bool> Press;
        public Action<Vector2> Move;
        public bool Look;
        int? owner;
        Vector2 origin;
        Image image;
        Color normalColor;
        public bool VisualFeedback { get; set; } = true;

        void Awake()
        {
            image = GetComponent<Image>();
            if (image) normalColor = image.color;
        }

        private bool LayoutEditing
        {
            get
            {
                MobileHudLayoutController controller = GetComponentInParent<MobileHudLayoutController>();
                return controller && controller.IsEditing;
            }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (LayoutEditing || owner.HasValue) return;
            owner=e.pointerId;
            origin=e.position;
            Press?.Invoke(true);
            SetVisualState(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (LayoutEditing || owner!=e.pointerId) return;
            Move?.Invoke(Look ? e.delta : Vector2.ClampMagnitude((e.position-origin)/Mathf.Max(48,Screen.height*.1f),1));
        }

        public void OnPointerUp(PointerEventData e) { if (owner==e.pointerId) Release(); }
        public void OnEndDrag(PointerEventData e) => OnPointerUp(e);
        void OnDisable() => Release();
        void OnApplicationFocus(bool focus) { if (!focus) Release(); }
        void Release()
        {
            if (owner.HasValue) Press?.Invoke(false);
            owner = null;
            SetVisualState(false);
        }

        void SetVisualState(bool pressed)
        {
            if (!VisualFeedback) return;
            transform.localScale = pressed ? Vector3.one * .96f : Vector3.one;
            if (image is FieldHudGraphic hudGraphic)
            {
                hudGraphic.SetPressed(pressed);
                return;
            }

            if (image)
                image.color = pressed
                    ? Color.Lerp(normalColor, new Color(.92f, .26f, .095f, .9f), .28f)
                    : normalColor;
        }
    }
}