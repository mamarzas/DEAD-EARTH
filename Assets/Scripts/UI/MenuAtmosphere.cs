using UnityEngine;

namespace DeadEarth.UI
{
    /// <summary>
    /// Quiet visual language for the DEAD-EARTH field console.
    /// Uses a small, bounded set of uGUI quads so it remains cheap on Android.
    /// </summary>
    public static class MenuAtmosphere
    {
        static readonly Color Rail = MenuThemeTokens.WithAlpha(MenuThemeTokens.Signal, .18f);
        static readonly Color Grid = MenuThemeTokens.WithAlpha(MenuThemeTokens.Signal, .035f);
        static readonly Color Ember = MenuThemeTokens.WithAlpha(MenuThemeTokens.RescueOrange, .9f);
        static readonly Color Muted = MenuThemeTokens.WithAlpha(MenuThemeTokens.Bone, .62f);

        public static void Draw(FieldUI ui, string page)
        {
            if (ui == null || ui.Width < 640f || ui.Height < 360f) return;

            float width = ui.Width;
            float height = ui.Height;

            // Sparse coordinate grid: enough to suggest a field map, never a texture wall.
            for (int i = 1; i <= 4; i++)
            {
                float x = 24f + (width - 48f) * i / 5f;
                ui.Fill(x, 30f, 1f, height - 60f, Grid);
            }

            for (int i = 1; i <= 3; i++)
            {
                float y = 30f + (height - 60f) * i / 4f;
                ui.Fill(24f, y, width - 48f, 1f, Grid);
            }

            // Restrained instrument-frame rails and corner registration marks.
            ui.Fill(20f, 18f, width - 40f, 1f, Rail);
            ui.Fill(20f, height - 18f, width - 40f, 1f, Rail);
            ui.Fill(20f, 18f, 1f, height - 36f, Rail);
            ui.Fill(width - 21f, 18f, 1f, height - 36f, Rail);

            float mark = 18f;
            float inset = 20f;
            ui.Fill(inset, inset, mark, 2f, Ember);
            ui.Fill(inset, inset, 2f, mark, Ember);
            ui.Fill(width - inset - mark, inset, mark, 2f, Rail);
            ui.Fill(width - inset - 2f, inset, 2f, mark, Rail);
            ui.Fill(inset, height - inset - 2f, mark, 2f, Rail);
            ui.Fill(inset, height - inset - mark, 2f, mark, Rail);
            ui.Fill(width - inset - mark, height - inset - 2f, mark, 2f, Ember);
            ui.Fill(width - inset - 2f, height - inset - mark, 2f, mark, Ember);

            if (page != "home") return;

            // The three impacts are a narrative signature, not a generic loading animation.
            ui.Label(FieldUI.L("RED BAY  /  QUARANTINE THEATRE", "خلیج سرخ  /  منطقه قرنطینه"),
                54f, height - 40f, 390f, 20f, 12);
            ui.Label(FieldUI.L("ECHO TRACE  /  THREE IMPULSES  /  SOURCE UNKNOWN",
                "رد پژواک  /  سه ضربه  /  منبع نامشخص"),
                width - 470f, height - 40f, 410f, 20f, 12, true);

            float signalX = width - 47f;
            float signalY = height - 41f;
            ui.Fill(signalX, signalY + 5f, 3f, 8f, Muted);
            ui.Fill(signalX + 6f, signalY, 3f, 13f, Ember);
            ui.Fill(signalX + 12f, signalY + 3f, 3f, 10f, Muted);
        }
    }
}