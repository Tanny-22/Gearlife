using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DivingInBangkok
{
    public sealed class DisplaySettingsApplier : MonoBehaviour
    {
        private static DisplaySettingsApplier instance;
        private UniversalRenderPipelineAsset runtime;
        private RenderPipelineAsset[] originalPipelines;
        private int originalQuality, originalVSync, originalFps, originalTextures, originalWidth, originalHeight;
        private FullScreenMode originalMode;
        private bool displayOverridden;
        private SettingsService.Data lastApplied;
        private readonly Dictionary<ScriptableRendererFeature, bool> aoStates = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        public static void Apply(SettingsService.Data data)
        {
            if (!instance)
                instance = new GameObject("Display Settings").AddComponent<DisplaySettingsApplier>();
            instance.ApplySettings(data);
        }

        public static int DefaultQuality => instance ? instance.originalQuality : QualitySettings.GetQualityLevel();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            originalQuality = QualitySettings.GetQualityLevel();
            originalPipelines = new RenderPipelineAsset[QualitySettings.names.Length];
            for (int i = 0; i < originalPipelines.Length; i++) originalPipelines[i] = QualitySettings.GetRenderPipelineAssetAt(i);
            originalVSync = QualitySettings.vSyncCount;
            originalFps = Application.targetFrameRate;
            originalTextures = QualitySettings.globalTextureMipmapLimit;
            originalWidth = Screen.width;
            originalHeight = Screen.height;
            originalMode = Screen.fullScreenMode;
        }

        private static List<ScriptableRendererFeature> AmbientOcclusion(RenderPipelineAsset asset)
        {
            var features = new List<ScriptableRendererFeature>();
            if (asset is not UniversalRenderPipelineAsset urp) return features;
            // Renderer data is shared by URP clones. Capture its settings before applying overrides.
            var rendererList = urp.rendererDataList.ToArray();
            foreach (var renderer in rendererList)
                if (renderer)
                    foreach (var feature in renderer.rendererFeatures)
                        if (feature && feature.GetType().Name == "ScreenSpaceAmbientOcclusion") features.Add(feature);
            return features;
        }

        public static RenderPipelineAsset BasePipeline(int quality)
        {
            var asset = instance ? instance.originalPipelines[quality] : QualitySettings.GetRenderPipelineAssetAt(quality);
            return asset ? asset : GraphicsSettings.defaultRenderPipeline;
        }

        public static bool SupportsAmbientOcclusion(int quality)
        {
            foreach (var item in AmbientOcclusion(BasePipeline(quality)))
                return true;
            return false;
        }

        private void ApplySettings(SettingsService.Data data)
        {
            if (lastApplied == data) return;
            lastApplied = data;
            int level = data.quality < 0 ? originalQuality : Mathf.Clamp(data.quality, 0, QualitySettings.names.Length - 1);
            RestoreRendererFeatures();
            if (runtime)
            {
                QualitySettings.renderPipeline = originalPipelines[QualitySettings.GetQualityLevel()];
                Destroy(runtime);
            }
            if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
            var baseAsset = BasePipeline(level);
            if (baseAsset is UniversalRenderPipelineAsset urp)
            {
                runtime = Instantiate(urp);
                runtime.name = urp.name + " (Options Runtime)";
                if (data.renderScale > 0) runtime.renderScale = Mathf.Clamp(data.renderScale, .6f, 1.2f);
                if (data.shadowDistance >= 0) runtime.shadowDistance = Mathf.Clamp(data.shadowDistance, 0f, 100f);
                foreach (var feature in AmbientOcclusion(runtime))
                {
                    aoStates[feature] = feature.isActive;
                    feature.SetActive(data.ambientOcclusion);
                }
                QualitySettings.renderPipeline = runtime;
            }

            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(data.textureLimit, 0, 3);
            QualitySettings.vSyncCount = data.vSync ? 1 : 0;
            Application.targetFrameRate = data.vSync ? -1 : data.fps;
            var displayMode = data.windowMode switch { 0 => FullScreenMode.ExclusiveFullScreen, 1 => FullScreenMode.FullScreenWindow, _ => FullScreenMode.Windowed };
            if (data.windowMode >= 0 || data.width > 0 || displayOverridden)
            {
                int width = data.width > 0 ? data.width : originalWidth;
                int height = data.height > 0 ? data.height : originalHeight;
                bool supported = false;
                foreach (var resolution in Screen.resolutions)
                    if (resolution.width == width && resolution.height == height) { supported = true; break; }
                if (!supported) { width = Screen.width; height = Screen.height; }
                Screen.SetResolution(width, height, data.windowMode < 0 ? originalMode : displayMode);
                displayOverridden = data.windowMode >= 0 || data.width > 0;
            }
        }

        private void RestoreRendererFeatures()
        {
            foreach (var entry in aoStates)
                if (entry.Key) entry.Key.SetActive(entry.Value);
            aoStates.Clear();
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            RestoreRendererFeatures();
            QualitySettings.renderPipeline = originalPipelines[QualitySettings.GetQualityLevel()];
            if (QualitySettings.GetQualityLevel() != originalQuality) QualitySettings.SetQualityLevel(originalQuality, true);
            QualitySettings.vSyncCount = originalVSync;
            Application.targetFrameRate = originalFps;
            QualitySettings.globalTextureMipmapLimit = originalTextures;
            if (runtime) Destroy(runtime);
            instance = null;
        }
    }
}
