#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using DeadEarth.World;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Installs the authored Red Bay rendering stack into the generated world:
    /// procedural HDR environment cubemap, URP color/motion profile, adaptive
    /// environmental AI, local light-shaft volumes and bounded planar reflections.
    /// All asset generation runs in the Editor; Android only loads prepared assets.
    /// </summary>
    public static class RedBayEnvironmentalFrameworkBuilder
    {
        private const string Root = "Assets/Resources/World/RedBay/Environment";
        private const string SkyCubemapPath = Root + "/RedBay_Overcast_HDRI.asset";
        private const string SkyboxMaterialPath = Root + "/MAT_RB_Overcast_HDRI.mat";
        private const string VolumeProfilePath = Root + "/VOL_RB_Environment_Profile.asset";
        private const string ShaftMeshPath = Root + "/SM_RB_Volumetric_Shaft.asset";
        private const string LocalFogMaterialPath = Root + "/MAT_RB_Local_Volumetric_Fog.mat";
        private const string ShaftMaterialPath = Root + "/MAT_RB_Volumetric_Shaft.mat";
        private const string RiverMaterialPath = "Assets/Resources/World/RedBay/Materials/Caspian_River_Water.mat";
        private const int SkyResolution = 128;

        private static readonly Vector2[] ShaftAnchors =
        {
            new Vector2(-36f, 190f),
            new Vector2(48f, 214f),
            new Vector2(-92f, 252f),
            new Vector2(118f, 395f)
        };

        public static void Install(Transform worldRoot, Terrain terrain)
        {
            if (!worldRoot)
                throw new ArgumentNullException(nameof(worldRoot));
            if (!terrain || !terrain.terrainData)
                throw new ArgumentException("The generated Red Bay Terrain is required.", nameof(terrain));

            UniversalRenderPipelineAsset activePipeline =
                GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!activePipeline || !activePipeline.supportsHDR ||
                !activePipeline.supportsCameraDepthTexture ||
                !activePipeline.supportsMainLightShadows ||
                !activePipeline.supportsSoftShadows ||
                !activePipeline.useSRPBatcher)
                throw new InvalidOperationException(
                    "Red Bay requires an active URP asset with HDR, camera depth, main-light shadows, " +
                    "soft shadows and SRP Batcher. Run DEAD-EARTH > Rendering > Create + Assign URP Project Pipeline.");

            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/World");
            EnsureFolder("Assets/Resources/World/RedBay");
            EnsureFolder(Root);

            Cubemap skyCubemap = BuildHdrEnvironmentCubemap();
            Material skybox = BuildSkyboxMaterial(skyCubemap);
            VolumeProfile volumeProfile = BuildEnvironmentVolumeProfile();
            Material shaftMaterial = BuildVolumetricShaftMaterial();
            Material localFogMaterial = BuildLocalVolumetricFogMaterial();

            InstallGlobalVolume(worldRoot, volumeProfile);
            InstallReflection(worldRoot);
            InstallLightShafts(worldRoot, terrain, shaftMaterial);
            InstallVolumetricFog(worldRoot, terrain, localFogMaterial);
            InstallEnvironmentalAi(worldRoot, skybox);
            InstallRiverReflectionMaterial(worldRoot);

            Light sun = RenderSettings.sun;
            if (!sun)
            {
                Light[] sceneLights = UnityEngine.Object.FindObjectsOfType<Light>();
                for (int i = 0; i < sceneLights.Length; i++)
                {
                    if (sceneLights[i] && sceneLights[i].type == LightType.Directional)
                    {
                        sun = sceneLights[i];
                        break;
                    }
                }
            }

            if (sun)
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .78f;
                sun.shadowBias = .045f;
                sun.shadowNormalBias = .32f;
                sun.shadowNearPlane = .2f;
            }

            Debug.Log("Red Bay Environmental Realism Framework installed: HDR cubemap sky, URP grading/motion profile, screen-space ambient occlusion, utility-AI weather director, wind/leaf transmission globals, 8-step local raymarched fog volumes, light shafts and throttled sea reflection. Unity visual QA and target-device profiling remain mandatory.");
        }

        private static Cubemap BuildHdrEnvironmentCubemap()
        {
            Cubemap existing = AssetDatabase.LoadAssetAtPath<Cubemap>(SkyCubemapPath);
            if (existing)
                return existing;

            var cubemap = new Cubemap(SkyResolution, TextureFormat.RGBAHalf, true)
            {
                name = "Red Bay | Procedural Overcast HDR Environment",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 1
            };

            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };

            for (int faceIndex = 0; faceIndex < faces.Length; faceIndex++)
            {
                var pixels = new Color[SkyResolution * SkyResolution];
                for (int y = 0; y < SkyResolution; y++)
                for (int x = 0; x < SkyResolution; x++)
                {
                    float u = (x + .5f) / SkyResolution * 2f - 1f;
                    float v = (y + .5f) / SkyResolution * 2f - 1f;
                    Vector3 direction = CubeDirection(faces[faceIndex], u, v).normalized;
                    pixels[y * SkyResolution + x] = EvaluateOvercastSky(direction);
                }
                cubemap.SetPixels(pixels, faces[faceIndex]);
            }

            cubemap.Apply(true, false);
            AssetDatabase.CreateAsset(cubemap, SkyCubemapPath);
            return cubemap;
        }

        private static Vector3 CubeDirection(CubemapFace face, float u, float v)
        {
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v);
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v);
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f);
                default: return new Vector3(-u, -v, -1f);
            }
        }

        private static Color EvaluateOvercastSky(Vector3 direction)
        {
            float elevation = Mathf.Clamp(direction.y, -1f, 1f);
            Color horizon = new Color(.34f, .43f, .47f, 1f);
            Color zenith = new Color(.16f, .23f, .29f, 1f);
            Color sky = Color.Lerp(horizon, zenith,
                Mathf.Pow(Mathf.Clamp01(elevation * .5f + .5f), .82f));

            float broad = DirectionalNoise(direction, 2.8f, 17.1f);
            float medium = DirectionalNoise(direction, 7.3f, 31.7f);
            float fine = DirectionalNoise(direction, 18.5f, 47.3f);
            float cloudField = broad * .58f + medium * .30f + fine * .12f;
            float cloudCoverage = Mathf.SmoothStep(.43f, .78f, cloudField);
            float cloudBrightness = Mathf.Lerp(.53f, 1.22f, cloudField);
            Color cloud = new Color(cloudBrightness, cloudBrightness * 1.015f,
                cloudBrightness * 1.035f, 1f);
            sky = Color.Lerp(sky, cloud, cloudCoverage * Mathf.Clamp01(elevation * 2.3f + .15f));

            // Sub-horizon atmosphere remains dark enough to silhouette the forest.
            if (elevation < .04f)
            {
                float horizonBand = 1f - Mathf.Clamp01(Mathf.Abs(elevation) / .16f);
                sky = Color.Lerp(sky, new Color(.31f, .39f, .42f, 1f), horizonBand * .42f);
            }
            if (elevation < -.08f)
                sky = Color.Lerp(sky, new Color(.055f, .075f, .085f, 1f),
                    Mathf.Clamp01((-elevation - .08f) * 2.1f));

            Vector3 sunDirection = new Vector3(.38f, .63f, .68f).normalized;
            float sunDot = Mathf.Clamp01(Vector3.Dot(direction, sunDirection));
            float sunCore = Mathf.Pow(sunDot, 460f) * 9.0f;
            float sunHalo = Mathf.Pow(sunDot, 35f) * .32f;
            sky += new Color(1f, .87f, .68f, 1f) * (sunCore + sunHalo);
            return sky;
        }

        private static float DirectionalNoise(Vector3 direction, float frequency, float seed)
        {
            float a = Mathf.PerlinNoise(direction.x * frequency + seed,
                direction.y * frequency + seed * .37f);
            float b = Mathf.PerlinNoise(direction.y * frequency * 1.13f + seed * .71f,
                direction.z * frequency * .91f + seed * 1.17f);
            float c = Mathf.PerlinNoise(direction.z * frequency * .83f + seed * 1.91f,
                direction.x * frequency * 1.07f + seed * .53f);
            return (a + b + c) / 3f;
        }

        private static Material BuildSkyboxMaterial(Cubemap cubemap)
        {
            Shader shader = Shader.Find("Skybox/Cubemap");
            if (!shader)
                throw new InvalidOperationException("Unity's Skybox/Cubemap shader is unavailable.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMaterialPath);
            if (!material)
            {
                material = new Material(shader) { name = "MAT_RB_Overcast_HDRI" };
                AssetDatabase.CreateAsset(material, SkyboxMaterialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetTexture("_Tex", cubemap);
            if (material.HasProperty("_Tint"))
                material.SetColor("_Tint", new Color(.86f, .91f, .96f, 1f));
            if (material.HasProperty("_Exposure"))
                material.SetFloat("_Exposure", 1f);
            if (material.HasProperty("_Rotation"))
                material.SetFloat("_Rotation", 12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static VolumeProfile BuildEnvironmentVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "VOL_RB_Environment_Profile";
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            ColorAdjustments color = GetOrAdd<ColorAdjustments>(profile);
            color.active = true;
            color.postExposure.overrideState = true;
            color.postExposure.value = 0f;
            color.contrast.overrideState = true;
            color.contrast.value = 10f;
            color.saturation.overrideState = true;
            color.saturation.value = -9f;
            color.colorFilter.overrideState = true;
            color.colorFilter.value = new Color(.96f, .98f, 1f, 1f);

            WhiteBalance balance = GetOrAdd<WhiteBalance>(profile);
            balance.active = true;
            balance.temperature.overrideState = true;
            balance.temperature.value = -7f;
            balance.tint.overrideState = true;
            balance.tint.value = 1f;

            Tonemapping tonemapping = GetOrAdd<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            MotionBlur motionBlur = GetOrAdd<MotionBlur>(profile);
            motionBlur.active = true;
            motionBlur.mode.overrideState = true;
            motionBlur.mode.value = MotionBlurMode.CameraOnly;
            motionBlur.quality.overrideState = true;
            motionBlur.quality.value = MotionBlurQuality.Low;
            motionBlur.intensity.overrideState = true;
            motionBlur.intensity.value = 0f;
            motionBlur.clamp.overrideState = true;
            motionBlur.clamp.value = .045f;

            Vignette vignette = GetOrAdd<Vignette>(profile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(.045f, .055f, .064f, 1f);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = .045f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = .42f;

            // URP 17.7 requires BOTH an active Screen Space Ambient Occlusion
            // Renderer Feature and this Volume Override. This profile uses the
            // low-cost SSAO path (Depth reconstruction, 4 samples, half resolution)
            // so custom skin shaders do not require a separate DepthNormals pass.
            ScreenSpaceAmbientOcclusionVolumeOverride ambientOcclusion =
                GetOrAdd<ScreenSpaceAmbientOcclusionVolumeOverride>(profile);
            ambientOcclusion.active = true;
            ambientOcclusion.SetAllOverridesTo(true);
            ambientOcclusion.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
            ambientOcclusion.quality = ScreenSpaceAmbientOcclusionQuality.Custom;
            ambientOcclusion.intensity = .36f;
            ambientOcclusion.radius = .22f;
            ambientOcclusion.falloffDistance = 58f;
            ambientOcclusion.directLightingStrength = .08f;
            ambientOcclusion.afterOpaque = false;
            ambientOcclusion.downsample = true;
            ambientOcclusion.method = ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient;
            ambientOcclusion.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
            ambientOcclusion.normalQuality = ScreenSpaceAmbientOcclusionNormalQuality.Medium;
            ambientOcclusion.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Low;
            ambientOcclusion.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.Medium;
            ambientOcclusion.useComputeShader = false;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
                return existing;
            return profile.Add<T>(true);
        }

        private static void InstallGlobalVolume(Transform worldRoot, VolumeProfile profile)
        {
            const string name = "Environment | Red Bay URP Global Volume";
            Transform existing = worldRoot.Find(name);
            GameObject volumeObject;
            if (existing)
                volumeObject = existing.gameObject;
            else
            {
                volumeObject = new GameObject(name);
                volumeObject.transform.SetParent(worldRoot, false);
            }

            Volume volume = volumeObject.GetComponent<Volume>();
            if (!volume)
                volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
        }

        private static void InstallReflection(Transform worldRoot)
        {
            RedBayPlanarReflection reflection = worldRoot.GetComponent<RedBayPlanarReflection>();
            if (!reflection)
                reflection = worldRoot.gameObject.AddComponent<RedBayPlanarReflection>();

            var zoneRenderers = new List<Renderer>(2);
            string[] seaNames =
            {
                "Caspian Sea | southern landing shelf",
                "Caspian Sea | animated western shelf"
            };
            for (int i = 0; i < seaNames.Length; i++)
            {
                Transform sea = worldRoot.Find(seaNames[i]);
                if (!sea) continue;
                sea.gameObject.layer = 4; // Unity's built-in Water layer.
                Renderer renderer = sea.GetComponent<Renderer>();
                if (renderer)
                    zoneRenderers.Add(renderer);
            }

            var serialized = new SerializedObject(reflection);
            serialized.FindProperty("seaPlaneHeight").floatValue = 1.75f;
            serialized.FindProperty("maximumDistance").floatValue = 95f;
            serialized.FindProperty("reflectionResolution").intValue = 384;
            serialized.FindProperty("framesBetweenRenders").intValue = 5;
            serialized.FindProperty("reflectionStrength").floatValue = .62f;
            serialized.FindProperty("waterLayer").intValue = 4;
            serialized.FindProperty("reflectionZones").arraySize = zoneRenderers.Count;
            for (int i = 0; i < zoneRenderers.Count; i++)
                serialized.FindProperty("reflectionZones").GetArrayElementAtIndex(i).objectReferenceValue = zoneRenderers[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Transform river = worldRoot.Find("River | Flooded Valley");
            if (river)
                river.gameObject.layer = 4;
        }

        private static void InstallEnvironmentalAi(Transform worldRoot, Material skybox)
        {
            RedBayWeatherController weather = worldRoot.GetComponent<RedBayWeatherController>();
            if (!weather)
                weather = worldRoot.gameObject.AddComponent<RedBayWeatherController>();

            RealityImperfectionController surfaceController =
                worldRoot.GetComponent<RealityImperfectionController>();
            if (!surfaceController)
                surfaceController = worldRoot.gameObject.AddComponent<RealityImperfectionController>();

            RedBayEnvironmentalParticles environmentParticles =
                worldRoot.GetComponent<RedBayEnvironmentalParticles>();
            if (!environmentParticles)
                environmentParticles = worldRoot.gameObject.AddComponent<RedBayEnvironmentalParticles>();
            InstallParticleEmitters(worldRoot, environmentParticles);

            RedBayEnvironmentalDirector director =
                worldRoot.GetComponent<RedBayEnvironmentalDirector>();
            if (!director)
                director = worldRoot.gameObject.AddComponent<RedBayEnvironmentalDirector>();

            Volume volume = worldRoot.GetComponentInChildren<Volume>(true);
            DayNightCycle dayNight = UnityEngine.Object.FindObjectOfType<DayNightCycle>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("weatherController").objectReferenceValue = weather;
            serialized.FindProperty("surfaceController").objectReferenceValue = surfaceController;
            serialized.FindProperty("environmentParticles").objectReferenceValue = environmentParticles;
            serialized.FindProperty("dayNightCycle").objectReferenceValue = dayNight;
            serialized.FindProperty("postProcessVolume").objectReferenceValue = volume;
            serialized.FindProperty("hdrSkyboxMaterial").objectReferenceValue = skybox;
            Transform localFogGroup = worldRoot.Find("Atmosphere | Local Raymarched Volumetric Fog");
            Renderer[] localFogRenderers = localFogGroup
                ? localFogGroup.GetComponentsInChildren<Renderer>(true)
                : Array.Empty<Renderer>();
            serialized.FindProperty("localFogRenderers").arraySize = localFogRenderers.Length;
            for (int i = 0; i < localFogRenderers.Length; i++)
                serialized.FindProperty("localFogRenderers").GetArrayElementAtIndex(i).objectReferenceValue =
                    localFogRenderers[i];
            serialized.FindProperty("deterministicSeed").intValue = 481516;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallParticleEmitters(
            Transform worldRoot, RedBayEnvironmentalParticles controller)
        {
            const string materialPath = Root + "/MAT_RB_Atmospheric_Particles.mat";
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!particleShader)
                particleShader = Shader.Find("Particles/Standard Unlit");
            if (!particleShader)
                throw new InvalidOperationException("No compatible URP particle shader is available.");

            Material particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!particleMaterial)
            {
                particleMaterial = new Material(particleShader)
                {
                    name = "MAT_RB_Atmospheric_Particles",
                    enableInstancing = true
                };
                AssetDatabase.CreateAsset(particleMaterial, materialPath);
            }
            else if (particleMaterial.shader != particleShader)
                particleMaterial.shader = particleShader;

            SetParticleTint(particleMaterial, new Color(.72f,.80f,.82f,.24f));

            ParticleSystem coast = CreateEmitter(worldRoot, "Atmosphere | Coastal Sea Mist",
                particleMaterial, new Color(.70f,.79f,.84f,.12f), 90, .10f, 5.2f,
                ParticleSystemShapeType.Box, new Vector3(22f,4f,22f), false);
            ParticleSystem forest = CreateEmitter(worldRoot, "Atmosphere | Forest Moisture Motes",
                particleMaterial, new Color(.77f,.81f,.68f,.18f), 72, .035f, 6.5f,
                ParticleSystemShapeType.Box, new Vector3(22f,7f,22f), false);
            ParticleSystem leaves = CreateEmitter(worldRoot, "Atmosphere | Falling Forest Leaves",
                particleMaterial, new Color(.39f,.31f,.19f,.92f), 34, .12f, 8.5f,
                ParticleSystemShapeType.Box, new Vector3(24f,8f,24f), true);
            ParticleSystem steam = CreateEmitter(worldRoot, "Atmosphere | Outpost Generator Steam",
                particleMaterial, new Color(.53f,.58f,.57f,.30f), 60, .15f, 3.8f,
                ParticleSystemShapeType.Cone, new Vector3(2.2f,2.4f,2.2f), false);
            ParticleSystem river = CreateEmitter(worldRoot, "Atmosphere | River Surface Spray",
                particleMaterial, new Color(.63f,.73f,.77f,.25f), 72, .07f, 1.65f,
                ParticleSystemShapeType.Box, new Vector3(18f,2.2f,18f), false);

            float u = Mathf.InverseLerp(-512f, 512f, 13f);
            float v = Mathf.InverseLerp(-60f, 964f, 142f);
            Transform terrainTransform = worldRoot.Find("Caspian Coastal Basin | Terrain");
            Terrain terrain = terrainTransform ? terrainTransform.GetComponent<Terrain>() : null;
            float groundY = terrain
                ? terrain.transform.position.y + terrain.terrainData.GetInterpolatedHeight(u,v)
                : 1f;
            steam.transform.position = new Vector3(13f, groundY + 1.8f, 142f);

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("coastalMist").objectReferenceValue = coast;
            serialized.FindProperty("forestMotes").objectReferenceValue = forest;
            serialized.FindProperty("fallingLeaves").objectReferenceValue = leaves;
            serialized.FindProperty("outpostSteam").objectReferenceValue = steam;
            serialized.FindProperty("riverSpray").objectReferenceValue = river;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ParticleSystem CreateEmitter(
            Transform worldRoot,
            string objectName,
            Material material,
            Color tint,
            int maximumParticles,
            float startSize,
            float lifetime,
            ParticleSystemShapeType shapeType,
            Vector3 shapeScale,
            bool rotating)
        {
            Transform existing = worldRoot.Find(objectName);
            GameObject emitterObject;
            ParticleSystem system;
            if (existing)
            {
                emitterObject = existing.gameObject;
                system = emitterObject.GetComponent<ParticleSystem>();
                if (!system) system = emitterObject.AddComponent<ParticleSystem>();
            }
            else
            {
                emitterObject = new GameObject(objectName);
                emitterObject.transform.SetParent(worldRoot, false);
                system = emitterObject.AddComponent<ParticleSystem>();
            }

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = Mathf.Clamp(maximumParticles, 1, 180);
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .72f, lifetime * 1.18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, .12f);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * .65f, startSize * 1.35f);
            main.startColor = tint;
            main.gravityModifier = rotating ? .08f : .015f;
            main.cullingMode = ParticleSystemCullingMode.Automatic;
            main.stopAction = ParticleSystemStopAction.None;

            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = shapeType;
            shape.scale = shapeScale;
            shape.radius = .5f;

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = 0f;
            velocity.y = rotating ? -.22f : .04f;
            velocity.z = 0f;

            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(tint,0f),
                    new GradientColorKey(Color.Lerp(tint,Color.white,.18f),.55f),
                    new GradientColorKey(tint,.9f)
                },
                new[]
                {
                    new GradientAlphaKey(0f,0f),
                    new GradientAlphaKey(tint.a,.12f),
                    new GradientAlphaKey(tint.a*.65f,.72f),
                    new GradientAlphaKey(0f,1f)
                });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = .12f;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        private static void SetParticleTint(Material material, Color tint)
        {
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", tint);
            EditorUtility.SetDirty(material);
        }

        private static Material BuildVolumetricShaftMaterial()
        {
            Shader shader = Shader.Find("DeadEarth/RedBay/VolumetricShaft");
            if (!shader)
                throw new InvalidOperationException("RedBayVolumetricShaft shader is missing.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(ShaftMaterialPath);
            if (!material)
            {
                material = new Material(shader) { name = "MAT_RB_Volumetric_Shaft" };
                AssetDatabase.CreateAsset(material, ShaftMaterialPath);
            }
            else if (material.shader != shader)
                material.shader = shader;

            material.SetColor("_ShaftColor", new Color(.78f, .84f, .76f, 1f));
            material.SetFloat("_Density", .095f);
            material.SetFloat("_NoiseScale", 1.15f);
            material.SetFloat("_NoiseSpeed", .12f);
            material.SetFloat("_BaseRadius", .42f);
            material.SetFloat("_TopRadius", 4.2f);
            material.renderQueue = (int)RenderQueue.Transparent + 20;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildLocalVolumetricFogMaterial()
        {
            Shader shader = Shader.Find("DeadEarth/RedBay/LocalVolumetricFog");
            if (!shader)
                throw new InvalidOperationException("RedBayLocalVolumetricFog shader is missing.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(LocalFogMaterialPath);
            if (!material)
            {
                material = new Material(shader)
                {
                    name = "MAT_RB_Local_Volumetric_Fog",
                    enableInstancing = true
                };
                AssetDatabase.CreateAsset(material, LocalFogMaterialPath);
            }
            else if (material.shader != shader)
                material.shader = shader;

            material.SetColor("_FogTint", new Color(.42f,.51f,.54f,1f));
            material.SetFloat("_DensityMultiplier", 1.65f);
            material.SetFloat("_HeightFalloff", .045f);
            material.SetFloat("_Anisotropy", .28f);
            material.SetFloat("_SunScatter", .65f);
            material.SetFloat("_AmbientFill", .72f);
            material.SetFloat("_NoiseAmount", .12f);
            material.SetFloat("_NoiseScale", .085f);
            material.SetFloat("_NoiseSpeed", .025f);
            material.SetFloat("_MaximumOpacity", .52f);
            material.renderQueue = (int)RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void InstallVolumetricFog(
            Transform worldRoot, Terrain terrain, Material material)
        {
            const string groupName = "Atmosphere | Local Raymarched Volumetric Fog";
            Transform existing = worldRoot.Find(groupName);
            if (existing)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var group = new GameObject(groupName);
            group.transform.SetParent(worldRoot, false);

            // Sparse local volumes are depth-clipped and integrated in eight steps.
            // They affect only screen pixels intersecting each volume proxy.
            AddFogVolume(group.transform, terrain, material,
                "Fog Volume 01 | Hyrcanian Forest Hollow",
                new Vector2(138f, 170f), new Vector3(78f, 22f, 96f), .90f);
            AddFogVolume(group.transform, terrain, material,
                "Fog Volume 02 | Flooded River Bend",
                new Vector2(112f, 458f), new Vector3(76f, 17f, 112f), 1.0f);
            AddFogVolume(group.transform, terrain, material,
                "Fog Volume 03 | Black Pine Ridge Cloud",
                new Vector2(302f, 704f), new Vector3(112f, 25f, 136f), .76f);
        }

        private static void AddFogVolume(
            Transform parent,
            Terrain terrain,
            Material material,
            string objectName,
            Vector2 mapPosition,
            Vector3 size,
            float densityScale)
        {
            float terrainLocalX = mapPosition.x + 512f;
            float terrainLocalZ = mapPosition.y + 60f;
            float u = Mathf.Clamp01(terrainLocalX / terrain.terrainData.size.x);
            float v = Mathf.Clamp01(terrainLocalZ / terrain.terrainData.size.z);
            float sampledHeight = terrain.terrainData.GetInterpolatedHeight(u, v);
            Vector3 worldPosition = terrain.transform.TransformPoint(
                new Vector3(terrainLocalX, sampledHeight, terrainLocalZ));

            GameObject volume = GameObject.CreatePrimitive(PrimitiveType.Cube);
            volume.name = objectName;
            volume.transform.SetParent(parent, true);
            volume.transform.position = worldPosition + Vector3.up * (size.y * .46f);
            volume.transform.rotation = Quaternion.identity;
            volume.transform.localScale = size;

            Collider collider = volume.GetComponent<Collider>();
            if (collider)
                UnityEngine.Object.DestroyImmediate(collider);

            MeshRenderer renderer = volume.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.sortingFudge = 1f;

            // All volumes share one material; MPB carries only a per-volume density scalar.
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetFloat("_DensityMultiplier",
                1.65f * Mathf.Clamp(densityScale, .4f, 1.5f));
            renderer.SetPropertyBlock(block);
        }

        private static void InstallLightShafts(
            Transform worldRoot, Terrain terrain, Material material)
        {
            const string groupName = "Atmosphere | Local Volumetric Light Shafts";
            Transform existing = worldRoot.Find(groupName);
            if (existing)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var group = new GameObject(groupName);
            group.transform.SetParent(worldRoot, false);
            Mesh mesh = BuildShaftMesh();
            if (!AssetDatabase.LoadAssetAtPath<Mesh>(ShaftMeshPath))
                AssetDatabase.CreateAsset(mesh, ShaftMeshPath);
            else
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShaftMeshPath);
            }

            for (int i = 0; i < ShaftAnchors.Length; i++)
            {
                float x = ShaftAnchors[i].x;
                float z = ShaftAnchors[i].y;
                float u = Mathf.InverseLerp(-512f, 512f, x);
                float v = Mathf.InverseLerp(-60f, 964f, z);
                float groundY = terrain.transform.position.y +
                    terrain.terrainData.GetInterpolatedHeight(u, v);

                var shaft = new GameObject("Shaft " + (i + 1).ToString("00") + " | Canopy Aperture");
                shaft.transform.SetParent(group.transform, false);
                shaft.transform.localPosition = new Vector3(x, groundY + .15f, z);
                shaft.transform.localRotation = Quaternion.Euler(0f, i * 41f + 13f, 0f);
                shaft.transform.localScale = Vector3.one;

                shaft.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = shaft.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.allowOcclusionWhenDynamic = true;
            }
        }

        private static Mesh BuildShaftMesh()
        {
            const int segments = 20;
            const int rings = 8;
            const float length = 13.5f;
            const float bottomRadius = .42f;
            const float topRadius = 4.2f;
            var vertices = new List<Vector3>((rings + 1) * (segments + 1));
            var uv = new List<Vector2>((rings + 1) * (segments + 1));
            var triangles = new List<int>(rings * segments * 6);

            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float radius = Mathf.Lerp(bottomRadius, topRadius, t);
                float y = length * t;
                for (int segment = 0; segment <= segments; segment++)
                {
                    float angle = segment / (float)segments * Mathf.PI * 2f;
                    vertices.Add(new Vector3(
                        Mathf.Cos(angle) * radius,
                        y,
                        Mathf.Sin(angle) * radius));
                    uv.Add(new Vector2(segment / (float)segments, t));
                }
            }

            int row = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            for (int segment = 0; segment < segments; segment++)
            {
                int a = ring * row + segment;
                int b = a + 1;
                int c = a + row + 1;
                int d = a + row;
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
            }

            var mesh = new Mesh { name = "Red Bay | local volumetric shaft mesh" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void InstallRiverReflectionMaterial(Transform worldRoot)
        {
            Transform river = worldRoot.Find("River | Flooded Valley");
            if (!river)
                return;

            MeshRenderer renderer = river.GetComponent<MeshRenderer>();
            if (!renderer || !renderer.sharedMaterial)
                return;

            Material source = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Resources/World/RedBay/Materials/Caspian_Water.mat");
            if (!source)
                source = renderer.sharedMaterial;

            Material riverMaterial = AssetDatabase.LoadAssetAtPath<Material>(RiverMaterialPath);
            if (!riverMaterial)
            {
                riverMaterial = new Material(source) { name = "Caspian River Water" };
                AssetDatabase.CreateAsset(riverMaterial, RiverMaterialPath);
            }

            // The river is a terrain-conforming surface with a changing Y height.
            // A single horizontal sea-plane reflection camera is geometrically invalid
            // there, so keep its response to the animated Fresnel/sky tint only.
            if (riverMaterial.HasProperty("_ReflectionFactor"))
                riverMaterial.SetFloat("_ReflectionFactor", 0f);
            EditorUtility.SetDirty(riverMaterial);
            renderer.sharedMaterial = riverMaterial;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif