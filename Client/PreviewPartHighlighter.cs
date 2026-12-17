using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MasteryCamo.Client
{
    public sealed class PreviewPartHighlighter : IDisposable
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");

        private Material _mat;
        private Mesh _bakedSkinnedMesh;
        private IReadOnlyList<Renderer> _renderers;

        public string ActiveSlotPath { get; private set; }

        public void SetHovered(string slotPath, IReadOnlyList<Renderer> renderers)
        {
            ActiveSlotPath = slotPath;
            _renderers = renderers;
        }

        public void Clear()
        {
            ActiveSlotPath = null;
            _renderers = null;
        }

        public void Render(Camera previewCamera)
        {
            if (previewCamera == null || _renderers == null || _renderers.Count == 0)
                return;

            if (!EnsureMaterial())
                return;

            float alpha = 0.28f + 0.12f * Mathf.Sin(Time.realtimeSinceStartup * 6.0f);
            _mat.SetColor(ColorId, new Color(1.0f, 0.72f, 0.14f, alpha));

            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;

                if (r is MeshRenderer)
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
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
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

        public void Dispose()
        {
            Clear();
            if (_mat != null)
            {
                UnityEngine.Object.Destroy(_mat);
                _mat = null;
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
            if (_mat.HasProperty(SrcBlendId)) _mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
            if (_mat.HasProperty(DstBlendId)) _mat.SetInt(DstBlendId, (int)BlendMode.OneMinusSrcAlpha);
            if (_mat.HasProperty(CullId)) _mat.SetInt(CullId, (int)CullMode.Off);
            if (_mat.HasProperty(ZWriteId)) _mat.SetInt(ZWriteId, 0);
            if (_mat.HasProperty(ZTestId)) _mat.SetInt(ZTestId, (int)CompareFunction.LessEqual);
            return true;
        }
    }
}
