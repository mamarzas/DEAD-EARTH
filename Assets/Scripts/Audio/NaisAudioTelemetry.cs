namespace DeadEarth.Audio
{
    /// <summary>
    /// Allocation-free, main-thread telemetry for DSP scheduling. "Observed start lateness"
    /// is measured at the first Update that sees AudioSource.isPlaying; it is an upper bound
    /// quantized by the render frame, not hardware/sample-accurate output latency.
    /// </summary>
    public static class NaisAudioTelemetry
    {
        public const double StartObservationGraceSeconds = 0.25d;

        public struct Snapshot
        {
            public readonly long Scheduled;
            public readonly long StartObserved;
            public readonly long StartUnobserved;
            public readonly long Cancelled;
            public readonly long PoolRejected;
            public readonly long FootContactQueries;
            public readonly long FootContactAccepted;
            public readonly long FootContactRejected;
            public readonly long FootContactBufferSaturated;
            public readonly long WeaponMechanicCueScheduled;
            public readonly long WeaponMechanicCueReplanned;
            public readonly long WeaponMechanicCueLate;
            public readonly long WeaponMechanicCueScheduleRejected;
            public readonly double AverageWeaponMechanicMarkerOvershootMs;
            public readonly double MaximumWeaponMechanicMarkerOvershootMs;
            public readonly double AverageObservedLatenessMs;
            public readonly double MaximumObservedLatenessMs;
            public readonly double LastObservedLatenessMs;

            public Snapshot(long scheduled, long observed, long unobserved, long cancelled,
                long rejected, long contactQueries, long contactAccepted, long contactRejected,
                long contactBufferSaturated, long mechanicScheduled, long mechanicReplanned,
                long mechanicLate, long mechanicRejected, double averageMarkerOvershootMs,
                double maximumMarkerOvershootMs, double averageMs, double maximumMs, double lastMs)
            {
                Scheduled = scheduled;
                StartObserved = observed;
                StartUnobserved = unobserved;
                Cancelled = cancelled;
                PoolRejected = rejected;
                FootContactQueries = contactQueries;
                FootContactAccepted = contactAccepted;
                FootContactRejected = contactRejected;
                FootContactBufferSaturated = contactBufferSaturated;
                WeaponMechanicCueScheduled = mechanicScheduled;
                WeaponMechanicCueReplanned = mechanicReplanned;
                WeaponMechanicCueLate = mechanicLate;
                WeaponMechanicCueScheduleRejected = mechanicRejected;
                AverageWeaponMechanicMarkerOvershootMs = averageMarkerOvershootMs;
                MaximumWeaponMechanicMarkerOvershootMs = maximumMarkerOvershootMs;
                AverageObservedLatenessMs = averageMs;
                MaximumObservedLatenessMs = maximumMs;
                LastObservedLatenessMs = lastMs;
            }
        }

        private static long scheduled;
        private static long startObserved;
        private static long startUnobserved;
        private static long cancelled;
        private static long poolRejected;
        private static long footContactQueries;
        private static long footContactAccepted;
        private static long footContactRejected;
        private static long footContactBufferSaturated;
        private static long weaponMechanicCueScheduled;
        private static long weaponMechanicCueReplanned;
        private static long weaponMechanicCueLate;
        private static long weaponMechanicCueScheduleRejected;
        private static double weaponMechanicMarkerOvershootTotalMs;
        private static double maximumWeaponMechanicMarkerOvershootMs;
        private static double observedLatenessTotalMs;
        private static double maximumObservedLatenessMs;
        private static double lastObservedLatenessMs;

        public static Snapshot Current => new Snapshot(
            scheduled, startObserved, startUnobserved, cancelled, poolRejected,
            footContactQueries, footContactAccepted, footContactRejected, footContactBufferSaturated,
            weaponMechanicCueScheduled, weaponMechanicCueReplanned, weaponMechanicCueLate,
            weaponMechanicCueScheduleRejected,
            weaponMechanicCueLate > 0 ? weaponMechanicMarkerOvershootTotalMs / weaponMechanicCueLate : 0d,
            maximumWeaponMechanicMarkerOvershootMs,
            startObserved > 0 ? observedLatenessTotalMs / startObserved : 0d,
            maximumObservedLatenessMs,
            lastObservedLatenessMs);

        public static void RecordDspScheduled() => scheduled++;

        public static void RecordDspStartObserved(double latenessSeconds)
        {
            double milliseconds = System.Math.Max(0d, latenessSeconds * 1000d);
            startObserved++;
            observedLatenessTotalMs += milliseconds;
            lastObservedLatenessMs = milliseconds;
            if (milliseconds > maximumObservedLatenessMs)
                maximumObservedLatenessMs = milliseconds;
        }

        public static void RecordDspStartUnobserved() => startUnobserved++;
        public static void RecordDspCancelled() => cancelled++;
        public static void RecordPoolRejected() => poolRejected++;
        public static void RecordFootContactQuery() => footContactQueries++;
        public static void RecordFootContactAccepted() => footContactAccepted++;
        public static void RecordFootContactRejected() => footContactRejected++;
        public static void RecordFootContactBufferSaturated() => footContactBufferSaturated++;
        public static void RecordWeaponMechanicCueScheduled() => weaponMechanicCueScheduled++;
        public static void RecordWeaponMechanicCueReplanned() => weaponMechanicCueReplanned++;
        public static void RecordWeaponMechanicCueScheduleRejected() => weaponMechanicCueScheduleRejected++;

        public static void RecordWeaponMechanicCueLate(double overshootSeconds)
        {
            double milliseconds = System.Math.Max(0d, overshootSeconds * 1000d);
            weaponMechanicCueLate++;
            weaponMechanicMarkerOvershootTotalMs += milliseconds;
            if (milliseconds > maximumWeaponMechanicMarkerOvershootMs)
                maximumWeaponMechanicMarkerOvershootMs = milliseconds;
        }

        public static void Reset()
        {
            scheduled = 0;
            startObserved = 0;
            startUnobserved = 0;
            cancelled = 0;
            poolRejected = 0;
            footContactQueries = 0;
            footContactAccepted = 0;
            footContactRejected = 0;
            footContactBufferSaturated = 0;
            weaponMechanicCueScheduled = 0;
            weaponMechanicCueReplanned = 0;
            weaponMechanicCueLate = 0;
            weaponMechanicCueScheduleRejected = 0;
            weaponMechanicMarkerOvershootTotalMs = 0d;
            maximumWeaponMechanicMarkerOvershootMs = 0d;
            observedLatenessTotalMs = 0d;
            maximumObservedLatenessMs = 0d;
            lastObservedLatenessMs = 0d;
        }
    }
}