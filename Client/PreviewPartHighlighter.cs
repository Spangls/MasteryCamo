using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MasteryCamo.Client
{
    public sealed class PreviewPartHighlighter : IDisposable
    {
        private sealed class PreviewPostRenderRelay : MonoBehaviour
        {
            public PreviewPostRenderRelay(IntPtr ptr) : base(ptr) { }

            private Camera _camera;
            public Action<Camera> Callback;

            private void Awake()
            {
                _camera = GetComponent<Camera>();
            }

            private void OnPostRender()
            {
                if (_camera != null)
                    Callback?.Invoke(_camera);
            }
        }

        private static readonly Color DefaultHighlightColor = new Color(1.0f, 0.72f, 0.14f, 1.0f);

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");

        private static readonly int[] BoxEdgePairs =
        {
            0, 1, 2, 3, 4, 5, 6, 7,
            0, 2, 1, 3, 4, 6, 5, 7,
            0, 4, 1, 5, 2, 6, 3, 7
        };

        private Material _mat;
        private Material _lineMat;
        private Mesh _bakedSkinnedMesh;
        private PreviewPostRenderRelay _relay;
        private GameObject _weaponRoot;
        private IReadOnlyList<Renderer> _renderers;
        private readonly Vector3[] _worldCorners = new Vector3[8];

        public string ActiveSlotPath { get; private set; }

        public PreviewPartHighlighter(Camera previewCamera)
        {
            if (previewCamera != null)
            {
                _relay = previewCamera.gameObject.AddComponent<PreviewPostRenderRelay>();
                _relay.Callback = RenderOutlinePostRender;
            }
        }

        public void SetHovered(string slotPath, IReadOnlyList<Renderer> renderers, GameObject weaponRoot)
        {
            ActiveSlotPath = slotPath;
            _renderers = renderers;
            _weaponRoot = weaponRoot;
        }

        public void Clear()
        {
            ActiveSlotPath = null;
            _renderers = null;
            _weaponRoot = null;
        }

        public void Render(Camera previewCamera)
        {
            if (previewCamera == null || _renderers == null || _renderers.Count == 0)
                return;

            if (!EnsureMaterial())
                return;

            Color baseCol = GetConfiguredColor();
            float alpha = 0.18f + 0.08f * Mathf.Sin(Time.realtimeSinceStartup * 6.0f);
            _mat.SetColor(ColorId, new Color(baseCol.r, baseCol.g, baseCol.b, alpha));

            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;

                SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(r);
                if (Il2CppCast.Is<MeshRenderer>(r))
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    Mesh mesh = mf != null ? mf.sharedMesh : null;
                    if (mesh == null)
                        continue;

                    int subCount = Mathf.Max(1, mesh.subMeshCount);
                    Matrix4x4 matrix = r.localToWorldMatrix;
                    int layer = r.gameObject.layer;
                    for (int sub = 0; sub < subCount; sub++)
                        Graphics.DrawMesh(mesh, matrix, _mat, layer, previewCamera, sub);
                }
                else if (smr != null && smr.sharedMesh != null)
                {
                    if (_bakedSkinnedMesh == null)
                        _bakedSkinnedMesh = new Mesh { name = "MasteryCamo_BakedHighlight" };

                    smr.BakeMesh(_bakedSkinnedMesh);
                    int subCount = Mathf.Max(1, _bakedSkinnedMesh.subMeshCount);
                    Matrix4x4 matrix = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    int layer = smr.gameObject.layer;
                    for (int sub = 0; sub < subCount; sub++)
                        Graphics.DrawMesh(_bakedSkinnedMesh, matrix, _mat, layer, previewCamera, sub);
                }
            }
        }

        private void RenderOutlinePostRender(Camera cam)
        {
            if (cam == null || _renderers == null || _renderers.Count == 0 || !EnsureLineMaterial())
                return;

            Transform spaceTf = CamoMaterialManager.ResolveWeaponSpaceTransform(_weaponRoot)
                ?? (_weaponRoot != null ? _weaponRoot.transform : null);
            if (spaceTf == null)
                return;

            if (!TryComputeSpaceBounds(spaceTf, out Bounds bounds))
                return;

            bounds.extents += Vector3.one * 0.002f;
            Vector3 c = bounds.center;
            Vector3 e = bounds.extents;

            for (int ix = 0; ix < 2; ix++)
            {
                float x = c.x + (ix == 0 ? -e.x : e.x);
                for (int iy = 0; iy < 2; iy++)
                {
                    float y = c.y + (iy == 0 ? -e.y : e.y);
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float z = c.z + (iz == 0 ? -e.z : e.z);
                        _worldCorners[(ix << 2) | (iy << 1) | iz] = spaceTf.TransformPoint(new Vector3(x, y, z));
                    }
                }
            }

            Color baseCol = GetConfiguredColor();
            Color wireCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.35f);
            Color cornerCol = new Color(baseCol.r, baseCol.g, baseCol.b, 0.95f);

            GL.PushMatrix();
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;
            _lineMat.SetPass(0);
            GL.Begin(GL.LINES);

            GL.Color(wireCol);
            for (int i = 0; i < BoxEdgePairs.Length; i += 2)
            {
                GL.Vertex(_worldCorners[BoxEdgePairs[i]]);
                GL.Vertex(_worldCorners[BoxEdgePairs[i + 1]]);
            }

            GL.Color(cornerCol);
            const float bracketFrac = 0.22f;
            for (int i = 0; i < BoxEdgePairs.Length; i += 2)
            {
                Vector3 a = _worldCorners[BoxEdgePairs[i]];
                Vector3 b = _worldCorners[BoxEdgePairs[i + 1]];
                GL.Vertex(a);
                GL.Vertex(Vector3.Lerp(a, b, bracketFrac));
                GL.Vertex(b);
                GL.Vertex(Vector3.Lerp(b, a, bracketFrac));
            }

            GL.End();
            GL.PopMatrix();
        }

        private bool TryComputeSpaceBounds(Transform spaceTf, out Bounds aggregate)
        {
            aggregate = default;
            bool hasBounds = false;
            Matrix4x4 worldToSpace = spaceTf.worldToLocalMatrix;

            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;

                if (!TryGetLocalMeshBounds(r, out Bounds lb))
                    continue;

                Matrix4x4 toSpace = worldToSpace * r.transform.localToWorldMatrix;
                Vector3 c = lb.center;
                Vector3 e = lb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pt = toSpace.MultiplyPoint3x4(new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz));
                    if (!hasBounds)
                    {
                        aggregate = new Bounds(pt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        aggregate.Encapsulate(pt);
                    }
                }
            }

            return hasBounds;
        }

        private static bool TryGetLocalMeshBounds(Renderer r, out Bounds localBounds)
        {
            SkinnedMeshRenderer smr = Il2CppCast.TryAs<SkinnedMeshRenderer>(r);
            if (Il2CppCast.Is<MeshRenderer>(r))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    localBounds = mf.sharedMesh.bounds;
                    return true;
                }
            }
            else if (smr != null && smr.sharedMesh != null)
            {
                localBounds = smr.sharedMesh.bounds;
                return true;
            }

            localBounds = default;
            return false;
        }

        private static Color GetConfiguredColor()
        {
            return Plugin.Instance?.PreviewHighlightColor?.Value ?? DefaultHighlightColor;
        }

        public void Dispose()
        {
            Clear();
            if (_relay != null)
            {
                UnityEngine.Object.Destroy(_relay);
                _relay = null;
            }
            if (_mat != null)
            {
                UnityEngine.Object.Destroy(_mat);
                _mat = null;
            }
            if (_lineMat != null)
            {
                UnityEngine.Object.Destroy(_lineMat);
                _lineMat = null;
            }
            if (_bakedSkinnedMesh != null)
            {
                UnityEngine.Object.Destroy(_bakedSkinnedMesh);
                _bakedSkinnedMesh = null;
            }
        }

        private bool EnsureMaterial()
        {
            if (_mat != null)
                return true;

            Shader shader = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return false;

            _mat = new Material(shader) { name = "MasteryCamo_HoverHighlight" };
            ConfigureOverlayMaterial(_mat, CompareFunction.LessEqual);
            return true;
        }

        private bool EnsureLineMaterial()
        {
            if (_lineMat != null)
                return true;

            Shader shader = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return false;

            _lineMat = new Material(shader) { name = "MasteryCamo_OutlineHighlight" };
            ConfigureOverlayMaterial(_lineMat, CompareFunction.Always);
            return true;
        }

        private static void ConfigureOverlayMaterial(Material mat, CompareFunction zTest)
        {
            if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty(CullId)) mat.SetInt(CullId, (int)CullMode.Off);
            if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 0);
            if (mat.HasProperty(ZTestId)) mat.SetInt(ZTestId, (int)zTest);
        }
    }
}
