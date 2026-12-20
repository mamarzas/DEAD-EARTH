using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DeadEarth.UI
{
    public sealed class FieldPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler
    {
        public Action<bool> Press;
        public Action<Vector2> Move;
        public bool Look;
        int? owner;
        Vector2 origin;

        public void OnPointerDown(PointerEventData e)
        {
            if (owner.HasValue) return;
            owner=e.pointerId;
            origin=e.position;
            Press?.Invoke(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (owner!=e.pointerId) return;
            if(Look){Move?.Invoke(e.delta);return;}
            Vector2 axis=Vector2.ClampMagnitude((e.position-origin)/Mathf.Max(48,Screen.height*.1f),1);
            Move?.Invoke(axis.normalized*Mathf.InverseLerp(.1f,1f,axis.magnitude));
        }

        public void OnPointerUp(PointerEventData e) { if (owner==e.pointerId) Release(); }
        public void OnEndDrag(PointerEventData e) => OnPointerUp(e);
        void OnDisable() => Release();
        void OnApplicationFocus(bool focus) { if (!focus) Release(); }
        void Release() { if (owner.HasValue) Press?.Invoke(false); owner=null; }
    }
}