using System;
using UnityEngine;
using UnityEngine.UI;
using DeadEarth.App;
using DeadEarth.Characters;
using DeadEarth.UI;
using DeadEarth.World;

namespace DeadEarth.Story
{
    /// <summary>
    /// Stateless renderer for the field journal. Campaign progression and evidence
    /// ownership stay in CampaignDirector / AdventureSaveSystem; this view only reads
    /// their state and emits UI callbacks.
    /// </summary>
    internal static class QuietLandingJournalView
    {
        public static void Render(
            FieldUI ui,
            CampaignDirector director,
            LandingData level,
            FieldActor player,
            AdventureSaveSystem save,
            EchoTraceDefinition coastal,
            EchoTraceDefinition perimeter,
            Action back,
            Action<EchoTraceDefinition, Text> replayTrace)
        {
            if (ui == null || director == null || director.CurrentMission == null ||
                level == null || level.targets == null || player == null || save == null)
                return;

            ui.Fill(0, 0, ui.Width, ui.Height, FieldUI.Night);
            ui.Label(FieldUI.L("FIELD JOURNAL", "دفتر مأموریت"), 84, 52, 800, 83, 52);

            int objectiveIndex = 0;
            foreach (string objectiveId in director.CurrentMission.objectiveIds)
            {
                LandingData.Task target = Array.Find(level.targets,
                    item => item != null && item.id == objectiveId);
                if (target == null) continue;

                string state = director.IsObjectiveComplete(objectiveId) ? "+   " : "-   ";
                ui.Label(state + FieldUI.L(target.en, target.fa),
                    84, 164 + 56 * objectiveIndex++, 664, 50, 30);
            }

            ui.Label(player.HasKit
                    ? FieldUI.L("Trauma kit: 1", "کیت درمان: ۱")
                    : FieldUI.L("No available kit", "کیت آزاد نیست"),
                849, 153, 334, 54);

            Text note = ui.Label(
                FieldUI.L("Select a field note to inspect its details.",
                    "برای خواندن جزئیات، یکی از یادداشت‌ها را انتخاب کن."),
                84, 443, 700, 130, 25);

            ui.Label(FieldUI.L("RECOVERED FIELD EVIDENCE", "مدارک میدانی بازیابی‌شده"),
                849, 218, 337, 34, 18);

            int evidenceIndex = 0;
            Mission0101EvidenceDefinition[] definitions = Mission0101EvidenceCatalog.All;
            if (definitions != null)
            {
                for (int i = 0; i < definitions.Length; i++)
                {
                    Mission0101EvidenceDefinition definition = definitions[i];
                    if (definition == null || save.Current.campaignEvidenceIds == null ||
                        Array.IndexOf(save.Current.campaignEvidenceIds, definition.Id) < 0)
                        continue;

                    float y = 254 + 37 * evidenceIndex++;
                    ui.Action(FieldUI.L(definition.TitleEn, definition.TitleFa),
                        849, y, 337, 33,
                        () => note.text = FieldUI.Format(FieldUI.L(
                            definition.DetailEn, definition.DetailFa)));
                }
            }

            if (evidenceIndex == 0)
                ui.Label(FieldUI.L("No optional evidence recovered",
                    "هنوز مدرک اختیاری پیدا نشده است"), 849, 254, 337, 42, 17);

            ui.Label(FieldUI.L("ECHO TRACE ARCHIVE", "آرشیو پژواک"),
                849, 422, 337, 30, 18);

            AddReplay(coastal, 455);
            AddReplay(perimeter, 496);
            ui.Action(FieldUI.L("BACK", "بازگشت"),
                84, 588, 303, 72, back, true);

            void AddReplay(EchoTraceDefinition trace, float y)
            {
                if (trace == null || !save.HasDiscoveredTrace(trace.TraceId)) return;
                ui.Action(trace.TraceId, 849, y, 337, 36,
                    () => replayTrace?.Invoke(trace, note));
            }
        }
    }
}
