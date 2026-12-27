using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadEarth.World
{
    /// <summary>
    /// Single, camera-following planar reflection for Red Bay's near-field Caspian
    /// surface. The reflection is rendered at reduced resolution and throttled; the
    /// whole 1 km sea plane never incurs a full-resolution per-frame camera render.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RedBayPlanarReflection : MonoBehaviour
    {
        private static readonly int ReflectionTextureId =
            Shader.PropertyToID("_DE_RedBayReflectionTexture");
        private static readonly int ReflectionViewProjectionId =
            Shader.PropertyToID("_DE_RedBayReflectionVP");
        private static readonly int ReflectionStrengthId =
            Shader.PropertyToID("_DE_RedBayReflectionStrength");
        private static readonly int ReflectionYFlipId =
            Shader.PropertyToID("_DE_RedBayReflectionYFlip");

        [SerializeField] private Camera sourceCamera;
        [SerializeField] private Renderer[] reflectionZones;
        [SerializeField] private float seaPlaneHeight = 1.75f;
        [SerializeField, Min(.01f)] private float clipPlaneOffset = .12f;
        [SerializeField, Min(8f)] private float maximumDistance = 95f;
        [SerializeField, Range(64, 1024)] private int reflectionResolution = 256;
        [SerializeField, Range(1, 12)] private int framesBetweenRenders = 5;
        [SerializeField, Range(0f, 1f)] private float reflectionStrength = .62f;
        [SerializeField] private LayerMask reflectedLayers = ~0;
        [SerializeField] private int waterLayer = 4;
        [SerializeField] private bool renderHdr = true;

        private Camera reflectionCamera;
        private RenderTexture reflectionTexture;
        private Matrix4x4 reflectionMatrix;
        private int lastRenderFrame = -1;
        private bool resourcesReleased;
        private bool warnedUnsupportedRenderRequest;

        private void LateUpdate()
        {
            if (!Application.isPlaying)
                return;

            Camera cameraToReflect = sourceCamera ? sourceCamera : Camera.main;
            if (!cameraToReflect || cameraToReflect == reflectionCamera)
                return;

            Vector3 sourcePosition = cameraToReflect.transform.position;
            float horizontalDistance = DistanceToNearestWater(sourcePosition);

            if (horizontalDistance > maximumDistance)
            {
                Shader.SetGlobalFloat(ReflectionStrengthId, 0f);
                return;
            }

            // Keep the last valid reflection between update frames. Clearing the
            // strength on throttled frames would produce a 1-in-N-frame flicker.
            if (framesBetweenRenders > 1 &&
                Time.frameCount % framesBetweenRenders != 0)
                return;

            EnsureResources();
            if (!reflectionCamera || !reflectionTexture)
                return;

            RenderReflection(cameraToReflect);
        }

        private float DistanceToNearestWater(Vector3 position)
        {
            float nearest = Vector2.Distance(
                new Vector2(position.x, position.z),
                new Vector2(transform.position.x, transform.position.z));
            if (reflectionZones == null) return nearest;
            for (int i = 0; i < reflectionZones.Length; i++)
            {
                Renderer zone = reflectionZones[i];
                if (!zone) continue;
                Vector3 closest = zone.bounds.ClosestPoint(position);
                float distance = Vector2.Distance(
                    new Vector2(position.x, position.z),
                    new Vector2(closest.x, closest.z));
                if (distance < nearest) nearest = distance;
            }
            return nearest;
        }

        private void EnsureResources()
        {
            if (resourcesReleased)
                return;

            int resolution = Mathf.Clamp(reflectionResolution, 64, 1024);
            if (SystemInfo.graphicsMemorySize < 3000)
                resolution = Mathf.Min(resolution, 256);

            if (!reflectionTexture || reflectionTexture.width != resolution ||
                reflectionTexture.height != resolution)
            {
                ReleaseTexture();
                RenderTextureFormat format = renderHdr &&
                    SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                    ? RenderTextureFormat.DefaultHDR
                    : RenderTextureFormat.Default;
                reflectionTexture = new RenderTexture(resolution, resolution, 16, format)
                {
                    name = "Red Bay | Near-field Planar Reflection",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false,
                    autoGenerateMips = false,
                    hideFlags = HideFlags.DontSave
                };
                reflectionTexture.Create();
            }

            if (!reflectionCamera)
            {
                var cameraObject = new GameObject("Red Bay | Planar Reflection Camera")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                cameraObject.transform.SetParent(transform, false);
                reflectionCamera = cameraObject.AddComponent<Camera>();
                reflectionCamera.enabled = false;
                reflectionCamera.useOcclusionCulling = false;
            }
        }

        private void RenderReflection(Camera source)
        {
            float plane = seaPlaneHeight + clipPlaneOffset;
            reflectionMatrix = Matrix4x4.identity;
            reflectionMatrix.m11 = -1f;
            reflectionMatrix.m13 = 2f * seaPlaneHeight;

            reflectionCamera.CopyFrom(source);
            reflectionCamera.enabled = false;
            reflectionCamera.targetTexture = reflectionTexture;
            reflectionCamera.cullingMask = source.cullingMask & reflectedLayers.value &
                ~(1 << Mathf.Clamp(waterLayer, 0, 31));
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.allowHDR = source.allowHDR && renderHdr;
            reflectionCamera.depthTextureMode = DepthTextureMode.None;
            UniversalAdditionalCameraData reflectionCameraData =
                reflectionCamera.GetComponent<UniversalAdditionalCameraData>();
            if (!reflectionCameraData)
                reflectionCameraData = reflectionCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            reflectionCameraData.renderPostProcessing = false;
            reflectionCameraData.requiresColorOption = CameraOverrideOption.Off;
            reflectionCameraData.requiresDepthOption = CameraOverrideOption.Off;

            Vector3 reflectedPosition = source.transform.position;
            reflectedPosition.y = -source.transform.position.y + 2f * seaPlaneHeight;
            Vector3 reflectedForward = Vector3.Reflect(source.transform.forward, Vector3.up);
            Vector3 reflectedUp = Vector3.Reflect(source.transform.up, Vector3.up);
            reflectionCamera.transform.SetPositionAndRotation(
                reflectedPosition, Quaternion.LookRotation(reflectedForward, reflectedUp));

            Matrix4x4 reflectedView = source.worldToCameraMatrix * reflectionMatrix;
            reflectionCamera.worldToCameraMatrix = reflectedView;
            reflectionCamera.projectionMatrix = source.projectionMatrix;

            Vector3 clipPosition = new Vector3(0f, plane, 0f);
            Vector3 cameraSpacePosition = reflectedView.MultiplyPoint(clipPosition);
            Vector3 cameraSpaceNormal = reflectedView.MultiplyVector(Vector3.up).normalized;
            Vector4 cameraSpacePlane = new Vector4(
                cameraSpaceNormal.x,
                cameraSpaceNormal.y,
                cameraSpaceNormal.z,
                -Vector3.Dot(cameraSpacePosition, cameraSpaceNormal));
            reflectionCamera.projectionMatrix =
                reflectionCamera.CalculateObliqueMatrix(cameraSpacePlane);

            var request = new UniversalRenderPipeline.SingleCameraRequest
            {
                destination = reflectionTexture
            };
            if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request))
            {
                Shader.SetGlobalFloat(ReflectionStrengthId, 0f);
                if (!warnedUnsupportedRenderRequest)
                {
                    Debug.LogWarning(
                        "The active render pipeline does not support URP SingleCameraRequest; Red Bay planar reflections are disabled.",
                        this);
                    warnedUnsupportedRenderRequest = true;
                }
                return;
            }

            // URP camera renders must be submitted as render requests. Camera.Render()
            // is not a supported Scriptable Render Pipeline entry point.
            bool previousInvertCulling = GL.invertCulling;
            try
            {
                GL.invertCulling = true;
                RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
            }
            finally
            {
                GL.invertCulling = previousInvertCulling;
            }

            Matrix4x4 gpuProjection =
                GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true);
            Shader.SetGlobalTexture(ReflectionTextureId, reflectionTexture);
            Shader.SetGlobalMatrix(
                ReflectionViewProjectionId,
                gpuProjection * reflectionCamera.worldToCameraMatrix);
            Shader.SetGlobalFloat(ReflectionYFlipId,
                SystemInfo.graphicsUVStartsAtTop ? 1f : 0f);

            float distanceFade = 1f - Mathf.Clamp01(
                DistanceToNearestWater(source.transform.position) /
                Mathf.Max(1f, maximumDistance));
            Shader.SetGlobalFloat(ReflectionStrengthId,
                reflectionStrength * Mathf.SmoothStep(0f, 1f, distanceFade));
            lastRenderFrame = Time.frameCount;
        }

        private void ReleaseTexture()
        {
            if (!reflectionTexture)
                return;
            reflectionTexture.Release();
            if (Application.isPlaying)
                Destroy(reflectionTexture);
            else
                DestroyImmediate(reflectionTexture);
            reflectionTexture = null;
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(ReflectionStrengthId, 0f);
            Shader.SetGlobalTexture(ReflectionTextureId, Texture2D.blackTexture);
            ReleaseTexture();
        }

        private void OnDestroy()
        {
            resourcesReleased = true;
            if (reflectionCamera)
            {
                GameObject cameraObject = reflectionCamera.gameObject;
                if (Application.isPlaying)
                    Destroy(cameraObject);
                else
                    DestroyImmediate(cameraObject);
            }
            ReleaseTexture();
        }
    }
}