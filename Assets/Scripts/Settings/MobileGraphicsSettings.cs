using MAMO.Core;
using MAMO.Save;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MAMO.Settings
{
    /// <summary>
    /// Applies Low / Balanced / High URP settings optimized for mid-range Android 14 ARM64 devices.
    /// </summary>
    public sealed class MobileGraphicsSettings : MonoBehaviour
    {
        [Header("Optional URP Pipeline Assets (assigned by Editor Builder)")]
        [SerializeField] private UniversalRenderPipelineAsset lowUrpAsset;
        [SerializeField] private UniversalRenderPipelineAsset balancedUrpAsset;
        [SerializeField] private UniversalRenderPipelineAsset highUrpAsset;

        public GraphicsQualityPreset CurrentPreset { get; private set; } = GraphicsQualityPreset.Balanced;
        public GraphicsPresetProfile CurrentProfile => GraphicsPresetConfig.GetProfile(CurrentPreset);

        public static MobileGraphicsSettings Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;

            SaveData save = LocalSaveSystem.Current;
            ApplyPreset((GraphicsQualityPreset)save.graphicsPreset, saveToDisk: false);
            AudioListener.volume = save.masterVolume;
        }

        public void ConfigureUrpAssets(
            UniversalRenderPipelineAsset low,
            UniversalRenderPipelineAsset balanced,
            UniversalRenderPipelineAsset high)
        {
            lowUrpAsset = low;
            balancedUrpAsset = balanced;
            highUrpAsset = high;
        }

        public void ApplyPreset(GraphicsQualityPreset preset, bool saveToDisk = true)
        {
            CurrentPreset = preset;
            GraphicsPresetProfile profile = GraphicsPresetConfig.GetProfile(preset);

            // Switch QualityLevel if matching slots exist
            int qualityCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            int targetIndex = Mathf.Clamp((int)preset, 0, Mathf.Max(0, qualityCount - 1));
            if (qualityCount > 0)
            {
                QualitySettings.SetQualityLevel(targetIndex, applyExpensiveChanges: true);
            }

            UniversalRenderPipelineAsset selectedAsset = preset switch
            {
                GraphicsQualityPreset.Low => lowUrpAsset,
                GraphicsQualityPreset.High => highUrpAsset,
                _ => balancedUrpAsset
            };

            if (selectedAsset != null)
            {
                GraphicsSettings.renderPipelineAsset = selectedAsset;
                QualitySettings.renderPipeline = selectedAsset;
                selectedAsset.renderScale = profile.RenderScale;
                selectedAsset.shadowDistance = profile.ShadowDistance;
                selectedAsset.msaaSampleCount = profile.MsaaSamples;
            }
            else if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset activeUrp)
            {
                activeUrp.renderScale = profile.RenderScale;
                activeUrp.shadowDistance = profile.ShadowDistance;
                activeUrp.msaaSampleCount = profile.MsaaSamples;
            }

            QualitySettings.lodBias = profile.LodBias;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = profile.TargetFps;

            if (saveToDisk)
            {
                SaveData save = LocalSaveSystem.Current;
                save.graphicsPreset = (int)preset;
                save.targetFps = profile.TargetFps;
                LocalSaveSystem.Save(save);
            }
        }

        public void SetMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            AudioListener.volume = clamped;
            SaveData save = LocalSaveSystem.Current;
            save.masterVolume = clamped;
            LocalSaveSystem.Save(save);
        }

        public void SetAimSensitivity(float sensitivity)
        {
            float clamped = Mathf.Clamp(sensitivity, 0.25f, 3.0f);
            SaveData save = LocalSaveSystem.Current;
            save.aimSensitivity = clamped;
            LocalSaveSystem.Save(save);
        }

        public void SetInvertY(bool invert)
        {
            SaveData save = LocalSaveSystem.Current;
            save.invertY = invert;
            LocalSaveSystem.Save(save);
        }
    }
}
