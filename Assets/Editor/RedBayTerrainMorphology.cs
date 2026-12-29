#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    [Serializable]
    internal sealed class RedBayTerrainMorphologyProfile
    {
        public int schema_version;
        public Acceptance acceptance;
        public RouteProfiles route_profiles;
        public RouteCenterlines route_centerlines;
        public Landforms landforms;

        [Serializable] public sealed class Acceptance
        {
            public float max_route_grade_ratio;
            public float max_main_route_profile_error_m;
            public float max_objective_gully_cut_m;
        }

        [Serializable] public sealed class RouteProfiles
        {
            public RoutePoint[] main_mission;
            public RoutePoint[] north_ridge;
            public RoutePoint[] west_cove;
            public RoutePoint[] western_flank;
            public RoutePoint[] eastern_flank;
        }

        [Serializable] public sealed class RoutePoint
        {
            public float z_m;
            public float height_m;
        }

        [Serializable] public sealed class RouteCenterlines
        {
            public RoutePointXZ[] main_mission;
            public RoutePointXZ[] north_ridge;
            public RoutePointXZ[] west_cove;
            public RoutePointXZ[] west_cove_return;
            public RoutePointXZ[] western_flank;
            public RoutePointXZ[] eastern_flank;
        }

        [Serializable] public sealed class RoutePointXZ
        {
            public float x_m;
            public float z_m;
        }

        [Serializable] public sealed class Landforms
        {
            public Hill[] hills;
            public Ridge[] ridges;
            public Gully[] gullies;
        }

        [Serializable] public class Envelope
        {
            public float z_start_m;
            public float z_full_start_m;
            public float z_full_end_m;
            public float z_end_m;
        }

        [Serializable] public sealed class Hill : Envelope
        {
            public string id;
            public float x_center_m;
            public float z_center_m;
            public float sigma_x_m;
            public float sigma_z_m;
            public float amplitude_m;
        }

        [Serializable] public sealed class Ridge : Envelope
        {
            public string id;
            public float x_intercept_m;
            public float z_reference_m;
            public float x_slope_per_m;
            public float sine_amplitude_m;
            public float sine_frequency_per_m;
            public float phase_rad;
            public float core_amplitude_m;
            public float core_sigma_m;
            public float shoulder_amplitude_m;
            public float shoulder_sigma_m;
        }

        [Serializable] public sealed class Gully : Envelope
        {
            public string id;
            public float x_intercept_m;
            public float z_reference_m;
            public float x_slope_per_m;
            public float sine_amplitude_m;
            public float sine_frequency_per_m;
            public float width_m;
            public float depth_m;
        }
    }

    /// <summary>
    /// Deterministic, data-driven macro landforms and vertical route profiles for Red Bay.
    /// The JSON profile is the single source of truth shared with the Python reference tests.
    /// All heights are TerrainData-local metres, before TerrainY is applied.
    /// </summary>
    internal static class RedBayTerrainMorphology
    {
        const string ProfileRelativePath = "Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json";
        static RedBayTerrainMorphologyProfile profile;

        internal static float MaxAllowedRouteGradeRatio
        {
            get { EnsureInitialized(); return profile.acceptance.max_route_grade_ratio; }
        }

        internal static float MaxMainRouteProfileErrorMeters
        {
            get { EnsureInitialized(); return profile.acceptance.max_main_route_profile_error_m; }
        }

        internal static float MaxObjectiveGullyCutMeters
        {
            get { EnsureInitialized(); return profile.acceptance.max_objective_gully_cut_m; }
        }

        internal static void ReloadAndValidate()
        {
            profile = null;
            LoadAndValidate();
        }

        internal static void EnsureInitialized()
        {
            if (profile == null) LoadAndValidate();
        }

        static void LoadAndValidate()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string sourcePath = Path.Combine(projectRoot, ProfileRelativePath);
            if (!File.Exists(sourcePath))
                throw new FileNotFoundException("Required Red Bay terrain morphology profile is missing.", sourcePath);

            profile = JsonUtility.FromJson<RedBayTerrainMorphologyProfile>(File.ReadAllText(sourcePath));
            ValidateProfile(profile, sourcePath);
        }

        static void ValidateProfile(RedBayTerrainMorphologyProfile value, string sourcePath)
        {
            if (value == null || value.schema_version != 1)
                throw new InvalidDataException("Unsupported or empty Red Bay terrain morphology profile: " + sourcePath);
            if (value.acceptance == null || value.acceptance.max_route_grade_ratio <= 0f ||
                value.acceptance.max_route_grade_ratio > .20f ||
                value.acceptance.max_main_route_profile_error_m <= 0f ||
                value.acceptance.max_objective_gully_cut_m < 0f)
                throw new InvalidDataException("Invalid Red Bay terrain morphology acceptance limits: " + sourcePath);
            if (value.route_profiles == null)
                throw new InvalidDataException("Red Bay route profiles are missing: " + sourcePath);

            ValidateRoute(value.route_profiles.main_mission, "main_mission", sourcePath);
            ValidateRoute(value.route_profiles.north_ridge, "north_ridge", sourcePath);
            ValidateRoute(value.route_profiles.west_cove, "west_cove", sourcePath);
            ValidateRoute(value.route_profiles.western_flank, "western_flank", sourcePath);
            ValidateRoute(value.route_profiles.eastern_flank, "eastern_flank", sourcePath);

            if (value.route_centerlines == null)
                throw new InvalidDataException("Red Bay route centerlines are missing: " + sourcePath);
            ValidateCenterline(value.route_centerlines.main_mission, "main_mission", sourcePath);
            ValidateCenterline(value.route_centerlines.north_ridge, "north_ridge", sourcePath);
            ValidateCenterline(value.route_centerlines.west_cove, "west_cove", sourcePath);
            ValidateCenterline(value.route_centerlines.west_cove_return, "west_cove_return", sourcePath);
            ValidateCenterline(value.route_centerlines.western_flank, "western_flank", sourcePath);
            ValidateCenterline(value.route_centerlines.eastern_flank, "eastern_flank", sourcePath);

            if (value.landforms == null || value.landforms.hills == null ||
                value.landforms.ridges == null || value.landforms.gullies == null)
                throw new InvalidDataException("Red Bay landform arrays are missing: " + sourcePath);

            foreach (var hill in value.landforms.hills)
            {
                ValidateEnvelope(hill, hill == null ? "null hill" : hill.id, sourcePath);
                if (!Finite(hill.x_center_m) || !Finite(hill.z_center_m) ||
                    !Finite(hill.sigma_x_m) || !Finite(hill.sigma_z_m) ||
                    !Finite(hill.amplitude_m) || hill.sigma_x_m <= 0f ||
                    hill.sigma_z_m <= 0f || hill.amplitude_m < 0f)
                    throw new InvalidDataException("Invalid hill dimensions or coefficients: " + hill.id);
            }
            foreach (var ridge in value.landforms.ridges)
            {
                ValidateEnvelope(ridge, ridge == null ? "null ridge" : ridge.id, sourcePath);
                if (!Finite(ridge.x_intercept_m) || !Finite(ridge.z_reference_m) ||
                    !Finite(ridge.x_slope_per_m) || !Finite(ridge.sine_amplitude_m) ||
                    !Finite(ridge.sine_frequency_per_m) || !Finite(ridge.phase_rad) ||
                    !Finite(ridge.core_amplitude_m) || !Finite(ridge.core_sigma_m) ||
                    !Finite(ridge.shoulder_amplitude_m) || !Finite(ridge.shoulder_sigma_m) ||
                    ridge.core_sigma_m <= 0f || ridge.shoulder_sigma_m <= 0f ||
                    ridge.core_amplitude_m < 0f || ridge.shoulder_amplitude_m < 0f)
                    throw new InvalidDataException("Invalid ridge dimensions or coefficients: " + ridge.id);
            }
            foreach (var gully in value.landforms.gullies)
            {
                ValidateEnvelope(gully, gully == null ? "null gully" : gully.id, sourcePath);
                if (!Finite(gully.x_intercept_m) || !Finite(gully.z_reference_m) ||
                    !Finite(gully.x_slope_per_m) || !Finite(gully.sine_amplitude_m) ||
                    !Finite(gully.sine_frequency_per_m) || !Finite(gully.width_m) ||
                    !Finite(gully.depth_m) || gully.width_m <= 0f || gully.depth_m < 0f)
                    throw new InvalidDataException("Invalid gully dimensions or coefficients: " + gully.id);
            }
        }

        static void ValidateRoute(RedBayTerrainMorphologyProfile.RoutePoint[] points,
            string routeName, string sourcePath)
        {
            if (points == null || points.Length < 2)
                throw new InvalidDataException("Route profile needs at least two points: " + routeName);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null || !Finite(points[i].z_m) || !Finite(points[i].height_m) ||
                    (i > 0 && points[i].z_m <= points[i - 1].z_m))
                    throw new InvalidDataException("Route profile has null, invalid or non-increasing points: " + routeName);
            }
        }

        static void ValidateCenterline(RedBayTerrainMorphologyProfile.RoutePointXZ[] points,
            string routeName, string sourcePath)
        {
            if (points == null || points.Length < 2)
                throw new InvalidDataException("Route centerline needs at least two points: " + routeName);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null || !Finite(points[i].x_m) || !Finite(points[i].z_m))
                    throw new InvalidDataException("Route centerline has null or non-finite coordinates: " + routeName);
                if (i > 0)
                {
                    float dx = points[i].x_m - points[i - 1].x_m;
                    float dz = points[i].z_m - points[i - 1].z_m;
                    if (dx * dx + dz * dz < .0001f)
                        throw new InvalidDataException("Route centerline contains a zero-length segment: " + routeName);
                }
            }
        }

        internal static Vector2[] GetMainMissionCenterline()
        {
            EnsureInitialized();
            return ToVector2(profile.route_centerlines.main_mission);
        }

        internal static Vector2[] GetRouteCenterline(string routeName)
        {
            EnsureInitialized();
            switch (routeName)
            {
                case "main_mission": return ToVector2(profile.route_centerlines.main_mission);
                case "north_ridge": return ToVector2(profile.route_centerlines.north_ridge);
                case "west_cove": return ToVector2(profile.route_centerlines.west_cove);
                case "west_cove_return": return ToVector2(profile.route_centerlines.west_cove_return);
                case "western_flank": return ToVector2(profile.route_centerlines.western_flank);
                case "eastern_flank": return ToVector2(profile.route_centerlines.eastern_flank);
                default: throw new ArgumentOutOfRangeException(nameof(routeName), routeName, "Unknown Red Bay route centerline.");
            }
        }

        static Vector2[] ToVector2(RedBayTerrainMorphologyProfile.RoutePointXZ[] points)
        {
            var result = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
                result[i] = new Vector2(points[i].x_m, points[i].z_m);
            return result;
        }

        static void ValidateEnvelope(RedBayTerrainMorphologyProfile.Envelope envelope,
            string name, string sourcePath)
        {
            if (envelope == null || !Finite(envelope.z_start_m) ||
                !Finite(envelope.z_full_start_m) || !Finite(envelope.z_full_end_m) ||
                !Finite(envelope.z_end_m) || envelope.z_start_m >= envelope.z_full_start_m ||
                envelope.z_full_start_m > envelope.z_full_end_m ||
                envelope.z_full_end_m >= envelope.z_end_m)
                throw new InvalidDataException("Invalid vertical envelope: " + name + " in " + sourcePath);
        }

        static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        internal static float SampleMainMissionGrade(float zMeters)
        {
            EnsureInitialized();
            return SampleProfile(profile.route_profiles.main_mission, zMeters);
        }

        internal static float SampleNorthRidgeGrade(float zMeters)
        {
            EnsureInitialized();
            return SampleProfile(profile.route_profiles.north_ridge, zMeters);
        }

        internal static float SampleWestCoveGrade(float zMeters)
        {
            EnsureInitialized();
            return SampleProfile(profile.route_profiles.west_cove, zMeters);
        }

        internal static float SampleWesternFlankGrade(float zMeters)
        {
            EnsureInitialized();
            return SampleProfile(profile.route_profiles.western_flank, zMeters);
        }

        internal static float SampleEasternFlankGrade(float zMeters)
        {
            EnsureInitialized();
            return SampleProfile(profile.route_profiles.eastern_flank, zMeters);
        }

        internal static float EvaluateLandformRelief(float xMeters, float zMeters)
        {
            EnsureInitialized();
            float relief = 0f;
            foreach (var hill in profile.landforms.hills)
                relief += EvaluateHill(hill, xMeters, zMeters);
            foreach (var ridge in profile.landforms.ridges)
                relief += EvaluateRidge(ridge, xMeters, zMeters);
            foreach (var gully in profile.landforms.gullies)
                relief -= EvaluateGully(gully, xMeters, zMeters);
            return relief;
        }

        internal static float EvaluateGullyCut(float xMeters, float zMeters)
        {
            EnsureInitialized();
            float cut = 0f;
            foreach (var gully in profile.landforms.gullies)
                cut += EvaluateGully(gully, xMeters, zMeters);
            return cut;
        }

        static float SampleProfile(RedBayTerrainMorphologyProfile.RoutePoint[] points, float zMeters)
        {
            if (zMeters <= points[0].z_m) return points[0].height_m;
            int last = points.Length - 1;
            if (zMeters >= points[last].z_m) return points[last].height_m;

            int lo = 0, hi = last;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (zMeters < points[mid].z_m) hi = mid;
                else lo = mid;
            }

            var a = points[lo];
            var b = points[hi];
            float dx = b.z_m - a.z_m;
            float t = Mathf.Clamp01((zMeters - a.z_m) / dx);
            float t2 = t * t;
            float t3 = t2 * t;
            float m0 = Tangent(points, lo);
            float m1 = Tangent(points, hi);
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = t3 - 2f * t2 + t;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = t3 - t2;
            return h00 * a.height_m + h10 * dx * m0 +
                   h01 * b.height_m + h11 * dx * m1;
        }

        static float Tangent(RedBayTerrainMorphologyProfile.RoutePoint[] points, int index)
        {
            int last = points.Length - 1;
            if (index == 0)
                return Secant(points[0], points[1]);
            if (index == last)
                return Secant(points[last - 1], points[last]);

            var previous = points[index - 1];
            var current = points[index];
            var next = points[index + 1];
            float d0 = Secant(previous, current);
            float d1 = Secant(current, next);
            if (d0 * d1 <= 0f) return 0f;

            float h0 = current.z_m - previous.z_m;
            float h1 = next.z_m - current.z_m;
            float w0 = 2f * h1 + h0;
            float w1 = h1 + 2f * h0;
            return (w0 + w1) / (w0 / d0 + w1 / d1);
        }

        static float Secant(RedBayTerrainMorphologyProfile.RoutePoint a,
            RedBayTerrainMorphologyProfile.RoutePoint b)
        {
            return (b.height_m - a.height_m) / (b.z_m - a.z_m);
        }

        static float EvaluateHill(RedBayTerrainMorphologyProfile.Hill hill,
            float xMeters, float zMeters)
        {
            float envelope = Envelope(hill, zMeters);
            float dx = (xMeters - hill.x_center_m) / hill.sigma_x_m;
            float dz = (zMeters - hill.z_center_m) / hill.sigma_z_m;
            return hill.amplitude_m * Mathf.Exp(-.5f * (dx * dx + dz * dz)) * envelope;
        }

        static float EvaluateRidge(RedBayTerrainMorphologyProfile.Ridge ridge,
            float xMeters, float zMeters)
        {
            float envelope = Envelope(ridge, zMeters);
            float axisX = ridge.x_intercept_m +
                ridge.x_slope_per_m * (zMeters - ridge.z_reference_m) +
                ridge.sine_amplitude_m * Mathf.Sin(zMeters * ridge.sine_frequency_per_m + ridge.phase_rad);
            float distance = xMeters - axisX;
            float core = ridge.core_amplitude_m *
                Mathf.Exp(-.5f * (distance / ridge.core_sigma_m) * (distance / ridge.core_sigma_m));
            float shoulder = ridge.shoulder_amplitude_m *
                Mathf.Exp(-.5f * (distance / ridge.shoulder_sigma_m) * (distance / ridge.shoulder_sigma_m));
            return (core + shoulder) * envelope;
        }

        static float EvaluateGully(RedBayTerrainMorphologyProfile.Gully gully,
            float xMeters, float zMeters)
        {
            float envelope = Envelope(gully, zMeters);
            float angle = zMeters * gully.sine_frequency_per_m;
            float axisX = gully.x_intercept_m +
                gully.x_slope_per_m * (zMeters - gully.z_reference_m) +
                gully.sine_amplitude_m * Mathf.Sin(angle);
            float derivative = gully.x_slope_per_m +
                gully.sine_amplitude_m * gully.sine_frequency_per_m * Mathf.Cos(angle);
            float normalDistance = (xMeters - axisX) / Mathf.Sqrt(1f + derivative * derivative);
            float normalized = normalDistance / gully.width_m;
            return gully.depth_m * Mathf.Exp(-.5f * normalized * normalized) * envelope;
        }

        static float Envelope(RedBayTerrainMorphologyProfile.Envelope value, float zMeters)
        {
            float fadeIn = Smooth01((zMeters - value.z_start_m) /
                (value.z_full_start_m - value.z_start_m));
            float fadeOut = 1f - Smooth01((zMeters - value.z_full_end_m) /
                (value.z_end_m - value.z_full_end_m));
            return fadeIn * fadeOut;
        }

        static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }
    }
}
#endif
