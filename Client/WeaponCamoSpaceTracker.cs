using System.Collections.Generic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public sealed class WeaponCamoSpaceTracker : MonoBehaviour
    {
        private static readonly int WeaponRootInvMatrixId = Shader.PropertyToID("_WeaponRootInvMatrix");

        private readonly HashSet<Material> _materials = new HashSet<Material>();
        private readonly List<Material> _staleScratch = new List<Material>();

        private Transform _spaceTransform;
        private WeaponPrefab _weaponPrefab;
        private Matrix4x4 _lastMatrix;
        private bool _hasLastMatrix;

        public void SetSpaceTransform(Transform target, WeaponPrefab weaponPrefab)
        {
            _spaceTransform = target;
            _weaponPrefab = weaponPrefab;
            _hasLastMatrix = false;
        }

        public void RegisterMaterial(Material mat)
        {
            if (mat == null)
                return;

            _materials.Add(mat);
            _hasLastMatrix = false;
        }

        public void UnregisterMaterial(Material mat)
        {
            if (mat != null)
                _materials.Remove(mat);
        }

        public void ClearAll()
        {
            _materials.Clear();
            _hasLastMatrix = false;
        }

        public void SyncNow(bool force = false)
        {
            if (_materials.Count == 0)
                return;

            Transform active = (_weaponPrefab != null && _weaponPrefab._localWeaponRoot != null)
                ? _weaponPrefab._localWeaponRoot
                : (_spaceTransform != null ? _spaceTransform : transform);

            if (active == null)
                return;

            Matrix4x4 inv = active.worldToLocalMatrix;
            if (!force && _hasLastMatrix && MatricesEqual(inv, _lastMatrix))
                return;

            _lastMatrix = inv;
            _hasLastMatrix = true;
            _staleScratch.Clear();

            foreach (Material mat in _materials)
            {
                if (mat == null)
                {
                    _staleScratch.Add(mat);
                    continue;
                }

                mat.SetMatrix(WeaponRootInvMatrixId, inv);
            }

            for (int i = 0; i < _staleScratch.Count; i++)
                _materials.Remove(_staleScratch[i]);
        }

        private void OnEnable()
        {
            Camera.onPreCull += OnCameraPreCull;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
        }

        private void LateUpdate()
        {
            SyncNow(false);
        }

        private void OnCameraPreCull(Camera cam)
        {
            SyncNow(false);
        }

        private static bool MatricesEqual(in Matrix4x4 a, in Matrix4x4 b)
        {
            const float eps = 1e-6f;
            return Mathf.Abs(a.m00 - b.m00) < eps && Mathf.Abs(a.m01 - b.m01) < eps &&
                   Mathf.Abs(a.m02 - b.m02) < eps && Mathf.Abs(a.m03 - b.m03) < eps &&
                   Mathf.Abs(a.m10 - b.m10) < eps && Mathf.Abs(a.m11 - b.m11) < eps &&
                   Mathf.Abs(a.m12 - b.m12) < eps && Mathf.Abs(a.m13 - b.m13) < eps &&
                   Mathf.Abs(a.m20 - b.m20) < eps && Mathf.Abs(a.m21 - b.m21) < eps &&
                   Mathf.Abs(a.m22 - b.m22) < eps && Mathf.Abs(a.m23 - b.m23) < eps;
        }
    }
}
