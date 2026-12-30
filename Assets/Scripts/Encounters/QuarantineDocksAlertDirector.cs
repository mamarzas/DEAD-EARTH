using System;

namespace DeadEarth.Encounters
{
    /// <summary>
    /// Deterministic, allocation-free alert gate for the isolated Quarantine Docks encounter.
    /// The caller commits deployment only after the transactional wave spawn succeeds.
    /// </summary>
    public struct QuarantineDocksAlertDirectorState
    {
        public float HighAlertSince;
        public bool HighAlertReady;
        public bool HighAlertDispatched;

        public bool IsHolding => HighAlertSince >= 0f && !HighAlertReady && !HighAlertDispatched;

        public static QuarantineDocksAlertDirectorState CreateInitial()
        {
            return new QuarantineDocksAlertDirectorState { HighAlertSince = -1f };
        }
    }

    public static class QuarantineDocksAlertDirector
    {
        public static bool Tick(
            ref QuarantineDocksAlertDirectorState state,
            int phase,
            float alertLevel,
            float threshold,
            float holdSeconds,
            float unscaledTime)
        {
            if (state.HighAlertDispatched)
                return false;

            if (phase != 2 || !IsFinite(alertLevel) || alertLevel < 0f || alertLevel > 100f ||
                !IsFinite(threshold) || !IsFinite(holdSeconds) || !IsFinite(unscaledTime) ||
                !IsFinite(state.HighAlertSince) ||
                threshold < 50f || threshold > 95f ||
                holdSeconds < 1f || holdSeconds > 10f || unscaledTime < 0f)
            {
                ResetHold(ref state);
                return false;
            }

            if (alertLevel < threshold)
            {
                ResetHold(ref state);
                return false;
            }

            if (state.HighAlertSince < 0f || unscaledTime < state.HighAlertSince)
            {
                state.HighAlertSince = unscaledTime;
                state.HighAlertReady = false;
                return false;
            }

            if (unscaledTime - state.HighAlertSince < holdSeconds)
                return false;

            state.HighAlertReady = true;
            return true;
        }

        public static void MarkDispatched(ref QuarantineDocksAlertDirectorState state)
        {
            if (!state.HighAlertReady || state.HighAlertDispatched)
                return;

            state.HighAlertDispatched = true;
            state.HighAlertReady = false;
            state.HighAlertSince = -1f;
        }

        private static void ResetHold(ref QuarantineDocksAlertDirectorState state)
        {
            state.HighAlertSince = -1f;
            state.HighAlertReady = false;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
