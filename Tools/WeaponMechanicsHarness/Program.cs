using System;
using System.Collections.Generic;
using DeadEarth.Combat;

internal static class Program
{
    private static readonly string[] WeaponIds =
    {
        "K9", "AR4", "SentinelAR", "ViperSMG", "Breach12", "Longwatch"
    };

    private static readonly int[] SampleRates = { 22050, 44100, 48000, 96000 };

    private static int Main()
    {
        try
        {
            ValidateTimeline();
            ValidateCueReplanning();
            ValidateProceduralAudio();
            Console.WriteLine("PASS: production weapon-mechanics math and deterministic Foley.");
            Console.WriteLine("Timeline: 100,001 full-phase positions for magazine/bolt, 80,000 segment monotonicity samples, 100,001 SmoothStep samples, and DSP cue-replanning boundary cases passed.");
            Console.WriteLine("Audio: 120 weapon/cue/sample-rate combinations; deterministic, finite, bounded PCM passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("FAIL: " + exception.Message);
            return 1;
        }
    }

    private static void ValidateTimeline()
    {
        float previous;
        for (int i = 0; i <= 100000; i++)
        {
            float phase = i / 100000f;
            float magazine = WeaponMechanicsTimelineMath.MagazineOffset(phase);
            float bolt = WeaponMechanicsTimelineMath.BoltOffset(phase);
            RequireFiniteRange(magazine, 0f, 1f, "magazine phase " + phase);
            RequireFiniteRange(bolt, 0f, 1f, "bolt phase " + phase);
        }

        CheckMonotonic(0.13f, 0.25f, true, WeaponMechanicsTimelineMath.MagazineOffset,
            "magazine eject");
        CheckMonotonic(0.58f, 0.70f, false, WeaponMechanicsTimelineMath.MagazineOffset,
            "magazine seating");
        CheckMonotonic(0.78f, 0.855f, true, WeaponMechanicsTimelineMath.BoltOffset,
            "bolt rearward");
        CheckMonotonic(0.88f, 0.95f, false, WeaponMechanicsTimelineMath.BoltOffset,
            "bolt return");

        RequireNear(WeaponMechanicsTimelineMath.MagazineOffset(0f), 0f, "magazine start");
        RequireNear(WeaponMechanicsTimelineMath.MagazineOffset(0.13f), 0f, "magazine release boundary");
        RequireNear(WeaponMechanicsTimelineMath.MagazineOffset(0.25f), 1f, "magazine clear boundary");
        RequireNear(WeaponMechanicsTimelineMath.MagazineOffset(0.58f), 1f, "magazine hold boundary");
        RequireNear(WeaponMechanicsTimelineMath.MagazineOffset(0.70f), 0f, "magazine seated boundary");

        RequireNear(WeaponMechanicsTimelineMath.BoltOffset(0f), 0f, "bolt start");
        RequireNear(WeaponMechanicsTimelineMath.BoltOffset(0.78f), 0f, "bolt rearward start");
        RequireNear(WeaponMechanicsTimelineMath.BoltOffset(0.855f), 1f, "bolt rearward end");
        RequireNear(WeaponMechanicsTimelineMath.BoltOffset(0.88f), 1f, "bolt return start");
        RequireNear(WeaponMechanicsTimelineMath.BoltOffset(0.95f), 0f, "bolt returned");

        previous = 0f;
        for (int i = 0; i <= 100000; i++)
        {
            float value = WeaponMechanicsTimelineMath.SmoothStep01(i / 100000f);
            RequireFiniteRange(value, 0f, 1f, "smoothstep");
            Require(value + 0.000001f >= previous, "smoothstep lost monotonicity");
            previous = value;
        }
    }

    private static void ValidateCueReplanning()
    {
        const double now = 100d;
        const double lead = 0.040d;
        const double tolerance = 0.012d;

        Require(WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.120d, lead, 100.145d, tolerance),
            "A reserved cue with more than one safe lead remaining and >12ms drift must replan.");
        Require(!WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.025d, lead, 100.080d, tolerance),
            "A cue inside the device-safe lead must not be replanned.");
        Require(!WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.120d, lead, 100.131d, tolerance),
            "A cue with <=12ms drift must retain its current reservation.");
        Require(!WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.040d, lead, 100.080d, tolerance),
            "A cue exactly on the safe-lead boundary must not be replanned.");
        Require(WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.040003d, lead, 100.080d, tolerance),
            "A cue beyond the 1us comparison guard and full safe lead must replan.");
        Require(!WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.120d, lead, 100.132d, tolerance),
            "A marker shift exactly at 12ms must not replan despite floating-point representation.");
        Require(WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                now, 100.120d, lead, 100.132002d, tolerance),
            "A marker shift beyond the 12ms threshold plus numeric guard must replan.");
        Require(!WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                double.NaN, 100.120d, lead, 100.145d, tolerance),
            "Non-finite DSP input must never authorize a reschedule.");
    }

    private static void CheckMonotonic(
        float start,
        float end,
        bool increasing,
        Func<float, float> evaluate,
        string label)
    {
        float previous = evaluate(start);
        const int steps = 20000;
        for (int i = 1; i <= steps; i++)
        {
            float phase = start + (end - start) * i / steps;
            float current = evaluate(phase);
            RequireFiniteRange(current, 0f, 1f, label);
            bool monotonic = increasing
                ? current + 0.000001f >= previous
                : current <= previous + 0.000001f;
            Require(monotonic, label + " is not monotonic at phase " + phase);
            previous = current;
        }
    }

    private static void ValidateProceduralAudio()
    {
        foreach (int requestedRate in SampleRates)
        {
            HashSet<uint> identityHashes = new HashSet<uint>();
            foreach (string weaponId in WeaponIds)
            {
                foreach (WeaponMechanicCue cue in Enum.GetValues<WeaponMechanicCue>())
                {
                    float[] first = WeaponMechanicFoleySynthesizer.Generate(
                        weaponId, cue, requestedRate,
                        out int actualRate, out float duration);
                    float[] second = WeaponMechanicFoleySynthesizer.Generate(
                        weaponId, cue, requestedRate,
                        out int secondRate, out float secondDuration);

                    Require(actualRate == requestedRate, weaponId + "/" + cue + " sample rate mismatch.");
                    Require(secondRate == actualRate, weaponId + "/" + cue + " regenerated rate mismatch.");
                    RequireNear(secondDuration, duration, weaponId + "/" + cue + " duration stability.");
                    Require(first.Length == second.Length, weaponId + "/" + cue + " sample count instability.");
                    Require(first.Length == (int)Math.Ceiling(duration * actualRate),
                        weaponId + "/" + cue + " sample count/duration mismatch.");

                    float peak = 0f;
                    double sum = 0d;
                    double squareSum = 0d;
                    for (int i = 0; i < first.Length; i++)
                    {
                        float sample = first[i];
                        Require(!float.IsNaN(sample) && !float.IsInfinity(sample),
                            weaponId + "/" + cue + " produced a non-finite sample.");
                        Require(BitConverter.SingleToInt32Bits(sample) ==
                                BitConverter.SingleToInt32Bits(second[i]),
                            weaponId + "/" + cue + " is not deterministic.");

                        peak = Math.Max(peak, Math.Abs(sample));
                        sum += sample;
                        squareSum += sample * sample;
                    }

                    double mean = sum / first.Length;
                    double rms = Math.Sqrt(squareSum / first.Length);
                    Require(Math.Abs(peak - WeaponMechanicFoleySynthesizer.PeakTarget) < 0.0001f,
                        weaponId + "/" + cue + " peak normalization drifted.");
                    Require(Math.Abs(mean) < 0.03d,
                        weaponId + "/" + cue + " DC bias exceeds the bound: " + mean);
                    Require(rms > 0.005d && rms < 0.50d,
                        weaponId + "/" + cue + " RMS outside the safe content envelope: " + rms);

                    uint fingerprint = Fingerprint(first);
                    Require(identityHashes.Add(fingerprint),
                        weaponId + "/" + cue + " collided with another cue identity at " + requestedRate + " Hz.");
                }
            }
        }
    }

    private static uint Fingerprint(float[] samples)
    {
        uint hash = 2166136261u;
        unchecked
        {
            for (int i = 0; i < samples.Length; i++)
            {
                uint bits = (uint)BitConverter.SingleToInt32Bits(samples[i]);
                hash ^= (byte)bits; hash *= 16777619u;
                hash ^= (byte)(bits >> 8); hash *= 16777619u;
                hash ^= (byte)(bits >> 16); hash *= 16777619u;
                hash ^= (byte)(bits >> 24); hash *= 16777619u;
            }
        }
        return hash;
    }

    private static void RequireFiniteRange(float value, float minimum, float maximum, string label)
    {
        Require(!float.IsNaN(value) && !float.IsInfinity(value),
            label + " is non-finite.");
        Require(value >= minimum && value <= maximum,
            label + " outside [" + minimum + "," + maximum + "]: " + value);
    }

    private static void RequireNear(float actual, float expected, string label)
    {
        Require(Math.Abs(actual - expected) < 0.0001f,
            label + " expected " + expected + " but was " + actual);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
