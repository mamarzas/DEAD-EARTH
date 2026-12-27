using System;
using DeadEarth.UI;

namespace DeadEarth.Story
{
    /// <summary>Presentation-only pause page. Runtime flow and save actions remain owned by QuietLanding.</summary>
    internal static class QuietLandingPauseView
    {
        public static void Render(
            FieldUI ui,
            Action resume,
            Action journal,
            Action settings,
            Action restartCheckpoint,
            Action saveAndExit)
        {
            if (ui == null) return;
            ui.Fill(0, 0, ui.Width, ui.Height, FieldUI.Night);
            ui.Label(FieldUI.L("PAUSED", "مکث"), 93, 76, 662, 86, 61);
            ui.Action(FieldUI.L("RESUME", "ادامه"), 93, 183, 441, 66, resume, true);
            ui.Action(FieldUI.L("JOURNAL AND INVENTORY", "دفتر و تجهیزات"),
                93, 264, 441, 66, journal);
            ui.Action(FieldUI.L("SETTINGS", "تنظیمات"), 93, 345, 441, 66, settings);
            ui.Action(FieldUI.L("RESTART CHECKPOINT", "بازگشت به نقطه ذخیره"),
                93, 426, 441, 66, restartCheckpoint);
            ui.Action(FieldUI.L("SAVE AND EXIT", "ذخیره و خروج"),
                93, 507, 441, 66, saveAndExit);
        }
    }
}
