using System;
using System.Text;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class PreviewLightingRig : IDisposable
    {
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

            // Close-range 6-lamp ring matching EFT's native local preview light scale without fake shader emission.
            _lights = new[]
            {
                (CreatePointLight(_rigRoot.transform, "TopMuzzleFill", weaponCenter + (-right * 0.42f + up * 0.48f + towardCam * 0.36f), 2.4f, new Color(1.00f, 0.97f, 0.93f), cullingMask), 1.15f),
                (CreatePointLight(_rigRoot.transform, "TopCenterFill", weaponCenter + (up * 0.56f + towardCam * 0.34f), 2.6f, new Color(0.98f, 0.99f, 1.00f), cullingMask), 1.25f),
                (CreatePointLight(_rigRoot.transform, "TopStockFill", weaponCenter + (right * 0.42f + up * 0.48f + towardCam * 0.36f), 2.4f, new Color(0.92f, 0.96f, 1.00f), cullingMask), 1.15f),
                (CreatePointLight(_rigRoot.transform, "SideLeftKey", weaponCenter + (-right * 0.62f + up * 0.08f + towardCam * 0.48f), 2.4f, new Color(1.00f, 0.96f, 0.91f), cullingMask), 0.90f),
                (CreatePointLight(_rigRoot.transform, "SideRightFill", weaponCenter + (right * 0.62f + up * 0.08f + towardCam * 0.48f), 2.4f, new Color(0.88f, 0.94f, 1.00f), cullingMask), 0.85f),
                (CreatePointLight(_rigRoot.transform, "BackRimLamp", weaponCenter + (up * 0.38f - towardCam * 0.52f), 2.6f, new Color(0.86f, 0.93f, 1.00f), cullingMask), 1.10f)
            };

            SetIntensity(initialIntensity);
        }

        public void SetIntensity(float intensity)
        {
            Intensity = Mathf.Clamp(intensity, 0f, 2.5f);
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
            if (_rigRoot != null)
                UnityEngine.Object.Destroy(_rigRoot);
        }

        private static Light CreatePointLight(
            Transform parent,
            string name,
            Vector3 worldPos,
            float range,
            Color color,
            int cullingMask)
        {
            var go = new GameObject(name);
            go.transform.position = worldPos;
            go.transform.SetParent(parent, worldPositionStays: true);

            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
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
