using System;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class PreviewLightingRig : IDisposable
    {
        private readonly GameObject _rigRoot;
        private readonly (Light Light, float BaseIntensity)[] _lights;

        public float Intensity { get; private set; }

        public PreviewLightingRig(Camera previewCamera, GameObject previewRoot, float initialIntensity)
        {
            if (previewCamera == null)
                return;

            int cullingMask = previewCamera.cullingMask != 0
                ? previewCamera.cullingMask
                : (previewRoot != null ? (1 << previewRoot.layer) : ~0);

            _rigRoot = new GameObject("MasteryCamo_StudioLightRig");
            _rigRoot.transform.SetParent(previewCamera.transform, false);
            _rigRoot.transform.localPosition = Vector3.zero;
            _rigRoot.transform.localRotation = Quaternion.identity;
            _rigRoot.transform.localScale = Vector3.one;

            _lights = new[]
            {
                (CreateDirectionalLight(_rigRoot.transform, "KeyLight", Quaternion.Euler(28f, 24f, 0f), new Color(1.00f, 0.98f, 0.95f), cullingMask), 1.15f),
                (CreateDirectionalLight(_rigRoot.transform, "FillLight", Quaternion.Euler(14f, -42f, 0f), new Color(0.88f, 0.93f, 1.00f), cullingMask), 0.78f),
                (CreateDirectionalLight(_rigRoot.transform, "OverheadSoftbox", Quaternion.Euler(68f, 0f, 0f), new Color(0.97f, 0.99f, 1.00f), cullingMask), 0.72f),
                (CreateDirectionalLight(_rigRoot.transform, "UnderBounce", Quaternion.Euler(-32f, -15f, 0f), new Color(0.85f, 0.90f, 0.97f), cullingMask), 0.55f)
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

        private static Light CreateDirectionalLight(Transform parent, string name, Quaternion localRotation, Color color, int cullingMask)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = localRotation;
            go.transform.localScale = Vector3.one;

            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = cullingMask;
            return light;
        }
    }
}
