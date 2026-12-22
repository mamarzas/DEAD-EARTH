using UnityEngine;
namespace DeadEarth.Story
{
    public static class CampaignMissionPresentation
    {
        public static void Apply(string missionId, Material surface)
        {
            Color fog=new Color(.30f,.38f,.40f), tint=new Color(.88f,.91f,.89f), ambient=new Color(.34f,.39f,.40f);
            float density=.016f;
            switch(missionId)
            {
                case "01-02": fog=new Color(.24f,.32f,.34f); tint=new Color(.78f,.87f,.80f); ambient=new Color(.29f,.35f,.32f); density=.024f; break;
                case "01-03": fog=new Color(.34f,.43f,.46f); tint=new Color(.80f,.88f,.91f); ambient=new Color(.34f,.40f,.43f); density=.020f; break;
                case "02-01": fog=new Color(.27f,.34f,.34f); tint=new Color(.82f,.89f,.81f); ambient=new Color(.32f,.38f,.34f); density=.021f; break;
                case "02-02": fog=new Color(.39f,.34f,.29f); tint=new Color(.91f,.82f,.73f); ambient=new Color(.39f,.34f,.30f); density=.013f; break;
                case "02-03": fog=new Color(.23f,.30f,.39f); tint=new Color(.79f,.84f,.93f); ambient=new Color(.29f,.33f,.41f); density=.019f; break;
                case "03-01": fog=new Color(.25f,.28f,.29f); tint=new Color(.82f,.83f,.83f); ambient=new Color(.30f,.31f,.32f); density=.018f; break;
                case "03-02": fog=new Color(.38f,.32f,.25f); tint=new Color(.91f,.85f,.74f); ambient=new Color(.38f,.34f,.28f); density=.015f; break;
                case "03-03": fog=new Color(.31f,.39f,.43f); tint=new Color(.83f,.89f,.93f); ambient=new Color(.33f,.39f,.43f); density=.017f; break;
                case "04-01": fog=new Color(.31f,.34f,.37f); tint=new Color(.87f,.88f,.91f); ambient=new Color(.34f,.36f,.40f); density=.016f; break;
                case "04-02": fog=new Color(.27f,.27f,.36f); tint=new Color(.84f,.82f,.91f); ambient=new Color(.31f,.30f,.38f); density=.022f; break;
                case "04-03": fog=new Color(.37f,.30f,.26f); tint=new Color(.90f,.83f,.77f); ambient=new Color(.39f,.33f,.29f); density=.014f; break;
                case "05-01": fog=new Color(.30f,.28f,.29f); tint=new Color(.88f,.82f,.82f); ambient=new Color(.35f,.31f,.32f); density=.018f; break;
                case "05-02": fog=new Color(.28f,.36f,.43f); tint=new Color(.82f,.89f,.94f); ambient=new Color(.32f,.38f,.44f); density=.014f; break;
                case "05-03": fog=new Color(.39f,.39f,.36f); tint=new Color(.93f,.89f,.82f); ambient=new Color(.41f,.39f,.35f); density=.012f; break;
            }
            RenderSettings.fog=true;
            RenderSettings.fogMode=UnityEngine.Rendering.FogMode.ExponentialSquared;
            RenderSettings.fogColor=fog;
            RenderSettings.fogDensity=density;
            RenderSettings.ambientLight=ambient;
            if (surface)
            {
                if (surface.HasProperty("_BaseColor")) surface.SetColor("_BaseColor",tint);
                if (surface.HasProperty("_Color")) surface.SetColor("_Color",tint);
            }
        }
    }
}
