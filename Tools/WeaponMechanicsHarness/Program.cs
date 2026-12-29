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
            ValidateCriticalDampedSpring();
            ValidateFireCueDspTiming();
            ValidateProceduralAudio();
            Console.WriteLine("PASS: production weapon-mechanics math and deterministic Foley.");
            Console.WriteLine("Timeline: 100,001 full-phase positions, segment monotonicity, critical-damping spring and DSP-safe fire-cue spacing passed.");
            Console.WriteLine("Audio: 168 weapon/cue/sample-rate combinations; deterministic, finite, bounded PCM passed.");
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

    private static void ValidateCriticalDampedSpring()
    {
        float offset = 0f;
        float velocity = 120f;
        float peak = 0f;
        for (int i = 0; i < 240; i++)
        {
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                offset, velocity, 0f, 1f / 240f, 70f,
                out offset, out velocity);
            RequireFiniteRange(offset, 0f, 1f, "shot-cycle bolt displacement");
            Require(!float.IsNaN(velocity) && !float.IsInfinity(velocity),
                "shot-cycle spring velocity must remain finite");
            peak = Math.Max(peak, offset);
        }
        Require(peak > 0.45f && peak < 0.95f,
            "shot-cycle bolt must visibly travel within the bounded mechanical stroke: " + peak);
        Require(offset < 0.005f && Math.Abs(velocity) < 0.05f,
            "shot-cycle bolt must settle back to the authored rest pose");

        float sway = 0.8f;
        float swayVelocity = -1.4f;
        for (int i = 0; i < 120; i++)
        {
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                sway, swayVelocity, 0.15f, 1f / 120f, 15f,
                out sway, out swayVelocity);
        }
        Require(Math.Abs(sway - 0.15f) < 0.002f && Math.Abs(swayVelocity) < 0.02f,
            "weapon sway spring must settle to a changing local target");

        WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
            0.35f, -0.8f, 0.10f, 0.20f, 16f,
            out float oneStepPosition, out float oneStepVelocity);
        float splitPosition = 0.35f;
        float splitVelocity = -0.8f;
        for (int i = 0; i < 20; i++)
        {
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                splitPosition, splitVelocity, 0.10f, 0.01f, 16f,
                out splitPosition, out splitVelocity);
        }
        Require(Math.Abs(splitPosition - oneStepPosition) < 0.00001f &&
            Math.Abs(splitVelocity - oneStepVelocity) < 0.0001f,
            "Critical-damped spring must be invariant under exact time-step partitioning.");

        WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
            0.8f, 2f, 0.2f, 5f, 16f,
            out float longFramePosition, out float longFrameVelocity);
        Require(Math.Abs(longFramePosition - 0.2f) < 0.0001f &&
            Math.Abs(longFrameVelocity) < 0.0001f,
            "Critical-damped spring must settle safely across a long frame delta.");

        WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
            float.NaN, 0f, 0f, 0.01f, 70f,
            out float invalidOffset, out float invalidVelocity);
        Require(invalidOffset == 0f && invalidVelocity == 0f,
            "non-finite spring input must fail closed");
    }

    private static void ValidateFireCueDspTiming()
    {
        double rear = WeaponMechanicsTimelineMath.FireCueDspTime(
            100d, 100d, 0.050d, 0.006d);
        double returning = WeaponMechanicsTimelineMath.FireCueDspTime(
            100d, 100d, 0.050d, 0.038d);
        Require(Math.Abs(rear - 100.056d) < 0.0000001d,
            "Rear bolt cue must follow the 50 ms safe DSP base by 6 ms.");
        Require(Math.Abs(returning - 100.088d) < 0.0000001d,
            "Return bolt cue must follow the safe DSP base by 38 ms.");
        Require(Math.Abs((returning - rear) - 0.032d) < 0.0000001d,
            "DSP buffer lead must preserve the 32 ms mechanical cue separation.");

        double futureSource = WeaponMechanicsTimelineMath.FireCueDspTime(
            100.200d, 100.000d, 0.050d, 0.006d);
        Require(Math.Abs(futureSource - 100.206d) < 0.0000001d,
            "Future source animation marker must remain the cue timing origin.");
        Require(double.IsNaN(WeaponMechanicsTimelineMath.FireCueDspTime(
            double.NaN, 100d, 0.050d, 0.006d)),
            "Non-finite DSP input must be rejected.");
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
