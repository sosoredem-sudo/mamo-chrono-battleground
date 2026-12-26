namespace MAMO.Core
{
    /// <summary>
    /// Mid-range Android 14 graphics presets tuned for URP ARM64 mobile GPUs.
    /// </summary>
    public readonly struct GraphicsPresetProfile
    {
        public GraphicsQualityPreset Preset { get; }
        public string DisplayName { get; }
        public float RenderScale { get; }
        public float ShadowDistance { get; }
        public int ShadowResolution { get; }
        public int MsaaSamples { get; }
        public float LodBias { get; }
        public int TargetFps { get; }
        public bool EnableSoftShadows { get; }
        public int ParticleBudget { get; }

        public GraphicsPresetProfile(
            GraphicsQualityPreset preset,
            string displayName,
            float renderScale,
            float shadowDistance,
            int shadowResolution,
            int msaaSamples,
            float lodBias,
            int targetFps,
            bool enableSoftShadows,
            int particleBudget)
        {
            Preset = preset;
            DisplayName = displayName;
            RenderScale = renderScale;
            ShadowDistance = shadowDistance;
            ShadowResolution = shadowResolution;
            MsaaSamples = msaaSamples;
            LodBias = lodBias;
            TargetFps = targetFps;
            EnableSoftShadows = enableSoftShadows;
            ParticleBudget = particleBudget;
        }
    }

    public static class GraphicsPresetConfig
    {
        public static GraphicsPresetProfile GetProfile(GraphicsQualityPreset preset)
        {
            return preset switch
            {
                GraphicsQualityPreset.Low => new GraphicsPresetProfile(
                    GraphicsQualityPreset.Low,
                    "Low (Battery Saver)",
                    renderScale: 0.72f,
                    shadowDistance: 20f,
                    shadowResolution: 512,
                    msaaSamples: 1,
                    lodBias: 0.70f,
                    targetFps: 30,
                    enableSoftShadows: false,
                    particleBudget: 24),
                GraphicsQualityPreset.High => new GraphicsPresetProfile(
                    GraphicsQualityPreset.High,
                    "High",
                    renderScale: 1.0f,
                    shadowDistance: 55f,
                    shadowResolution: 2048,
                    msaaSamples: 4,
                    lodBias: 1.35f,
                    targetFps: 60,
                    enableSoftShadows: true,
                    particleBudget: 96),
                _ => new GraphicsPresetProfile(
                    GraphicsQualityPreset.Balanced,
                    "Balanced (Recommended)",
                    renderScale: 0.88f,
                    shadowDistance: 36f,
                    shadowResolution: 1024,
                    msaaSamples: 2,
                    lodBias: 1.0f,
                    targetFps: 60,
                    enableSoftShadows: true,
                    particleBudget: 48)
            };
        }
    }
}
