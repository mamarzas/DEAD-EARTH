using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>Allocation-free weapon handling math in SI units.</summary>
    public static class WeaponHandlingMath
    {
        private const float Epsilon = 0.00001f;

        /// <summary>Exact discrete solution of a damped second-order spring for a constant target.</summary>
        public static Vector3 StepSecondOrder(Vector3 current, Vector3 target, ref Vector3 velocity,
            float frequencyHz, float dampingRatio, float deltaTime)
        {
            if (!IsFinite(current) || !IsFinite(target) || !IsFinite(velocity))
            {
                velocity = Vector3.zero;
                return IsFinite(target) ? target : Vector3.zero;
            }
            if (!IsFinite(deltaTime) || deltaTime <= 0f) return current;

            float omega = 2f * Mathf.PI * Mathf.Clamp(IsFinite(frequencyHz) ? frequencyHz : 1f, 0.1f, 30f);
            float zeta = Mathf.Clamp(IsFinite(dampingRatio) ? dampingRatio : 1f, 0.05f, 1f);
            float dt = Mathf.Min(deltaTime, 0.25f);
            Vector3 y = current - target;

            if (Mathf.Abs(zeta - 1f) <= 0.0001f)
            {
                float decay = Mathf.Exp(-omega * dt);
                Vector3 c = velocity + y * omega;
                Vector3 nextY = (y + c * dt) * decay;
                velocity = (velocity - c * (omega * dt)) * decay;
                return target + nextY;
            }

            float wd = omega * Mathf.Sqrt(1f - zeta * zeta);
            float angle = wd * dt;
            float cosine = Mathf.Cos(angle);
            float sine = Mathf.Sin(angle);
            float decayFactor = Mathf.Exp(-zeta * omega * dt);
            Vector3 c2 = (velocity + y * (zeta * omega)) / Mathf.Max(Epsilon, wd);
            Vector3 oscillation = y * cosine + c2 * sine;
            Vector3 nextDisplacement = oscillation * decayFactor;
            velocity = decayFactor *
                (-zeta * omega * oscillation - y * (wd * sine) + c2 * (wd * cosine));
            return target + nextDisplacement;
        }

        public static Vector3 ClampTwoBoneTarget(Vector3 root, Vector3 requestedTarget,
            float upperLength, float lowerLength, float margin, out bool wasClamped)
        {
            upperLength = Mathf.Max(Epsilon, IsFinite(upperLength) ? upperLength : 0f);
            lowerLength = Mathf.Max(Epsilon, IsFinite(lowerLength) ? lowerLength : 0f);
            margin = Mathf.Max(0f, IsFinite(margin) ? margin : 0f);

            Vector3 delta = requestedTarget - root;
            float distance = delta.magnitude;
            if (distance <= Epsilon)
            {
                wasClamped = true;
                return root + Vector3.forward *
                    Mathf.Max(Epsilon, Mathf.Abs(upperLength - lowerLength) + margin);
            }

            float minimum = Mathf.Max(Epsilon, Mathf.Abs(upperLength - lowerLength) + margin);
            float maximum = Mathf.Max(minimum, upperLength + lowerLength - margin);
            float clampedDistance = Mathf.Clamp(distance, minimum, maximum);
            wasClamped = Mathf.Abs(clampedDistance - distance) > 0.0001f;
            return root + delta * (clampedDistance / distance);
        }

        public static float QuantizeCentisecond(float seconds)
        {
            return IsFinite(seconds)
                ? Mathf.Floor(Mathf.Max(0f, seconds) * 100f + 0.50001f) * 0.01f
                : 0f;
        }

        public static float SmoothStep01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        public static bool IsValidLimbChain(Transform root, Transform mid, Transform tip)
        {
            return root && mid && tip && mid.IsChildOf(root) && tip.IsChildOf(mid) &&
                root != mid && mid != tip &&
                Vector3.Distance(root.position, mid.position) > Epsilon &&
                Vector3.Distance(mid.position, tip.position) > Epsilon;
        }
    }
}