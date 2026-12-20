using UnityEngine;

namespace DeadEarth.Combat
{
    public readonly struct EnemyCampaignTuning
    {
        public readonly float Health, Damage, Speed, Sight, Hearing, Memory;
        public readonly float DetectionBuild, AttackInterval, Spread;

        public EnemyCampaignTuning(float health, float damage, float speed, float sight,
            float hearing, float memory, float detectionBuild, float attackInterval, float spread)
        {
            Health=health; Damage=damage; Speed=speed; Sight=sight; Hearing=hearing; Memory=memory;
            DetectionBuild=detectionBuild; AttackInterval=attackInterval; Spread=spread;
        }
    }

    /// <summary>Deterministic bounded difficulty curve across the 15 authored campaign missions.</summary>
    public static class EnemyCampaignScaling
    {
        private static readonly EnemyCampaignTuning[] Stages =
        {
            new(1.00f,1.00f,1.00f,1.00f,1.00f,1.00f,1.00f,1.00f,1.00f),
            new(1.04f,1.025f,1.015f,1.01f,1.03f,1.04f,0.98f,0.99f,0.99f),
            new(1.08f,1.05f,1.03f,1.02f,1.05f,1.08f,0.96f,0.98f,0.98f),
            new(1.13f,1.075f,1.045f,1.03f,1.08f,1.12f,0.94f,0.96f,0.97f),
            new(1.20f,1.12f,1.07f,1.04f,1.12f,1.17f,0.91f,0.94f,0.95f),
            new(1.24f,1.15f,1.085f,1.05f,1.15f,1.21f,0.89f,0.92f,0.94f),
            new(1.29f,1.18f,1.10f,1.06f,1.18f,1.25f,0.87f,0.90f,0.93f),
            new(1.34f,1.21f,1.115f,1.07f,1.21f,1.29f,0.85f,0.88f,0.92f),
            new(1.40f,1.24f,1.13f,1.08f,1.24f,1.33f,0.83f,0.86f,0.91f),
            new(1.48f,1.28f,1.15f,1.09f,1.27f,1.37f,0.81f,0.84f,0.90f),
            new(1.53f,1.31f,1.17f,1.10f,1.30f,1.41f,0.79f,0.82f,0.89f),
            new(1.58f,1.34f,1.19f,1.11f,1.33f,1.45f,0.77f,0.80f,0.88f),
            new(1.64f,1.37f,1.21f,1.12f,1.36f,1.49f,0.75f,0.78f,0.87f),
            new(1.70f,1.40f,1.23f,1.13f,1.39f,1.53f,0.73f,0.76f,0.86f),
            new(1.76f,1.43f,1.25f,1.14f,1.42f,1.57f,0.71f,0.74f,0.85f)
        };

        public static int StageForMission(string missionId)
        {
            if (string.IsNullOrWhiteSpace(missionId)) return 1;
            string[] parts=missionId.Split('-');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int chapter) ||
                !int.TryParse(parts[1], out int missionInChapter) ||
                chapter < 1 || missionInChapter < 1 || missionInChapter > 3)
                return 1;
            return Mathf.Clamp((chapter-1)*3+missionInChapter,1,Stages.Length);
        }

        public static bool IsBossStage(int stage) => stage > 0 && stage % 5 == 0;

        public static EnemyCampaignTuning ForStage(int stage, bool boss=false)
        {
            int index=Mathf.Clamp(stage,1,Stages.Length)-1;
            EnemyCampaignTuning value=Stages[index];
            if (!boss) return value;
            float ramp=(index/5)*0.06f;
            return new EnemyCampaignTuning(
                value.Health*(2.35f+ramp), value.Damage*(1.32f+ramp*0.35f),
                value.Speed*(1.10f+ramp*0.30f), value.Sight*1.06f, value.Hearing*1.12f,
                value.Memory*1.25f, value.DetectionBuild*0.78f,
                value.AttackInterval*0.86f, value.Spread*0.84f);
        }

        // Compatibility helpers map a chapter to its first authored mission stage.
        public static EnemyCampaignTuning ForChapter(int chapter) =>
            ForStage((Mathf.Clamp(chapter,1,5)-1)*3+1);

        public static EnemyCampaignTuning ForChapter(int chapter, bool boss) =>
            ForStage((Mathf.Clamp(chapter,1,5)-1)*3+1, boss);
    }
}