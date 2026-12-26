using System;
using System.Collections.Generic;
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
        private readonly List<(Behaviour Component, bool OrigEnabled)> _stockEmitters = new List<(Behaviour, bool)>();

        private readonly AmbientMode _origAmbientMode;
        private readonly float _origAmbientIntensity;
        private readonly Color _origAmbientLight;
        private readonly Color _origAmbientSky;
        private readonly Color _origAmbientEquator;
        private readonly Color _origAmbientGround;

        private readonly GameObject _rigRoot;
        private readonly GameObject _studioGroup;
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
            CollectStockEmitters(stockLightsRoot, _stockEmitters);

            _origAmbientMode = RenderSettings.ambientMode;
            _origAmbientIntensity = RenderSettings.ambientIntensity;
            _origAmbientLight = RenderSettings.ambientLight;
            _origAmbientSky = RenderSettings.ambientSkyColor;
            _origAmbientEquator = RenderSettings.ambientEquatorColor;
            _origAmbientGround = RenderSettings.ambientGroundColor;

            int cullingMask = previewCamera != null && previewCamera.cullingMask != 0
                ? previewCamera.cullingMask
                : (previewRoot != null ? (1 << previewRoot.layer) : ~0);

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

            _studioGroup = BuildStudioLightsGroup(_rigRoot.transform, previewCamera, stockLightsRoot, weaponCenter, cullingMask, out bool usedSyntheticRig);
            Plugin.Instance?.LogInfo(
                $"PreviewLightingController: stockEmitters={_stockEmitters.Count}, " +
                $"studioRig={(usedSyntheticRig ? "synthetic-3pt" : "cloned-stock")}, cullingMask=0x{cullingMask:X}");

            SetMode(initialMode);
        }

        public void SetMode(PreviewLightingMode mode)
        {
            if (_disposed)
                return;

            CurrentMode = mode;

            bool useStudio = mode == PreviewLightingMode.Studio;
            if (_stockEmitters.Count > 0)
            {
                for (int i = 0; i < _stockEmitters.Count; i++)
                {
                    var entry = _stockEmitters[i];
                    if (entry.Component != null)
                        entry.Component.enabled = useStudio ? false : entry.OrigEnabled;
                }
            }
            else if (_stockLightsRoot != null)
            {
                _stockLightsRoot.SetActive(useStudio ? false : _origStockLightsActive);
            }

            if (_studioGroup != null)
                _studioGroup.SetActive(useStudio);

            if (useStudio)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientIntensity = 1.0f;
                RenderSettings.ambientSkyColor = new Color(0.28f, 0.30f, 0.35f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.14f, 0.15f, 0.18f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.08f, 1f);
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

            if (_stockEmitters.Count > 0)
            {
                for (int i = 0; i < _stockEmitters.Count; i++)
                {
                    var entry = _stockEmitters[i];
                    if (entry.Component != null)
                        entry.Component.enabled = entry.OrigEnabled;
                }
            }
            else if (_stockLightsRoot != null)
            {
                _stockLightsRoot.SetActive(_origStockLightsActive);
            }

            RestoreRenderSettings();

            if (_rigRoot != null)
                UnityEngine.Object.Destroy(_rigRoot);
        }

        private void RestoreRenderSettings()
        {
            RenderSettings.ambientMode = _origAmbientMode;
            RenderSettings.ambientIntensity = _origAmbientIntensity;
            RenderSettings.ambientLight = _origAmbientLight;
            RenderSettings.ambientSkyColor = _origAmbientSky;
            RenderSettings.ambientEquatorColor = _origAmbientEquator;
            RenderSettings.ambientGroundColor = _origAmbientGround;
        }

        private static void CollectStockEmitters(GameObject stockLightsRoot, List<(Behaviour Component, bool OrigEnabled)> target)
        {
            if (stockLightsRoot == null)
                return;

            var seen = new HashSet<int>();
            AddEmitters(stockLightsRoot.GetComponentsInChildren<Light>(true), seen, target);
            AddEmitters(stockLightsRoot.GetComponentsInChildren<BaseLight>(true), seen, target);
            AddEmitters(stockLightsRoot.GetComponentsInChildren<AnalyticSource>(true), seen, target);
        }

        private static void AddEmitters<T>(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> components, HashSet<int> seen, List<(Behaviour Component, bool OrigEnabled)> target) where T : Behaviour
        {
            if (components == null)
                return;

            for (int i = 0; i < components.Length; i++)
            {
                T c = components[i];
                if (c != null && seen.Add(c.GetInstanceID()))
                    target.Add((c, c.enabled));
            }
        }

        private static GameObject BuildStudioLightsGroup(
            Transform parent,
            Camera previewCamera,
            GameObject stockLightsRoot,
            Vector3 weaponCenter,
            int cullingMask,
            out bool usedSyntheticRig)
        {
            var group = new GameObject("StudioLights");
            group.transform.SetParent(parent, worldPositionStays: true);
            usedSyntheticRig = false;

            int clonedCount = 0;
            if (stockLightsRoot != null)
            {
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
                    clone.renderMode = LightRenderMode.ForcePixel;
                    clone.cullingMask = cullingMask;
                    clonedCount++;
                }
            }

            if (clonedCount == 0)
            {
                usedSyntheticRig = true;
                Transform camTf = previewCamera != null ? previewCamera.transform : null;
                Vector3 right = camTf != null ? camTf.right : Vector3.right;
                Vector3 up = camTf != null ? camTf.up : Vector3.up;
                Vector3 forward = camTf != null ? camTf.forward : Vector3.forward;

                AddDirectionalLight(group.transform, "Studio_Key", (right * 0.45f - up * 0.65f + forward * 0.60f).normalized, new Color(1.0f, 0.98f, 0.95f), 1.35f, cullingMask);
                AddDirectionalLight(group.transform, "Studio_Fill", (-right * 0.75f - up * 0.25f + forward * 0.55f).normalized, new Color(0.76f, 0.86f, 1.0f), 0.55f, cullingMask);
                AddDirectionalLight(group.transform, "Studio_Rim", (-right * 0.25f - up * 0.50f - forward * 0.80f).normalized, new Color(0.92f, 0.96f, 1.0f), 0.75f, cullingMask);
            }

            return group;
        }

        private static void AddDirectionalLight(Transform parent, string name, Vector3 direction, Color color, float intensity, int cullingMask)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: true);
            go.transform.rotation = Quaternion.LookRotation(direction);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = cullingMask;
        }
    }
}
