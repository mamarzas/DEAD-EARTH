using DeadEarth.Characters;

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void Near(float actual, float expected, string message, float tolerance = 0.0001f)
{
    Require(MathF.Abs(actual - expected) <= tolerance,
        $"{message}: expected {expected}, got {actual}");
}

Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 2.2f), 1f,
    "Nominal walk cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(1.1f, 2.2f, 0.1f, 2f), 0.5f,
    "Half-speed cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(3.3f, 2.2f, 0.1f, 2f), 1.5f,
    "One-and-a-half-speed cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(0f, 2.2f),
    CharacterAnimationTuning.MinimumPlaybackRate, "Minimum cadence clamp");
Near(CharacterAnimationTuning.CalculatePlaybackRate(100f, 2.2f),
    CharacterAnimationTuning.MaximumPlaybackRate, "Maximum cadence clamp");
Near(CharacterAnimationTuning.CalculatePlaybackRate(float.NaN, 2.2f), 1f,
    "NaN neutral fallback");
Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, float.PositiveInfinity), 1f,
    "Infinity neutral fallback");
Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 0f), 1f,
    "Zero reference neutral fallback");

Require(CharacterAnimationTuning.IsLocomotionState("Walk"), "Walk state detection");
Require(CharacterAnimationTuning.IsLocomotionState("Run"), "Run state detection");
Require(CharacterAnimationTuning.IsLocomotionState("Stalk"), "Stalk state detection");
Require(!CharacterAnimationTuning.IsLocomotionState("Aim"), "Aim is not locomotion");
Require(!CharacterAnimationTuning.IsLocomotionState("Reload"), "Reload is not locomotion");

Near(CharacterAnimationTuning.ReferenceSpeedForState("Walk"), 2.2f,
    "Walk reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Run"), 3.8f,
    "Run reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Sprint"), 5.0f,
    "Sprint reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Stalk"), 1.35f,
    "Crouched reference speed");

Console.WriteLine("Ajax animation tuning: 17 deterministic contracts passed.");
