using System;
using System.Text;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class PreviewLightingRig : IDisposable
    {
        private static readonly int PreviewEnvPropId = Shader.PropertyToID("_MasteryPreviewEnv");
        private static bool _loggedStockLights;

        private readonly GameObject _rigRoot;
        private readonly (Light Light, float BaseIntensity)[] _lights;

        public float Intensity { get; private set; }

        public PreviewLightingRig(
            Camera previewCamera,
            Transform previewRotator,
            GameObject previewRoot,
            GameObject stockLightsRoot,
            float initialIntensity)
        {
            if (previewCamera == null)
                return;

            LogStockLightsOnce(stockLightsRoot, previewCamera);

            int cullingMask = previewCamera.cullingMask != 0
                ? previewCamera.cullingMask
                : (previewRoot != null ? (1 << previewRoot.layer) : ~0);

            _rigRoot = new GameObject("MasteryCamo_StudioLightRig");
            Transform anchorParent = previewRotator != null && previewRotator.parent != null
                ? previewRotator.parent
                : previewCamera.transform.parent;
            if (anchorParent != null)
                _rigRoot.transform.SetParent(anchorParent, worldPositionStays: true);

            Vector3 weaponCenter = previewRotator != null
                ? previewRotator.position
                : (previewRoot != null
                    ? previewRoot.transform.position
                    : previewCamera.transform.position + previewCamera.transform.forward * 1.2f);

            Transform camTf = previewCamera.transform;
            Vector3 right = camTf.right;
            Vector3 up = camTf.up;
            Vector3 towardCam = -camTf.forward;

            // Steep/raking angles (69-110 deg off camera axis) keep matte surfaces from catching a flat frontal specular wash.
            Vector3 overheadPos = weaponCenter + (up * 0.90f + towardCam * 0.34f - right * 0.28f).normalized * 2.2f;
            Vector3 sidePos = weaponCenter + (-right * 0.88f + up * 0.32f + towardCam * 0.35f).normalized * 1.45f;
            Vector3 rimPos = weaponCenter + (right * 0.84f + up * 0.42f - towardCam * 0.34f).normalized * 1.45f;

            _lights = new[]
            {
                (CreateSpotLight(_rigRoot.transform, "DaylightOverhead", overheadPos, weaponCenter, up, 12.0f, 92f, new Color(1.00f, 0.97f, 0.92f), cullingMask), 2.20f),
                (CreateSpotLight(_rigRoot.transform, "SideGrazingSpot", sidePos, weaponCenter, up, 8.0f, 78f, new Color(1.00f, 0.96f, 0.90f), cullingMask), 1.00f),
                (CreateSpotLight(_rigRoot.transform, "SkyRimSpot", rimPos, weaponCenter, up, 8.0f, 82f, new Color(0.84f, 0.91f, 1.00f), cullingMask), 0.85f)
            };

            SetIntensity(initialIntensity);
        }

        public void SetIntensity(float intensity)
        {
            Intensity = Mathf.Clamp(intensity, 0f, 2.5f);
            Shader.SetGlobalFloat(PreviewEnvPropId, Intensity <= 0.001f ? 0f : Intensity);
            if (_rigRoot == null)
                return;

            if (Intensity <= 0.001f)
            {
                _rigRoot.SetActive(false);
                return;
            }

            _rigRoot.SetActive(true);
            if (_lights == null)
                return;

            for (int i = 0; i < _lights.Length; i++)
            {
                Light light = _lights[i].Light;
                if (light != null)
                    light.intensity = _lights[i].BaseIntensity * Intensity;
            }
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat(PreviewEnvPropId, 0f);
            if (_rigRoot != null)
                UnityEngine.Object.Destroy(_rigRoot);
        }

        private static Light CreateSpotLight(
            Transform parent,
            string name,
            Vector3 worldPos,
            Vector3 target,
            Vector3 up,
            float range,
            float spotAngle,
            Color color,
            int cullingMask)
        {
            var go = new GameObject(name);
            go.transform.position = worldPos;
            go.transform.LookAt(target, up);
            go.transform.SetParent(parent, worldPositionStays: true);

            Light light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = range;
            light.spotAngle = spotAngle;
            light.color = color;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = cullingMask;
            return light;
        }

        private static void LogStockLightsOnce(GameObject stockLightsRoot, Camera previewCamera)
        {
            if (_loggedStockLights)
                return;
            _loggedStockLights = true;

            string camPath = previewCamera != null ? previewCamera.actualRenderingPath.ToString() : "null";
            Plugin.Instance?.LogInfo(
                $"Graphics diag: colorSpace={QualitySettings.activeColorSpace}, lightsUseLinearIntensity={UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity}, previewRenderingPath={camPath}");

            if (stockLightsRoot == null)
            {
                Plugin.Instance?.LogInfo("Stock _weaponPreviewLights is null.");
                return;
            }

            Light[] lights = stockLightsRoot.GetComponentsInChildren<Light>(true);
            var sb = new StringBuilder();
            sb.Append($"Stock _weaponPreviewLights ({lights.Length} lights):");
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null)
                    continue;
                Vector3 p = l.transform.position;
                sb.Append($" [{l.name}: type={l.type}, int={l.intensity:0.##}, range={l.range:0.##}, angle={l.spotAngle:0.#}, pos=({p.x:0.##},{p.y:0.##},{p.z:0.##})]");
            }
            Plugin.Instance?.LogInfo(sb.ToString());
        }
    }
}
