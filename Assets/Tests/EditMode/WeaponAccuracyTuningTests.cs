using NUnit.Framework;
using DeadEarth.Combat;

namespace DeadEarth.Tests
{
    public sealed class WeaponAccuracyTuningTests
    {
            [Test]
            public void AimStabilityReducesSpreadButHipFireRemainsUnchanged()
            {
                float baseSpread = 3f;
                float preciseAim = WeaponAccuracyTuning.ApplyAimStability(baseSpread, 1f, true);
                float unstableAim = WeaponAccuracyTuning.ApplyAimStability(baseSpread, 0f, true);
                float hipFire = WeaponAccuracyTuning.ApplyAimStability(baseSpread, 1f, false);
    
                Assert.That(preciseAim, Is.EqualTo(2.34f).Within(0.0001f));
                Assert.That(unstableAim, Is.EqualTo(3.36f).Within(0.0001f));
                Assert.That(hipFire, Is.EqualTo(baseSpread).Within(0.0001f));
            }
    
            [Test]
            public void AimSpreadResponseIsMonotonicAndClamped()
            {
                float low = WeaponAccuracyTuning.ApplyAimStability(4f, 0.2f, true);
                float middle = WeaponAccuracyTuning.ApplyAimStability(4f, 0.5f, true);
                float high = WeaponAccuracyTuning.ApplyAimStability(4f, 0.8f, true);
                float below = WeaponAccuracyTuning.ApplyAimStability(4f, -10f, true);
                float above = WeaponAccuracyTuning.ApplyAimStability(4f, 10f, true);
    
                Assert.Greater(low, middle);
                Assert.Greater(middle, high);
                Assert.That(below, Is.EqualTo(WeaponAccuracyTuning.ApplyAimStability(4f, 0f, true)).Within(0.0001f));
                Assert.That(above, Is.EqualTo(WeaponAccuracyTuning.ApplyAimStability(4f, 1f, true)).Within(0.0001f));
            }
    
            [Test]
            public void InvalidInputsCannotCreateNonFiniteOrNegativeWeaponSpread()
            {
                Assert.That(WeaponAccuracyTuning.ApplyAimStability(float.NaN, 1f, true), Is.EqualTo(0f));
                Assert.That(WeaponAccuracyTuning.ApplyAimStability(float.PositiveInfinity, 1f, true), Is.EqualTo(0f));
                Assert.That(WeaponAccuracyTuning.ApplyAimStability(-5f, 1f, true), Is.EqualTo(0f));
                float invalidStability = WeaponAccuracyTuning.ApplyAimStability(2f, float.NaN, true);
                Assert.That(invalidStability, Is.EqualTo(2.24f).Within(0.0001f));
                Assert.That(float.IsNaN(invalidStability) || float.IsInfinity(invalidStability), Is.False);
            }
    }
}
