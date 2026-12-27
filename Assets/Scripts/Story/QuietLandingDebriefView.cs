using System;
using UnityEngine;
using DeadEarth.UI;

namespace DeadEarth.Story
{
    /// <summary>Presentation-only mission debrief card; ending persistence remains in CampaignDirector.</summary>
    internal static class QuietLandingDebriefView
    {
        public static void Render(FieldUI ui, string endingId, bool isPersian, Action returnToMenu)
        {
            if (ui == null) return;
            ui.Cover(Resources.Load<Texture2D>("Art/Egress"));
            ui.Fill(0, 0, ui.Width, ui.Height, FieldUI.Night);
            ui.Label(FieldUI.Format(CampaignStoryScriptLibrary.GetEndingTitle(
                endingId, isPersian)), 83, 108, 1069, 92, 52, true);
            ui.Label(FieldUI.Format(CampaignStoryScriptLibrary.GetEndingEpilogue(
                endingId, isPersian)), 83, 247, 1069, 164, 29);
            ui.Action(FieldUI.L("RETURN TO MENU", "بازگشت به منو"),
                83, 492, 406, 76, returnToMenu, true);
        }
    }
}
