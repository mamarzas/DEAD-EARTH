using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Bridges the existing ActorEnvironmentProbe to opt-in URP SkinSSS material
    /// variants. Uses per-material-index MaterialPropertyBlocks, so no shared material
    /// is mutated and no per-actor material clone is required.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterSkinEnvironmentBinder : MonoBehaviour
    {
        private sealed class SkinSlot
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public MaterialPropertyBlock Block;
        }

        [SerializeField, Min(0.1f)] private float updateInterval = 0.5f;
        [SerializeField, Range(0f,1f)] private float minimumSkinWarmth = 0.28f;
        [SerializeField, Range(0f,1f)] private float maximumSkinWarmth = 0.78f;

        private static readonly int SkinWetnessId = Shader.PropertyToID("_SkinWetness");
        private static readonly int SkinWarmthId = Shader.PropertyToID("_SkinWarmth");

        private readonly List<SkinSlot> skinSlots = new List<SkinSlot>(4);
        private ActorEnvironmentProbe environmentProbe;
        private float nextUpdateTime;
        private bool scanned;

        public int BoundSkinMaterialCount => skinSlots.Count;

        public void Bind(ActorEnvironmentProbe probe)
        {
            environmentProbe = probe;
            ScanSkinMaterials();
            ApplyEnvironment();
        }

        private void Awake()
        {
            if (!environmentProbe)
                environmentProbe = GetComponentInParent<ActorEnvironmentProbe>();
            ScanSkinMaterials();
        }

        private void Update()
        {
            if (skinSlots.Count == 0 || !environmentProbe || Time.time < nextUpdateTime)
                return;

            nextUpdateTime = Time.time + Mathf.Max(0.1f, updateInterval);
            ApplyEnvironment();
        }

        private void ScanSkinMaterials()
        {
            if (scanned)
                return;
            scanned = true;
            skinSlots.Clear();

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (!renderer) continue;
                Material[] materials = renderer.sharedMaterials;
                if (materials == null) continue;

                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (!material || !material.shader ||
                        material.shader.name != "DeadEarth/Character/SkinSSS")
                        continue;

                    skinSlots.Add(new SkinSlot
                    {
                        Renderer = renderer,
                        MaterialIndex = m,
                        Block = new MaterialPropertyBlock()
                    });
                }
            }
        }

        private void ApplyEnvironment()
        {
            if (!environmentProbe)
                return;

            float wetness = Mathf.Clamp01(environmentProbe.SurfaceWetness);
            float temperature = Mathf.Clamp(environmentProbe.AmbientTemperatureC, -10f, 45f);
            float thermal01 = Mathf.InverseLerp(5f, 30f, temperature);
            float warmth = Mathf.Lerp(minimumSkinWarmth, maximumSkinWarmth, thermal01);

            for (int i = 0; i < skinSlots.Count; i++)
            {
                SkinSlot slot = skinSlots[i];
                if (slot.Renderer == null)
                    continue;

                // Pull the current block first to preserve unrelated per-renderer
                // properties written by animation, damage or equipment systems.
                slot.Renderer.GetPropertyBlock(slot.Block, slot.MaterialIndex);
                slot.Block.SetFloat(SkinWetnessId, wetness);
                slot.Block.SetFloat(SkinWarmthId, warmth);
                slot.Renderer.SetPropertyBlock(slot.Block, slot.MaterialIndex);
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < skinSlots.Count; i++)
            {
                SkinSlot slot = skinSlots[i];
                if (!slot.Renderer)
                    continue;

                slot.Renderer.GetPropertyBlock(slot.Block, slot.MaterialIndex);
                slot.Block.SetFloat(SkinWetnessId, 0f);
                slot.Block.SetFloat(SkinWarmthId, 0.62f);
                slot.Renderer.SetPropertyBlock(slot.Block, slot.MaterialIndex);
            }
        }
    }
}