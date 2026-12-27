import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]


class RedBayEnvironmentFrameworkTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        def read(relative):
            return (ROOT / relative).read_text(encoding="utf-8")

        cls.world_builder = read("Assets/Editor/RedBayOpenWorldBuilder.cs")
        cls.framework_builder = read("Assets/Editor/RedBayEnvironmentalFrameworkBuilder.cs")
        cls.director = read("Assets/Scripts/World/RedBayEnvironmentalDirector.cs")
        cls.policy = read("Assets/Scripts/World/RedBayEnvironmentalPolicy.cs")
        cls.particles = read("Assets/Scripts/World/RedBayEnvironmentalParticles.cs")
        cls.reflection = read("Assets/Scripts/World/RedBayPlanarReflection.cs")
        cls.weather = read("Assets/Scripts/World/RedBayWeatherController.cs")
        cls.water_shader = read("Assets/Resources/Shaders/RedBayWater.shader")
        cls.foliage_shader = read("Assets/Resources/Shaders/RedBayFoliageTransmission.shader")
        cls.shaft_shader = read("Assets/Resources/Shaders/RedBayVolumetricShaft.shader")
        cls.audit = read("Assets/Editor/RedBayOpenWorldAudit.cs")
        cls.urp_bootstrapper = read("Assets/Editor/DeadEarthUrpProjectBootstrapper.cs")
        cls.enemy_brain = read("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        cls.skin_shader = read("Assets/Resources/Shaders/DE_CharacterSkinSSS.shader")
        cls.reality_shader = read("Assets/Shaders/RealityImperfectionLit.shader")
        cls.local_fog_shader = read("Assets/Resources/Shaders/RedBayLocalVolumetricFog.shader")
        cls.skin_builder = read("Assets/Editor/CharacterSkinSurfaceAssetBuilder.cs")
        cls.skin_binder = read("Assets/Scripts/Characters/CharacterSkinEnvironmentBinder.cs")
        cls.actor_probe = read("Assets/Scripts/Characters/ActorEnvironmentProbe.cs")
        cls.field_actor = read("Assets/Scripts/Characters/FieldActor.cs")

    def test_missing_urp_project_pipeline_can_be_safely_created_and_assigned(self):
        self.assertIn("UniversalRenderPipelineAsset.Create(rendererData)", self.urp_bootstrapper)
        self.assertIn("DefaultPostProcessDataPath", self.urp_bootstrapper)
        self.assertIn("rendererData.postProcessData = defaultPostProcessData", self.urp_bootstrapper)
        self.assertIn("postProcessEnabled=false", self.urp_bootstrapper)
        self.assertIn("GraphicsSettings.defaultRenderPipeline = urp", self.urp_bootstrapper)
        self.assertIn("supportsHDR = true", self.urp_bootstrapper)
        self.assertIn("supportsCameraDepthTexture = true", self.urp_bootstrapper)
        self.assertIn("m_MainLightShadowsSupported", self.urp_bootstrapper)
        self.assertIn("m_SoftShadowsSupported", self.urp_bootstrapper)
        self.assertIn("EnsureProjectPipelineForBuild()", self.world_builder)
        self.assertIn("Active URP project pipeline", self.audit)

    def test_urp17_screen_space_ao_has_renderer_feature_and_volume_override(self):
        self.assertIn("EnsureScreenSpaceAmbientOcclusionRendererFeature(urp)", self.urp_bootstrapper)
        self.assertIn("if (!EnsureScreenSpaceAmbientOcclusionRendererFeature(urp))", self.urp_bootstrapper)
        self.assertIn("world build is blocked", self.urp_bootstrapper)
        self.assertIn("ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>()", self.urp_bootstrapper)
        self.assertIn("AssetDatabase.AddObjectToAsset(feature, rendererData)", self.urp_bootstrapper)
        self.assertIn("rendererData.rendererFeatures.Add(feature)", self.urp_bootstrapper)
        self.assertIn("rendererData.TryGetRendererFeature<ScreenSpaceAmbientOcclusion>", self.urp_bootstrapper)
        self.assertIn("ScreenSpaceAmbientOcclusionVolumeOverride", self.framework_builder)
        self.assertIn("ambientOcclusion.SetAllOverridesTo(true)", self.framework_builder)
        self.assertIn("ambientOcclusion.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth", self.framework_builder)
        self.assertIn("ambientOcclusion.downsample = true", self.framework_builder)
        self.assertIn("ambientOcclusion.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Low", self.framework_builder)
        self.assertIn("SSAO renderer feature", self.audit)
        self.assertIn("_SCREEN_SPACE_OCCLUSION", self.skin_shader)
        self.assertIn("_SCREEN_SPACE_OCCLUSION", self.reality_shader)

    def test_environment_framework_is_part_of_the_canonical_world_build(self):
        self.assertIn(
            "RedBayEnvironmentalFrameworkBuilder.Install(root.transform, terrainObject.GetComponent<Terrain>())",
            self.world_builder,
        )
        self.assertIn("BuildHdrEnvironmentCubemap()", self.framework_builder)
        self.assertIn("InstallEnvironmentalAi(worldRoot, skybox)", self.framework_builder)
        self.assertIn("InstallLightShafts(worldRoot, terrain, shaftMaterial)", self.framework_builder)
        self.assertIn("InstallReflection(worldRoot)", self.framework_builder)

    def test_offline_utility_ai_uses_real_player_and_campaign_signals(self):
        self.assertIn("RedBayEnvironmentalPolicy.SelectBest(", self.director)
        self.assertIn("AcousticStimulusBus.Emitted +=", self.director)
        self.assertIn("CampaignDirector.Instance", self.director)
        self.assertIn("MissionChanged +=", self.director)
        self.assertIn("ObjectiveCompleted +=", self.director)
        self.assertIn("ChoiceResolved +=", self.director)
        self.assertIn("EndingResolved +=", self.director)
        self.assertIn("UnbindCampaignDirector()", self.director)
        self.assertNotIn("UnityWebRequest", self.director)
        self.assertNotIn("HttpClient", self.director)

    def test_environmental_ai_is_deterministic_bounded_and_finite_safe(self):
        self.assertIn("Hash((uint)deterministicSeed", self.policy)
        self.assertIn("float.IsNaN", self.policy)
        self.assertIn("float.IsInfinity", self.policy)
        self.assertIn("PatternCount = 5", self.policy)
        self.assertIn("StimulusCapacity = 16", self.director)
        self.assertIn("StimulusMemorySeconds = 34f", self.director)

    def test_enemy_sight_range_uses_weather_without_bypassing_perception(self):
        self.assertIn("GetEffectiveSightRange()", self.enemy_brain)
        self.assertIn("GetVisibilityMultiplier(transform.position)", self.enemy_brain)
        self.assertIn("TryGetFirstNonSelfHit", self.enemy_brain)
        self.assertIn("fieldOfView * 0.5f", self.enemy_brain)
        self.assertIn("agentMemory.Remember(EnemyEvidenceKind.Visual", self.enemy_brain)

    def test_environmental_ai_is_the_single_authority_for_rendered_fog_density(self):
        self.assertIn("RenderSettings.fogDensity = Mathf.Clamp(baseFogDensity", self.weather)
        self.assertNotIn("Mathf.Sin(Time.time * 0.075f)", self.weather)
        self.assertIn("currentFog, currentRain, zone", self.director)
        self.assertIn("EvaluateVisibilityMultiplier(", self.director)

    def test_environmental_outputs_reach_existing_runtime_systems(self):
        self.assertIn("weatherController.SetAdaptiveState", self.director)
        self.assertIn("surfaceController.SetWeather", self.director)
        self.assertIn("environmentParticles.SetEnvironmentalState", self.director)
        self.assertIn("_DE_EnvironmentWetness", self.director)
        self.assertIn("_DE_EnvironmentWindDirection", self.director)
        self.assertIn("SetAdaptiveState(", self.weather)
        self.assertIn("RenderSettings.fogColor = stormFogColor", self.weather)

    def test_hdr_sky_is_true_half_float_cubemap_not_a_flat_sky_color(self):
        self.assertIn("TextureFormat.RGBAHalf", self.framework_builder)
        self.assertIn("CubemapFace.PositiveX", self.framework_builder)
        self.assertIn('Shader.Find("Skybox/Cubemap")', self.framework_builder)
        self.assertIn('material.SetTexture("_Tex", cubemap)', self.framework_builder)

    def test_urp_post_processing_contains_grading_tonemapping_and_situational_blur(self):
        self.assertIn("GetOrAdd<ColorAdjustments>", self.framework_builder)
        self.assertIn("GetOrAdd<WhiteBalance>", self.framework_builder)
        self.assertIn("TonemappingMode.ACES", self.framework_builder)
        self.assertIn("MotionBlurMode.CameraOnly", self.framework_builder)
        self.assertIn("GetOrAdd<Vignette>", self.framework_builder)
        self.assertIn("motionBlur.intensity.value = intensity", self.director)

    def test_planar_reflection_is_near_field_throttled_and_excludes_water(self):
        self.assertIn("framesBetweenRenders", self.reflection)
        self.assertIn("maximumDistance", self.reflection)
        self.assertIn("~(1 << Mathf.Clamp(waterLayer, 0, 31))", self.reflection)
        self.assertIn("GL.invertCulling = true", self.reflection)
        self.assertIn("UniversalRenderPipeline.SingleCameraRequest", self.reflection)
        self.assertIn("RenderPipeline.SubmitRenderRequest", self.reflection)
        self.assertNotIn("reflectionCamera.Render()", self.reflection)
        self.assertIn("Keep the last valid reflection between update frames", self.reflection)
        self.assertIn("_DE_RedBayReflectionTexture", self.water_shader)
        self.assertIn("_DE_RedBayReflectionVP", self.water_shader)
        self.assertIn("_ReflectionFactor", self.water_shader)
        self.assertIn("riverMaterial.SetFloat(\"_ReflectionFactor\", 0f)", self.framework_builder)
        self.assertIn("terrain-conforming surface with a changing Y height", self.framework_builder)

    def test_foliage_has_wind_motion_and_backlight_transmission(self):
        self.assertIn("_DE_EnvironmentWind", self.foliage_shader)
        self.assertIn("_TranslucencyStrength", self.foliage_shader)
        self.assertIn("backTransmission", self.foliage_shader)
        self.assertIn("ShadowCaster", self.foliage_shader)
        self.assertIn('Shader.Find("DeadEarth/RedBay/FoliageTransmission")', self.world_builder)

    def test_volumetric_shafts_are_local_and_weather_gated(self):
        self.assertIn("_DE_EnvironmentFog", self.shaft_shader)
        self.assertIn("_DE_EnvironmentDaylight", self.shaft_shader)
        self.assertIn("Local Volumetric Light Shafts", self.framework_builder)
        self.assertIn("maximumParticles", self.framework_builder)

    def test_particles_are_biome_local_and_hard_capped(self):
        self.assertIn("SetEnvironmentalState(", self.particles)
        self.assertIn("Mathf.Clamp(IsFinite(rate)", self.particles)
        self.assertIn("main.maxParticles = Mathf.Clamp(maximumParticles, 1, 180)", self.framework_builder)
        self.assertIn("StopEmittingAndClear", self.particles)

    def test_character_skin_sss_has_pores_roughness_tone_variation_and_thickness(self):
        self.assertIn('Shader "DeadEarth/Character/SkinSSS"', self.skin_shader)
        self.assertIn("_SkinMicroNormalMap", self.skin_shader)
        self.assertIn("_SkinRoughnessMap", self.skin_shader)
        self.assertIn("_SkinDetailMaskMap", self.skin_shader)
        self.assertIn("_ThicknessMap", self.skin_shader)
        self.assertIn("naturalDetail.g", self.skin_shader)
        self.assertIn("naturalDetail.b", self.skin_shader)
        self.assertIn("combinedRoughness", self.skin_shader)
        self.assertIn("ThicknessFallbackPath", self.skin_builder)
        self.assertIn("DE_Skin_ThinTissueFallback_1.asset", self.skin_builder)
        self.assertIn("_ScatterColor", self.skin_shader)
        self.assertIn("UniversalFragmentPBR", self.skin_shader)
        self.assertIn("ApplyRecognizedSkinMaterials", self.skin_builder)
        self.assertIn("Apply Skin SSS To Existing Character Prefabs", self.skin_builder)
        self.assertIn('CopyTexture(source, variant, "_ThicknessMap",', self.skin_builder)
        self.assertIn('"_ThicknessMap", "_Thickness", "_ThicknessTexture", "_SubsurfaceMask"', self.skin_builder)
        self.assertIn("IsExplicitSkinMaterial", self.skin_builder)
        self.assertIn("SkinSSS", self.skin_binder)

    def test_local_volumetric_fog_is_depth_clipped_and_device_gated(self):
        self.assertIn('Shader "DeadEarth/RedBay/LocalVolumetricFog"', self.local_fog_shader)
        self.assertIn("SampleSceneDepth", self.local_fog_shader)
        self.assertIn("ComputeWorldSpacePosition", self.local_fog_shader)
        self.assertIn("DE_FOG_STEPS 8", self.local_fog_shader)
        self.assertIn("Local Raymarched Volumetric Fog", self.framework_builder)
        self.assertIn("requiresDepthOption", self.director)
        self.assertIn("SystemInfo.graphicsShaderLevel >= 30", self.director)
        self.assertIn("SystemInfo.systemMemorySize >= 6144", self.director)
        self.assertIn("localFogRenderers", self.director)

    def test_actor_physiology_receives_environmental_temperature_and_wetness(self):
        self.assertIn("GetAmbientTemperatureC(transform.position)", self.actor_probe)
        self.assertIn("environmentalDirector.SurfaceWetness", self.actor_probe)
        self.assertIn("skinBinder.Bind(environmentProbe)", self.field_actor)
        self.assertIn("embodiment.SetEnvironment(", self.actor_probe)

    def test_editor_audit_reports_the_new_environmental_systems(self):
        self.assertIn("Offline environmental utility AI", self.audit)
        self.assertIn("Near-field planar water reflection", self.audit)
        self.assertIn("Procedural HDR environment sky", self.audit)
        self.assertIn("URP color grading and motion profile", self.audit)
        self.assertIn("Local volumetric light shafts", self.audit)
        self.assertIn("Biome-local particle system", self.audit)


if __name__ == "__main__":
    unittest.main()
