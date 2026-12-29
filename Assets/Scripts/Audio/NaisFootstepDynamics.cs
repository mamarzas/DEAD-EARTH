using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Audio
{
    /// <summary>
    /// Converts the project's bounded physiology state into conservative footstep
    /// mechanics. This is a relative gameplay model, not clinical or calibrated SPL data.
    /// </summary>
    public static class NaisFootstepDynamics
    {
        public static float EffectiveStrideScale(ActorPhysiologySnapshot body)
        {
            float load = Mathf.Clamp01(body.CarriedLoad);
            float fatigue = Mathf.Clamp01(body.MuscleFatigue);
            float legInjury = Mathf.Max(
                Mathf.Clamp01(body.LeftLegInjury),
                Mathf.Clamp01(body.RightLegInjury));
            float instability = 1f - Mathf.Clamp01(body.Balance);

            return Mathf.Clamp(
                1f - 0.12f * load - 0.15f * fatigue -
                0.26f * legInjury - 0.06f * instability,
                0.58f, 1f);
        }

        public static float FoleyEnergyScale(ActorPhysiologySnapshot body)
        {
            float load = Mathf.Clamp01(body.CarriedLoad);
            float fatigue = Mathf.Clamp01(body.MuscleFatigue);
            float legInjury = Mathf.Max(
                Mathf.Clamp01(body.LeftLegInjury),
                Mathf.Clamp01(body.RightLegInjury));
            float instability = 1f - Mathf.Clamp01(body.Balance);

            // Relative effective-mass / drive proxy. Injury and fatigue reduce propulsive
            // drive; load increases effective mass; balance loss adds a mild shuffle transient.
            float energyRatio =
                (1f + 0.28f * load) *
                (1f - 0.18f * fatigue) *
                (1f - 0.06f * legInjury) *
                (1f + 0.12f * instability);
            return Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.25f, energyRatio)), 0.72f, 1.28f);
        }

        public static float HearingRadiusScale(ActorPhysiologySnapshot body)
        {
            // Inverse-square spreading gives detection radius approximately proportional
            // to the square root of source energy for a fixed detection threshold.
            return FoleyEnergyScale(body);
        }
    }
}