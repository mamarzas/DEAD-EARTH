using UnityEngine;
using UnityEngine.UI;

namespace DeadEarth.UI
{
    public enum MenuGlyphKind
    {
        Target,
        Rifle,
        Sidearm,
        Dossier,
        Signal,
        Settings,
        Exit,
        Lock,
        Audio,
        Display,
        Controls,
        Accessibility,
        Gameplay,
        Interface,
        Reset,
        Campaign,
        Personnel,
        Archive,
        Evidence,
        Compass,
        Radio,
        Medical,
        Ammo,
        Objective,
        Interact,
        Confirm,
        Warning,
        Save,
        Resume,
        Back
    }

    /// <summary>Small resolution-independent line icons for the field command interface.</summary>
    [AddComponentMenu("")]
    public sealed class MenuGlyph : MaskableGraphic
    {
        public MenuGlyphKind glyph = MenuGlyphKind.Target;
        private const float OpticalStrokeScale = 1.6667f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width, rect.height) / 64f;
            Vector2 origin = rect.center;

            Vector2 P(float x, float y) => origin + new Vector2(x - 32f, y - 32f) * scale;

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                int start = vh.currentVertCount;
                UIVertex v = UIVertex.simpleVert;
                v.color = color;
                v.position = a; vh.AddVert(v);
                v.position = b; vh.AddVert(v);
                v.position = c; vh.AddVert(v);
                v.position = d; vh.AddVert(v);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }

            void Line(Vector2 a, Vector2 b, float thickness = 3.2f)
            {
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < 0.0001f) return;
                Vector2 normal = new Vector2(-delta.y, delta.x).normalized *
                    (thickness * scale * .5f * OpticalStrokeScale);
                Quad(a + normal, b + normal, b - normal, a - normal);
            }

            void Poly(float[,] points, bool closed, float thickness = 3.2f)
            {
                int count = points.GetLength(0);
                for (int i = 1; i < count; i++)
                    Line(P(points[i - 1, 0], points[i - 1, 1]), P(points[i, 0], points[i, 1]), thickness);
                if (closed && count > 2)
                    Line(P(points[count - 1, 0], points[count - 1, 1]), P(points[0, 0], points[0, 1]), thickness);
            }

            void Circle(float cx, float cy, float radius, float thickness = 3f, int segments = 28)
            {
                Vector2 previous = P(cx + radius, cy);
                for (int i = 1; i <= segments; i++)
                {
                    float angle = Mathf.PI * 2f * i / segments;
                    Vector2 next = P(cx + Mathf.Cos(angle) * radius, cy + Mathf.Sin(angle) * radius);
                    Line(previous, next, thickness);
                    previous = next;
                }
            }

            switch (glyph)
            {
                case MenuGlyphKind.Target:
                    Circle(32, 32, 21, 3f);
                    Circle(32, 32, 7, 3f);
                    Line(P(32, 3), P(32, 15), 3f);
                    Line(P(32, 49), P(32, 61), 3f);
                    Line(P(3, 32), P(15, 32), 3f);
                    Line(P(49, 32), P(61, 32), 3f);
                    break;

                case MenuGlyphKind.Rifle:
                    Poly(new float[,] { { 8, 24 }, { 48, 24 }, { 58, 28 }, { 58, 34 }, { 47, 34 }, { 40, 37 }, { 23, 37 }, { 20, 45 }, { 13, 45 }, { 15, 36 }, { 8, 34 } }, true, 3.4f);
                    Line(P(23, 24), P(23, 18), 3f);
                    Line(P(30, 37), P(33, 48), 3f);
                    Line(P(45, 24), P(45, 18), 3f);
                    break;

                case MenuGlyphKind.Sidearm:
                    Poly(new float[,] { { 11, 23 }, { 51, 23 }, { 56, 28 }, { 56, 34 }, { 38, 34 }, { 31, 39 }, { 27, 55 }, { 18, 55 }, { 21, 37 }, { 11, 34 } }, true, 3.3f);
                    Line(P(18, 23), P(18, 17), 3f);
                    Line(P(43, 23), P(43, 17), 3f);
                    break;

                case MenuGlyphKind.Dossier:
                    Poly(new float[,] { { 17, 8 }, { 43, 8 }, { 51, 16 }, { 51, 56 }, { 13, 56 }, { 13, 8 } }, true, 3.1f);
                    Line(P(42, 9), P(42, 17), 2.8f);
                    Line(P(42, 17), P(50, 17), 2.8f);
                    Line(P(21, 28), P(43, 28), 2.5f);
                    Line(P(21, 36), P(43, 36), 2.5f);
                    Line(P(21, 44), P(37, 44), 2.5f);
                    break;

                case MenuGlyphKind.Signal:
                    Circle(32, 49, 4, 3f, 16);
                    Poly(new float[,] { { 18, 38 }, { 22, 32 }, { 27, 28 }, { 32, 27 }, { 37, 28 }, { 42, 32 }, { 46, 38 } }, false, 3.1f);
                    Poly(new float[,] { { 8, 29 }, { 13, 21 }, { 21, 14 }, { 32, 10 }, { 43, 14 }, { 51, 21 }, { 56, 29 } }, false, 3.1f);
                    Line(P(32, 43), P(32, 18), 2.8f);
                    break;

                case MenuGlyphKind.Settings:
                    Circle(32, 32, 15, 4f, 24);
                    Circle(32, 32, 5, 3f, 20);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = Mathf.PI * 2f * i / 8f;
                        Line(P(32 + Mathf.Cos(a) * 18, 32 + Mathf.Sin(a) * 18),
                             P(32 + Mathf.Cos(a) * 25, 32 + Mathf.Sin(a) * 25), 4f);
                    }
                    break;

                case MenuGlyphKind.Exit:
                    Poly(new float[,] { { 15, 9 }, { 39, 9 }, { 39, 55 }, { 15, 55 } }, true, 3.3f);
                    Line(P(28, 32), P(58, 32), 3.8f);
                    Line(P(48, 22), P(58, 32), 3.8f);
                    Line(P(48, 42), P(58, 32), 3.8f);
                    break;

                case MenuGlyphKind.Lock:
                    Poly(new float[,] { { 14, 29 }, { 50, 29 }, { 50, 56 }, { 14, 56 } }, true, 3.4f);
                    Poly(new float[,] { { 21, 29 }, { 21, 20 }, { 24, 13 }, { 32, 9 }, { 40, 13 }, { 43, 20 }, { 43, 29 } }, false, 3.4f);
                    Circle(32, 40, 3, 3f, 16);
                    Line(P(32, 43), P(32, 49), 3f);
                    break;

                case MenuGlyphKind.Audio:
                    Poly(new float[,] { { 12, 35 }, { 13, 25 }, { 18, 17 }, { 25, 12 }, { 32, 10 }, { 39, 12 }, { 46, 17 }, { 51, 25 }, { 52, 35 } }, false, 4f);
                    Poly(new float[,] { { 12, 34 }, { 20, 34 }, { 20, 49 }, { 12, 49 } }, true, 3.5f);
                    Poly(new float[,] { { 44, 34 }, { 52, 34 }, { 52, 49 }, { 44, 49 } }, true, 3.5f);
                    Line(P(44, 47), P(38, 55), 3f);
                    Line(P(38, 55), P(28, 55), 3f);
                    break;

                case MenuGlyphKind.Display:
                    Poly(new float[,] { { 7, 12 }, { 57, 12 }, { 57, 47 }, { 7, 47 } }, true, 3.5f);
                    Line(P(32, 47), P(32, 56), 3.2f);
                    Line(P(20, 57), P(44, 57), 3.2f);
                    Line(P(17, 21), P(47, 21), 2.4f);
                    break;

                case MenuGlyphKind.Controls:
                    Poly(new float[,] { { 9, 23 }, { 20, 18 }, { 27, 21 }, { 37, 21 }, { 44, 18 }, { 55, 23 }, { 59, 43 }, { 54, 51 }, { 45, 50 }, { 38, 42 }, { 26, 42 }, { 19, 50 }, { 10, 51 }, { 5, 43 } }, true, 3.2f);
                    Line(P(16, 29), P(16, 41), 3.1f);
                    Line(P(10, 35), P(22, 35), 3.1f);
                    Circle(44, 31, 2.5f, 3f, 16);
                    Circle(51, 39, 2.5f, 3f, 16);
                    break;

                case MenuGlyphKind.Accessibility:
                    Circle(32, 13, 6, 3.5f, 20);
                    Line(P(32, 20), P(32, 42), 4f);
                    Line(P(13, 27), P(51, 27), 4f);
                    Line(P(32, 41), P(17, 58), 4f);
                    Line(P(32, 41), P(47, 58), 4f);
                    break;

                case MenuGlyphKind.Gameplay:
                    Poly(new float[,] { { 32, 6 }, { 52, 16 }, { 49, 39 }, { 32, 57 }, { 15, 39 }, { 12, 16 } }, true, 3.4f);
                    Circle(32, 30, 8, 3f, 20);
                    Line(P(32, 2), P(32, 13), 2.8f);
                    break;

                case MenuGlyphKind.Interface:
                    Poly(new float[,] { { 8, 10 }, { 56, 10 }, { 56, 54 }, { 8, 54 } }, true, 3.4f);
                    Line(P(8, 21), P(56, 21), 3f);
                    Circle(15, 15.5f, 1.4f, 2.8f, 12);
                    Circle(21, 15.5f, 1.4f, 2.8f, 12);
                    Line(P(18, 31), P(46, 31), 3f);
                    Line(P(18, 39), P(40, 39), 3f);
                    Line(P(18, 47), P(34, 47), 3f);
                    break;

                case MenuGlyphKind.Reset:
                    Poly(new float[,] { { 49, 24 }, { 49, 12 }, { 37, 12 } }, false, 4f);
                    Poly(new float[,] { { 49, 17 }, { 55, 28 }, { 54, 39 }, { 47, 49 }, { 36, 55 }, { 24, 54 }, { 14, 47 }, { 9, 36 }, { 11, 24 }, { 18, 15 }, { 28, 10 } }, false, 3.4f);
                    break;

                case MenuGlyphKind.Campaign:
                    Poly(new float[,] { { 8, 15 }, { 24, 9 }, { 40, 15 }, { 56, 9 }, { 56, 49 }, { 40, 55 }, { 24, 49 }, { 8, 55 } }, true, 3.1f);
                    Line(P(24, 9), P(24, 49), 2.8f);
                    Line(P(40, 15), P(40, 55), 2.8f);
                    Poly(new float[,] { { 14, 37 }, { 23, 30 }, { 31, 34 }, { 43, 23 }, { 49, 26 } }, false, 3f);
                    Circle(49, 26, 3, 2.5f, 16);
                    break;

                case MenuGlyphKind.Personnel:
                    Circle(32, 19, 9, 3.2f, 24);
                    Poly(new float[,] { { 13, 55 }, { 15, 46 }, { 21, 39 }, { 27, 36 }, { 37, 36 }, { 43, 39 }, { 49, 46 }, { 51, 55 } }, false, 3.5f);
                    Line(P(23, 43), P(41, 43), 2.8f);
                    break;

                case MenuGlyphKind.Archive:
                    Poly(new float[,] { { 8, 17 }, { 56, 17 }, { 53, 53 }, { 11, 53 } }, true, 3.2f);
                    Line(P(8, 24), P(56, 24), 3f);
                    Poly(new float[,] { { 16, 36 }, { 21, 36 }, { 25, 28 }, { 30, 45 }, { 35, 33 }, { 40, 40 }, { 47, 40 } }, false, 3.1f);
                    break;

                case MenuGlyphKind.Evidence:
                    Circle(27, 27, 15, 3.2f, 28);
                    Line(P(38, 38), P(55, 55), 4f);
                    Circle(27, 27, 5, 2.4f, 18);
                    Line(P(27, 7), P(27, 12), 2.4f);
                    break;

                case MenuGlyphKind.Compass:
                    Circle(32, 32, 25, 3f, 32);
                    Poly(new float[,] { { 32, 8 }, { 24, 39 }, { 32, 33 }, { 40, 39 } }, true, 3.1f);
                    Circle(32, 32, 4, 2.5f, 18);
                    Line(P(32, 3), P(32, 8), 2.5f);
                    break;

                case MenuGlyphKind.Radio:
                    Poly(new float[,] { { 13, 17 }, { 51, 17 }, { 51, 56 }, { 13, 56 } }, true, 3.2f);
                    Line(P(20, 17), P(29, 6), 3f);
                    Circle(23, 30, 5, 2.8f, 20);
                    Line(P(34, 27), P(45, 27), 2.6f);
                    Line(P(34, 35), P(45, 35), 2.6f);
                    Line(P(34, 43), P(45, 43), 2.6f);
                    break;

                case MenuGlyphKind.Medical:
                    Poly(new float[,] { { 32, 6 }, { 53, 16 }, { 49, 39 }, { 32, 57 }, { 15, 39 }, { 11, 16 } }, true, 3.3f);
                    Line(P(32, 19), P(32, 43), 4.5f);
                    Line(P(20, 31), P(44, 31), 4.5f);
                    break;

                case MenuGlyphKind.Ammo:
                    Poly(new float[,] { { 18, 8 }, { 46, 8 }, { 49, 55 }, { 15, 55 } }, true, 3.2f);
                    Line(P(18, 17), P(46, 17), 2.5f);
                    Line(P(21, 26), P(43, 26), 2.5f);
                    Line(P(20, 35), P(44, 35), 2.5f);
                    Line(P(19, 44), P(45, 44), 2.5f);
                    break;

                case MenuGlyphKind.Objective:
                    Line(P(17, 7), P(17, 57), 3.2f);
                    Poly(new float[,] { { 19, 10 }, { 49, 16 }, { 39, 29 }, { 49, 39 }, { 19, 33 } }, true, 3.2f);
                    Circle(17, 58, 2.5f, 2.4f, 14);
                    break;

                case MenuGlyphKind.Interact:
                    Poly(new float[,] { { 17, 52 }, { 14, 42 }, { 16, 35 }, { 21, 34 }, { 25, 43 }, { 25, 20 }, { 28, 15 }, { 32, 19 }, { 32, 35 }, { 35, 20 }, { 39, 18 }, { 42, 23 }, { 40, 37 }, { 45, 28 }, { 49, 29 }, { 50, 35 }, { 45, 48 }, { 37, 55 }, { 25, 56 } }, false, 3.1f);
                    break;

                case MenuGlyphKind.Confirm:
                    Poly(new float[,] { { 10, 34 }, { 25, 49 }, { 54, 15 } }, false, 5f);
                    break;

                case MenuGlyphKind.Warning:
                    Poly(new float[,] { { 32, 7 }, { 58, 54 }, { 6, 54 } }, true, 3.5f);
                    Line(P(32, 22), P(32, 38), 4f);
                    Circle(32, 46, 2, 3f, 14);
                    break;

                case MenuGlyphKind.Save:
                    Poly(new float[,] { { 10, 8 }, { 47, 8 }, { 55, 16 }, { 55, 56 }, { 9, 56 } }, true, 3.2f);
                    Poly(new float[,] { { 19, 8 }, { 19, 25 }, { 43, 25 }, { 43, 8 } }, true, 2.8f);
                    Poly(new float[,] { { 18, 36 }, { 46, 36 }, { 46, 52 }, { 18, 52 } }, true, 2.8f);
                    break;

                case MenuGlyphKind.Resume:
                    Poly(new float[,] { { 19, 10 }, { 52, 32 }, { 19, 54 } }, true, 4f);
                    break;

                case MenuGlyphKind.Back:
                    Line(P(53, 32), P(11, 32), 3.8f);
                    Line(P(11, 32), P(28, 15), 3.8f);
                    Line(P(11, 32), P(28, 49), 3.8f);
                    break;
            }
        }
    }
}