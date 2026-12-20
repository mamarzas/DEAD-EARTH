using UnityEngine;
using UnityEngine.UI;

namespace DeadEarth.UI
{
    /// <summary>
    /// Custom, resolution-independent vector graphic for the survival HUD.
    /// Draws its own dark circular control plate and a single consistent icon family.
    /// </summary>
    [AddComponentMenu("DEAD-EARTH/UI/Field HUD Graphic")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FieldHudGraphic : Image
    {
        public enum IconKind { None, Move, Sprint, Jump, Crouch, Interact, Health, Pause, Journal, Compass, Fire, Aim, Reload, Swap }

        [SerializeField] private IconKind iconKind;
        [SerializeField] private bool joystickPad;
        private Vector2 analogValue;
        private bool pressed;

        private static readonly Color Panel = new Color(.018f, .045f, .061f, .88f);
        private static readonly Color QuietRing = new Color(.76f, .85f, .87f, .34f);
        private static readonly Color Frost = new Color(.93f, .96f, .96f, 1f);
        private static readonly Color Ember = new Color(.96f, .31f, .15f, 1f);

        public void Configure(IconKind kind, bool asJoystick = false)
        {
            iconKind = kind;
            joystickPad = asJoystick;
            raycastTarget = true;
            color = Frost;
            SetVerticesDirty();
        }

        public void SetPressed(bool value)
        {
            if (pressed == value) return;
            pressed = value;
            color = pressed ? Ember : Frost;
            SetVerticesDirty();
        }

        public void SetAnalog(Vector2 value)
        {
            analogValue = Vector2.ClampMagnitude(value, 1f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= 1f) return;

            Vector2 center = rect.center;
            float outer = size * .465f;
            float line = Mathf.Max(1.6f, size * .021f);
            Color accent = color;
            accent.a = 1f;

            DrawDisc(vh, center, outer, Panel);
            DrawRing(vh, center, outer, QuietRing, Mathf.Max(1.2f, size * .010f));
            DrawRing(vh, center, outer * .91f,
                new Color(accent.r, accent.g, accent.b, pressed ? .9f : .52f),
                Mathf.Max(1.5f, size * .014f));

            if (joystickPad)
            {
                DrawRing(vh, center, outer * .64f, QuietRing, Mathf.Max(1.1f, size * .009f));
                DrawDisc(vh, center, outer * .21f, new Color(.10f, .16f, .18f, .96f));
                Vector2 knob = center + analogValue * outer * .39f;
                DrawDisc(vh, knob, outer * .19f, new Color(.07f, .12f, .14f, .98f));
                DrawRing(vh, knob, outer * .19f, accent, line);
                DrawCircle(vh, knob, outer * .055f, accent, line * .8f);
                return;
            }

            DrawGlyph(vh, iconKind, center, outer * .67f, accent, line);
        }

        private static Vector2 P(Vector2 center, float radius, float x, float y) =>
            center + new Vector2(x, y) * radius;

        private static UIVertex Vertex(Vector2 point, Color tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(point.x, point.y, 0f);
            vertex.color = tint;
            return vertex;
        }

        private static void DrawLine(VertexHelper vh, Vector2 a, Vector2 b, Color tint, float width)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < .0001f) return;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            int start = vh.currentVertCount;
            vh.AddVert(Vertex(a + normal, tint));
            vh.AddVert(Vertex(a - normal, tint));
            vh.AddVert(Vertex(b - normal, tint));
            vh.AddVert(Vertex(b + normal, tint));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void DrawDisc(VertexHelper vh, Vector2 center, float radius, Color tint)
        {
            const int segments = 36;
            int start = vh.currentVertCount;
            vh.AddVert(Vertex(center, tint));
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.PI * 2f * i / segments;
                vh.AddVert(Vertex(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint));
            }
            for (int i = 1; i <= segments; i++)
                vh.AddTriangle(start, start + i, start + i + 1);
        }

        private static void DrawRing(VertexHelper vh, Vector2 center, float radius, Color tint, float width)
        {
            const int segments = 40;
            Vector2 previous = center + Vector2.right * radius;
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.PI * 2f * i / segments;
                Vector2 next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                DrawLine(vh, previous, next, tint, width);
                previous = next;
            }
        }

        private static void DrawCircle(VertexHelper vh, Vector2 center, float radius, Color tint, float width) =>
            DrawRing(vh, center, radius, tint, width);

        private static void DrawPath(VertexHelper vh, Vector2 center, float radius,
            Color tint, float width, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
                DrawLine(vh, P(center, radius, points[i - 1].x, points[i - 1].y),
                    P(center, radius, points[i].x, points[i].y), tint, width);
        }

        private static void DrawArrow(VertexHelper vh, Vector2 center, float radius,
            Vector2 from, Vector2 to, Color tint, float width)
        {
            Vector2 a = P(center, radius, from.x, from.y);
            Vector2 b = P(center, radius, to.x, to.y);
            DrawLine(vh, a, b, tint, width);
            Vector2 direction = (b - a).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            float head = radius * .15f;
            DrawLine(vh, b, b - direction * head + side * head * .72f, tint, width);
            DrawLine(vh, b, b - direction * head - side * head * .72f, tint, width);
        }

        private static void DrawGlyph(VertexHelper vh, IconKind kind,
            Vector2 center, float radius, Color tint, float width)
        {
            switch (kind)
            {
                case IconKind.Move:
                    DrawCircle(vh, center, radius * .13f, tint, width);
                    DrawArrow(vh, center, radius, new Vector2(0f, .13f), new Vector2(0f, .52f), tint, width);
                    DrawArrow(vh, center, radius, new Vector2(0f, -.13f), new Vector2(0f, -.52f), tint, width);
                    DrawArrow(vh, center, radius, new Vector2(.13f, 0f), new Vector2(.52f, 0f), tint, width);
                    DrawArrow(vh, center, radius, new Vector2(-.13f, 0f), new Vector2(-.52f, 0f), tint, width);
                    break;

                case IconKind.Sprint:
                    DrawCircle(vh, P(center, radius, -.13f, .38f), radius * .105f, tint, width);
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.12f, .23f), new Vector2(.02f, .02f), new Vector2(.30f, .13f));
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(.02f, .02f), new Vector2(-.24f, -.16f), new Vector2(-.48f, -.12f));
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(.02f, .02f), new Vector2(.27f, -.18f), new Vector2(.46f, -.43f));
                    DrawLine(vh, P(center, radius, -.02f, .19f), P(center, radius, .30f, .38f), tint, width);
                    DrawLine(vh, P(center, radius, -.42f, -.29f), P(center, radius, -.57f, -.29f), tint, width);
                    DrawLine(vh, P(center, radius, -.35f, -.43f), P(center, radius, -.52f, -.43f), tint, width);
                    break;

                case IconKind.Jump:
                    DrawArrow(vh, center, radius, new Vector2(0f, -.48f), new Vector2(0f, .49f), tint, width * 1.2f);
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.42f, -.30f), new Vector2(-.25f, -.43f),
                        new Vector2(0f, -.47f), new Vector2(.25f, -.43f), new Vector2(.42f, -.30f));
                    break;

                case IconKind.Crouch:
                    DrawCircle(vh, P(center, radius, -.28f, .32f), radius * .105f, tint, width);
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.22f, .19f), new Vector2(-.02f, -.02f),
                        new Vector2(.34f, -.05f), new Vector2(.49f, -.25f));
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.02f, -.02f), new Vector2(-.20f, -.25f), new Vector2(-.46f, -.25f));
                    DrawLine(vh, P(center, radius, .20f, -.08f), P(center, radius, .48f, -.08f), tint, width);
                    break;

                case IconKind.Interact:
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.42f, -.48f), new Vector2(-.42f, .48f),
                        new Vector2(.22f, .48f), new Vector2(.22f, -.48f));
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(-.05f, -.40f), new Vector2(.48f, -.23f),
                        new Vector2(.48f, .39f), new Vector2(-.05f, .48f));
                    DrawCircle(vh, P(center, radius, -.25f, .02f), radius * .035f, tint, width);
                    break;

                case IconKind.Health:
                    DrawPath(vh, center, radius, tint, width * 1.1f,
                        new Vector2(0f, -.48f), new Vector2(-.43f, -.08f),
                        new Vector2(-.43f, .19f), new Vector2(-.27f, .39f),
                        new Vector2(-.10f, .39f), new Vector2(0f, .22f),
                        new Vector2(.10f, .39f), new Vector2(.27f, .39f),
                        new Vector2(.43f, .19f), new Vector2(.43f, -.08f),
                        new Vector2(0f, -.48f));
                    break;

                case IconKind.Pause:
                    DrawLine(vh, P(center, radius, -.23f, -.43f), P(center, radius, -.23f, .43f), tint, width * 2.4f);
                    DrawLine(vh, P(center, radius, .23f, -.43f), P(center, radius, .23f, .43f), tint, width * 2.4f);
                    break;

                case IconKind.Journal:
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(0f, -.42f), new Vector2(-.43f, -.31f),
                        new Vector2(-.43f, .42f), new Vector2(0f, .31f), new Vector2(0f, -.42f));
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(0f, -.42f), new Vector2(.43f, -.31f),
                        new Vector2(.43f, .42f), new Vector2(0f, .31f));
                    DrawLine(vh, P(center, radius, 0f, -.42f), P(center, radius, 0f, .31f), tint, width);
                    break;

                case IconKind.Fire:
                    DrawCircle(vh, center, radius * .30f, tint, width);
                    DrawCircle(vh, center, radius * .07f, tint, width);
                    DrawLine(vh, P(center, radius, 0f, .43f), P(center, radius, 0f, .59f), tint, width);
                    DrawLine(vh, P(center, radius, 0f, -.43f), P(center, radius, 0f, -.59f), tint, width);
                    DrawLine(vh, P(center, radius, .43f, 0f), P(center, radius, .59f, 0f), tint, width);
                    DrawLine(vh, P(center, radius, -.43f, 0f), P(center, radius, -.59f, 0f), tint, width);
                    break;

                case IconKind.Aim:
                    DrawRing(vh, center, radius * .43f, tint, width);
                    DrawRing(vh, center, radius * .17f, tint, width);
                    DrawCircle(vh, center, radius * .055f, tint, width);
                    DrawLine(vh, P(center, radius, 0f, .47f), P(center, radius, 0f, .61f), tint, width);
                    DrawLine(vh, P(center, radius, 0f, -.47f), P(center, radius, 0f, -.61f), tint, width);
                    DrawLine(vh, P(center, radius, .47f, 0f), P(center, radius, .61f, 0f), tint, width);
                    DrawLine(vh, P(center, radius, -.47f, 0f), P(center, radius, -.61f, 0f), tint, width);
                    break;

                case IconKind.Reload:
                    DrawRing(vh, center, radius * .39f, tint, width);
                    DrawArrow(vh, center, radius, new Vector2(.16f, .40f), new Vector2(.49f, .42f), tint, width);
                    break;

                case IconKind.Swap:
                    DrawArrow(vh, center, radius, new Vector2(-.48f, .20f), new Vector2(.46f, .20f), tint, width);
                    DrawArrow(vh, center, radius, new Vector2(.48f, -.20f), new Vector2(-.46f, -.20f), tint, width);
                    break;

                case IconKind.Compass:
                    DrawRing(vh, center, radius * .46f, tint, width);
                    DrawPath(vh, center, radius, tint, width,
                        new Vector2(0f, .48f), new Vector2(.17f, -.08f),
                        new Vector2(0f, -.01f), new Vector2(-.17f, -.08f), new Vector2(0f, .48f));
                    DrawCircle(vh, center, radius * .055f, tint, width);
                    break;
            }
        }
    }
}