using System;
using UnityEngine;
using DeadEarth.World;

namespace DeadEarth.Story
{
    /// <summary>
    /// Builds deterministic, asset-independent objective markers for missions whose authored
    /// scene content has not been produced yet. These are playable greybox objectives, not final art.
    /// </summary>
    public static class CampaignFallbackMissionFactory
    {
        public static LandingData.Task[] BuildTargets(CampaignMission mission)
        {
            if (mission == null || mission.objectiveIds == null || mission.objectiveIds.Length == 0)
                return Array.Empty<LandingData.Task>();

            var result = new LandingData.Task[mission.objectiveIds.Length];
            for (int i = 0; i < result.Length; i++)
            {
                string id = mission.objectiveIds[i];
                Describe(id, i + 1, out string english, out string persian);
                float t = result.Length <= 1 ? 0.5f : i / (float)(result.Length - 1);
                int lane = (i % 3) - 1;

                result[i] = new LandingData.Task
                {
                    id = id,
                    x = lane * 5.2f,
                    z = Mathf.Lerp(84f, 260f, t),
                    model = ModelForObjective(id),
                    en = english,
                    fa = persian,
                    action = "Interact",
                    command = "تعامل"
                };
            }

            return result;
        }

        public static string ModelForObjective(string objectiveId)
        {
            string key = (objectiveId ?? string.Empty).ToLowerInvariant();
            if (ContainsAny(key, "rescue", "witness", "shadow", "eldraski", "survivor"))
                return "Eldraski";
            if (ContainsAny(key, "disable", "align", "power", "decrypt", "restore",
                "secure", "transmit", "upload", "copy", "open", "cut", "protocol"))
                return "Jammer";
            if (ContainsAny(key, "cache", "records", "evidence", "key", "archive", "convoy"))
                return "Cache";
            if (ContainsAny(key, "signal", "radio", "relay", "command"))
                return "Radio";
            if (ContainsAny(key, "flare", "smoke", "extract", "escape"))
                return "Flare";
            return "Map";
        }

        private static void Describe(string id, int ordinal, out string english, out string persian)
        {
            string key = (id ?? string.Empty).ToLowerInvariant();
            if (ContainsAny(key, "rally", "regroup"))
            {
                english = "Reach the squad rally point";
                persian = "رسیدن به نقطه تجمع گروه";
            }
            else if (ContainsAny(key, "observe", "patrol", "track", "route"))
            {
                english = "Reconnoitre the marked route";
                persian = "شناسایی مسیر مشخص‌شده";
            }
            else if (ContainsAny(key, "rescue", "witness", "shadow", "eldraski", "survivor"))
            {
                english = "Secure the survivor and the witness";
                persian = "ایمن‌سازی بازمانده و شاهد";
            }
            else if (ContainsAny(key, "disable", "restore", "align", "power", "open", "cut"))
            {
                english = "Operate the marked control system";
                persian = "فعال‌سازی سامانه کنترلی مشخص‌شده";
            }
            else if (ContainsAny(key, "decrypt", "records", "archive", "copy", "evidence"))
            {
                english = "Recover and verify the evidence";
                persian = "بازیابی و بررسی مدارک";
            }
            else if (ContainsAny(key, "signal", "radio", "relay", "transmit", "upload"))
            {
                english = "Secure the communications objective";
                persian = "تکمیل هدف ارتباطی";
            }
            else if (ContainsAny(key, "final", "protocol", "resolve", "escape", "extract"))
            {
                english = "Complete the final operation";
                persian = "تکمیل عملیات نهایی";
            }
            else
            {
                english = "Complete field objective " + ordinal;
                persian = "انجام هدف میدانی " + ToPersianDigits(ordinal);
            }
        }

        private static bool ContainsAny(string value, params string[] fragments)
        {
            for (int i = 0; i < fragments.Length; i++)
                if (value.Contains(fragments[i])) return true;
            return false;
        }

        private static string ToPersianDigits(int value)
        {
            return value.ToString().Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');
        }
    }
}
