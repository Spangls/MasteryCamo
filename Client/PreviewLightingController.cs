using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MasteryCamo.Client
{
    public enum PreviewLightingMode
    {
        Stock,
        Studio
    }

    public sealed class PreviewLightingController : IDisposable
    {
        private readonly GameObject _stockLightsRoot;
        private readonly bool _origStockLightsActive;

        private readonly AmbientMode _origAmbientMode;
        private readonly float _origAmbientIntensity;
        private readonly Color _origAmbientLight;
        private readonly Color _origAmbientSky;
        private readonly Color _origAmbientEquator;
        private readonly Color _origAmbientGround;
        private readonly DefaultReflectionMode _origDefaultReflMode;
        private readonly Texture _origCustomRefl;
        private readonly float _origReflIntensity;

        private readonly GameObject _rigRoot;
        private readonly GameObject _studioGroup;
        private readonly Cubemap _studioCubemap;
        private bool _disposed;

        public PreviewLightingMode CurrentMode { get; private set; }

        public PreviewLightingController(
            Camera previewCamera,
            Transform previewRotator,
            GameObject previewRoot,
            GameObject stockLightsRoot,
            PreviewLightingMode initialMode)
        {
            _stockLightsRoot = stockLightsRoot;
            _origStockLightsActive = stockLightsRoot != null && stockLightsRoot.activeSelf;

            _origAmbientMode = RenderSettings.ambientMode;
            _origAmbientIntensity = RenderSettings.ambientIntensity;
            _origAmbientLight = RenderSettings.ambientLight;
            _origAmbientSky = RenderSettings.ambientSkyColor;
            _origAmbientEquator = RenderSettings.ambientEquatorColor;
            _origAmbientGround = RenderSettings.ambientGroundColor;
            _origDefaultReflMode = RenderSettings.defaultReflectionMode;
            _origCustomRefl = RenderSettings.customReflectionTexture;
            _origReflIntensity = RenderSettings.reflectionIntensity;

            int cullingMask = previewRoot != null
                ? (1 << previewRoot.layer)
                : (previewCamera != null && previewCamera.cullingMask != 0 ? previewCamera.cullingMask : ~0);

            Vector3 weaponCenter = previewRotator != null
                ? previewRotator.position
                : (previewRoot != null
                    ? previewRoot.transform.position
                    : (previewCamera != null ? previewCamera.transform.position + previewCamera.transform.forward * 1.2f : Vector3.zero));

            _rigRoot = new GameObject("MasteryCamo_PreviewLightRig");
            Transform anchorParent = previewRotator != null && previewRotator.parent != null
                ? previewRotator.parent
                : (previewCamera != null ? previewCamera.transform.parent : null);
            if (anchorParent != null)
                _rigRoot.transform.SetParent(anchorParent, worldPositionStays: true);

            _studioGroup = BuildStudioLightsGroup(_rigRoot.transform, stockLightsRoot, weaponCenter, cullingMask);
            _studioCubemap = CreateStudioCubemap(64);

            SetMode(initialMode);
        }

        public void SetMode(PreviewLightingMode mode)
        {
            if (_disposed)
                return;

            CurrentMode = mode;

            bool useStudio = mode == PreviewLightingMode.Studio;
            if (_stockLightsRoot != null)
                _stockLightsRoot.SetActive(useStudio ? false : _origStockLightsActive);
            if (_studioGroup != null)
                _studioGroup.SetActive(useStudio);

            if (useStudio)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = _studioCubemap;
                RenderSettings.reflectionIntensity = 0.65f;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientIntensity = 1.0f;
                RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.025f, 1.0f);
            }
            else
            {
                RestoreRenderSettings();
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            if (_stockLightsRoot != null)
                _stockLightsRoot.SetActive(_origStockLightsActive);
            RestoreRenderSettings();

            if (_rigRoot != null)
                UnityEngine.Object.Destroy(_rigRoot);
            if (_studioCubemap != null)
                UnityEngine.Object.Destroy(_studioCubemap);
        }

        private void RestoreRenderSettings()
        {
            RenderSettings.ambientMode = _origAmbientMode;
            RenderSettings.ambientIntensity = _origAmbientIntensity;
            RenderSettings.ambientLight = _origAmbientLight;
            RenderSettings.ambientSkyColor = _origAmbientSky;
            RenderSettings.ambientEquatorColor = _origAmbientEquator;
            RenderSettings.ambientGroundColor = _origAmbientGround;
            RenderSettings.defaultReflectionMode = _origDefaultReflMode;
            RenderSettings.customReflectionTexture = _origCustomRefl;
            RenderSettings.reflectionIntensity = _origReflIntensity;
        }

        private static GameObject BuildStudioLightsGroup(Transform parent, GameObject stockLightsRoot, Vector3 weaponCenter, int cullingMask)
        {
            var group = new GameObject("StudioLights");
            group.transform.SetParent(parent, worldPositionStays: true);

            if (stockLightsRoot == null)
                return group;

            Light[] stockLights = stockLightsRoot.GetComponentsInChildren<Light>(true);
            Vector3 sum = Vector3.zero;
            int pointCount = 0;
            for (int i = 0; i < stockLights.Length; i++)
            {
                Light l = stockLights[i];
                if (l != null && l.type != LightType.Directional)
                {
                    sum += l.transform.position;
                    pointCount++;
                }
            }
            Vector3 lightsCenter = pointCount > 0 ? sum / pointCount : Vector3.zero;

            for (int i = 0; i < stockLights.Length; i++)
            {
                Light orig = stockLights[i];
                if (orig == null || !orig.enabled || !orig.gameObject.activeInHierarchy)
                    continue;

                var go = new GameObject("Studio_" + orig.name);
                go.transform.SetParent(group.transform, worldPositionStays: true);
                if (orig.type == LightType.Directional)
                {
                    go.transform.position = weaponCenter;
                    go.transform.rotation = orig.transform.rotation;
                }
                else
                {
                    go.transform.position = weaponCenter + (orig.transform.position - lightsCenter) * 1.45f;
                    go.transform.rotation = orig.transform.rotation;
                }

                Light clone = go.AddComponent<Light>();
                clone.type = orig.type;
                clone.intensity = orig.type == LightType.Directional ? orig.intensity * 0.75f : orig.intensity * 0.58f;
                clone.color = orig.color;
                clone.range = orig.type == LightType.Directional ? orig.range : orig.range * 1.55f;
                clone.spotAngle = orig.spotAngle;
                clone.shadows = orig.shadows;
                clone.shadowStrength = orig.shadowStrength;
                clone.renderMode = orig.renderMode;
                clone.cullingMask = cullingMask;
            }

            return group;
        }

        private static Cubemap CreateStudioCubemap(int size)
        {
            Vector3 warmDir = new Vector3(0.78f, 0.30f, 0.54f).normalized;
            Vector3 coolDir = new Vector3(-0.78f, 0.25f, -0.56f).normalized;
            return BuildProceduralCubemap(size, d =>
            {
                float y = d.y;
                Color c = Color.Lerp(new Color(0.03f, 0.03f, 0.04f), new Color(0.09f, 0.10f, 0.12f), SmoothStep(-0.6f, 0.4f, y));
                float topStrip = SmoothStep(0.72f, 0.92f, y) * SmoothStep(0.55f, 0.08f, Mathf.Abs(d.z));
                c += new Color(0.95f, 0.96f, 1.0f) * (topStrip * 0.92f);
                float warmPanel = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, warmDir)), 7.0f);
                float coolPanel = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, coolDir)), 7.0f);
                c += new Color(1.0f, 0.92f, 0.80f) * (warmPanel * 0.68f);
                c += new Color(0.72f, 0.84f, 1.0f) * (coolPanel * 0.58f);
                float horizon = Mathf.Exp(-Mathf.Abs(y) * 7.0f) * 0.12f;
                c += new Color(0.28f, 0.30f, 0.34f) * horizon;
                return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
            });
        }

        private static Cubemap BuildProceduralCubemap(int size, Func<Vector3, Color> sample)
        {
            var cube = new Cubemap(size, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];

            for (int f = 0; f < 6; f++)
            {
                var face = (CubemapFace)f;
                for (int y = 0; y < size; y++)
                {
                    float v = 1f - (y + 0.5f) / size * 2f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        Vector3 dir;
                        switch (face)
                        {
                            case CubemapFace.PositiveX: dir = new Vector3(1f, v, -u); break;
                            case CubemapFace.NegativeX: dir = new Vector3(-1f, v, u); break;
                            case CubemapFace.PositiveY: dir = new Vector3(u, 1f, -v); break;
                            case CubemapFace.NegativeY: dir = new Vector3(u, -1f, v); break;
                            case CubemapFace.PositiveZ: dir = new Vector3(u, v, 1f); break;
                            default: dir = new Vector3(-u, v, -1f); break;
                        }
                        pixels[y * size + x] = sample(dir.normalized);
                    }
                }
                cube.SetPixels(pixels, face);
            }

            cube.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return cube;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
