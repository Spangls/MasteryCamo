using System;
using UnityEngine;

namespace MasteryCamo.Client
{
    public enum StickerSide
    {
        Left,
        Right,
        Top
    }

    public static class StickerPlacer
    {
        public static Matrix4x4 BuildProjectionMatrix(StickerSlotConfig slot, float aspectRatio)
        {
            if (slot == null)
                return Matrix4x4.identity;

            Vector3 anchorPos = new Vector3(slot.PosX, slot.PosY, slot.PosZ);
            Vector3 normalDir = new Vector3(slot.DirX, slot.DirY, slot.DirZ);
            Vector3 upHint = new Vector3(slot.UpX, slot.UpY, slot.UpZ);

            float effectiveDepth = slot.MirrorOppositeSide
                ? Mathf.Max(slot.Depth, 0.28f)
                : Mathf.Max(slot.Depth, 0.16f);

            return BuildProjectionMatrix(
                anchorPos,
                normalDir,
                upHint,
                slot.Scale,
                aspectRatio,
                slot.RotationDeg,
                effectiveDepth);
        }

        public static float ComputeAutoDepth(GameObject weaponRoot, Vector3 localNormal)
        {
            if (weaponRoot == null)
                return 0.24f;

            Transform rootTf = CamoMaterialManager.ResolveWeaponSpaceTransform(weaponRoot) ?? weaponRoot.transform;
            Bounds bounds = ComputeAggregateLocalBounds(weaponRoot, rootTf);
            Vector3 n = localNormal.sqrMagnitude > 1e-6f ? localNormal.normalized : Vector3.right;
            Vector3 absN = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            float span = 2.0f * Vector3.Dot(bounds.extents, absN);
            return Mathf.Clamp(span * 1.35f + 0.06f, 0.18f, 0.45f);
        }

        public static Matrix4x4 BuildProjectionMatrix(
            Vector3 anchorPos,
            Vector3 normalDir,
            Vector3 upHint,
            float scale,
            float aspectRatio,
            float rotationDeg,
            float depth)
        {
            Vector3 n = normalDir.sqrMagnitude > 1e-6f ? normalDir.normalized : Vector3.right;
            ComputeOrthonormalBasis(n, upHint, out Vector3 baseRight, out Vector3 baseUp);

            float rad = rotationDeg * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rad);
            float sinR = Mathf.Sin(rad);
            Vector3 rightAxis = baseRight * cosR + baseUp * sinR;
            Vector3 upAxis = -baseRight * sinR + baseUp * cosR;

            float halfH = Mathf.Clamp(scale * 0.5f, 0.002f, 0.5f);
            float halfW = halfH * Mathf.Clamp(aspectRatio, 0.2f, 5.0f);
            float safeDepth = Mathf.Clamp(depth, 0.004f, 0.50f);

            float invW = 1.0f / (2.0f * halfW);
            float invH = 1.0f / (2.0f * halfH);
            float invD = 1.0f / safeDepth;

            Vector3 rx = rightAxis * invW;
            Vector3 uy = upAxis * invH;
            Vector3 nz = n * invD;

            Matrix4x4 m = Matrix4x4.identity;
            m.SetRow(0, new Vector4(rx.x, rx.y, rx.z, -Vector3.Dot(anchorPos, rx) + 0.5f));
            m.SetRow(1, new Vector4(uy.x, uy.y, uy.z, -Vector3.Dot(anchorPos, uy) + 0.5f));
            m.SetRow(2, new Vector4(nz.x, nz.y, nz.z, -Vector3.Dot(anchorPos, nz)));
            m.SetRow(3, new Vector4(0f, 0f, 0f, 1f));
            return m;
        }

        public static void ComputeOrthonormalBasis(Vector3 normalDir, Vector3 upHint, out Vector3 rightAxis, out Vector3 upAxis)
        {
            Vector3 n = normalDir.sqrMagnitude > 1e-6f ? normalDir.normalized : Vector3.right;
            Vector3 hint = upHint.sqrMagnitude > 1e-6f ? upHint.normalized : Vector3.up;

            upAxis = hint - n * Vector3.Dot(hint, n);
            if (upAxis.sqrMagnitude < 1e-4f)
            {
                Vector3 alt = Mathf.Abs(Vector3.Dot(n, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;
                upAxis = alt - n * Vector3.Dot(alt, n);
            }
            upAxis.Normalize();

            // Viewer looks along -n with upAxis pointing up, so viewer's right is n x upAxis in Unity coordinates.
            rightAxis = Vector3.Cross(n, upAxis).normalized;
        }

        public static void ApplyNudge(StickerSlotConfig slot, float deltaHorizontal, float deltaVertical)
        {
            if (slot == null)
                return;

            Vector3 n = new Vector3(slot.DirX, slot.DirY, slot.DirZ);
            Vector3 upHint = new Vector3(slot.UpX, slot.UpY, slot.UpZ);
            ComputeOrthonormalBasis(n, upHint, out Vector3 rightAxis, out Vector3 upAxis);

            Vector3 pos = new Vector3(slot.PosX, slot.PosY, slot.PosZ);
            pos += rightAxis * deltaHorizontal + upAxis * deltaVertical;
            slot.PosX = pos.x;
            slot.PosY = pos.y;
            slot.PosZ = pos.z;
        }

        public static bool TryRaycastWeapon(
            GameObject weaponRoot,
            Camera previewCam,
            Vector2 guiMousePos,
            out Vector3 localHitPos,
            out Vector3 localHitNormal,
            out Vector3 localUpHint)
        {
            localHitPos = Vector3.zero;
            localHitNormal = Vector3.right;
            localUpHint = Vector3.up;

            if (weaponRoot == null || previewCam == null)
                return false;

            Vector3 screenPos = new Vector3(guiMousePos.x, Screen.height - guiMousePos.y, 0f);
            Ray worldRay = previewCam.ScreenPointToRay(screenPos);
            if (!TryRaycastRenderersWorld(weaponRoot, worldRay, onlyPaintable: false, out Vector3 hitWorld, out Vector3 hitWorldNormal, out _))
                return false;

            Transform rootTf = CamoMaterialManager.ResolveWeaponSpaceTransform(weaponRoot) ?? weaponRoot.transform;
            localHitPos = rootTf.InverseTransformPoint(hitWorld);
            localHitNormal = rootTf.InverseTransformDirection(hitWorldNormal).normalized;

            Vector3 camUpLocal = rootTf.InverseTransformDirection(previewCam.transform.up).normalized;
            ComputeOrthonormalBasis(localHitNormal, camUpLocal, out _, out localUpHint);
            return true;
        }

        public static bool TryRaycastRenderer(
            GameObject weaponRoot,
            Camera previewCam,
            Vector2 guiMousePos,
            out Renderer hitRenderer)
        {
            hitRenderer = null;
            if (weaponRoot == null || previewCam == null)
                return false;

            Vector3 screenPos = new Vector3(guiMousePos.x, Screen.height - guiMousePos.y, 0f);
            Ray worldRay = previewCam.ScreenPointToRay(screenPos);
            return TryRaycastRenderersWorld(weaponRoot, worldRay, onlyPaintable: true, out _, out _, out hitRenderer) && hitRenderer != null;
        }

        public static void ComputeSideSnap(
            PreviewSession session,
            StickerSide side,
            out Vector3 localPos,
            out Vector3 localNormal,
            out Vector3 localUpHint)
        {
            localPos = Vector3.zero;
            localNormal = Vector3.right;
            localUpHint = Vector3.up;

            if (session == null || session.PreviewRootObject == null)
                return;

            GameObject weaponRoot = session.PreviewRootObject;
            Transform rootTf = CamoMaterialManager.ResolveWeaponSpaceTransform(weaponRoot) ?? weaponRoot.transform;
            Bounds weaponLocalBounds = ComputeAggregateLocalBounds(weaponRoot, rootTf);

            Vector3 viewerDirLocal = session.WeaponViewerSideLocal;
            Vector3 upDirLocal = session.WeaponUpLocal;
            Vector3 barrelDirLocal = session.WeaponBarrelLocal;

            switch (side)
            {
                case StickerSide.Left:
                    localNormal = viewerDirLocal;
                    localUpHint = upDirLocal;
                    break;
                case StickerSide.Right:
                    localNormal = -viewerDirLocal;
                    localUpHint = upDirLocal;
                    break;
                case StickerSide.Top:
                    localNormal = upDirLocal;
                    localUpHint = barrelDirLocal;
                    break;
            }

            localNormal = localNormal.sqrMagnitude > 1e-6f ? localNormal.normalized : Vector3.right;
            ComputeOrthonormalBasis(localNormal, localUpHint, out _, out localUpHint);

            float rayOffset = weaponLocalBounds.extents.magnitude + 0.5f;
            Vector3 rayOriginLocal = weaponLocalBounds.center + localNormal * rayOffset;
            Ray worldRay = new Ray(
                rootTf.TransformPoint(rayOriginLocal),
                rootTf.TransformDirection(-localNormal).normalized);

            if (TryRaycastRenderersWorld(weaponRoot, worldRay, onlyPaintable: false, out Vector3 hitWorld, out _, out _))
            {
                localPos = rootTf.InverseTransformPoint(hitWorld);
            }
            else
            {
                localPos = weaponLocalBounds.center + localNormal * Vector3.Dot(weaponLocalBounds.extents, new Vector3(
                    Mathf.Abs(localNormal.x),
                    Mathf.Abs(localNormal.y),
                    Mathf.Abs(localNormal.z))) * 0.5f;
            }
        }

        private static bool TryRaycastRenderersWorld(
            GameObject weaponRoot,
            Ray worldRay,
            bool onlyPaintable,
            out Vector3 bestHitWorld,
            out Vector3 bestNormalWorld,
            out Renderer bestRenderer)
        {
            bestHitWorld = Vector3.zero;
            bestNormalWorld = -worldRay.direction;
            bestRenderer = null;

            Renderer[] renderers = weaponRoot.GetComponentsInChildren<Renderer>(false);
            if (renderers == null || renderers.Length == 0)
                return false;

            bool found = false;
            float bestWorldDist = float.MaxValue;
            Vector3 worldDir = worldRay.direction.normalized;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled)
                    continue;

                if (onlyPaintable && !CamoLayerClassifier.IsPaintableRenderer(r))
                    continue;

                if (!TryGetRendererLocalBounds(r, out Bounds localBounds))
                    continue;

                Matrix4x4 w2l = r.transform.worldToLocalMatrix;
                Vector3 lOrigin = w2l.MultiplyPoint3x4(worldRay.origin);
                Vector3 lDir = w2l.MultiplyVector(worldDir);
                float dirLen = lDir.magnitude;
                if (dirLen < 1e-6f)
                    continue;

                Ray localRay = new Ray(lOrigin, lDir / dirLen);
                if (!localBounds.IntersectRay(localRay, out float localDist) || localDist < 0f)
                    continue;

                Vector3 hitLocal = localRay.origin + localRay.direction * localDist;
                Vector3 hitWorld = r.transform.TransformPoint(hitLocal);
                float worldDist = Vector3.Dot(hitWorld - worldRay.origin, worldDir);
                if (worldDist < 0f || worldDist >= bestWorldDist)
                    continue;

                Vector3 faceNormalLocal = EstimateBoxFaceNormal(localBounds, hitLocal);
                Vector3 faceNormalWorld = r.transform.TransformDirection(faceNormalLocal).normalized;
                if (Vector3.Dot(faceNormalWorld, -worldDir) < 0.15f)
                    faceNormalWorld = -worldDir;

                bestWorldDist = worldDist;
                bestHitWorld = hitWorld;
                bestNormalWorld = faceNormalWorld;
                bestRenderer = r;
                found = true;
            }

            return found;
        }

        internal static bool TryGetRendererLocalBounds(Renderer r, out Bounds localBounds)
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

        private static Vector3 EstimateBoxFaceNormal(Bounds b, Vector3 localPoint)
        {
            Vector3 d = localPoint - b.center;
            Vector3 e = b.extents;
            float nx = Mathf.Abs(d.x) / Mathf.Max(e.x, 1e-5f);
            float ny = Mathf.Abs(d.y) / Mathf.Max(e.y, 1e-5f);
            float nz = Mathf.Abs(d.z) / Mathf.Max(e.z, 1e-5f);

            if (nx >= ny && nx >= nz)
                return new Vector3(d.x >= 0f ? 1f : -1f, 0f, 0f);
            if (ny >= nx && ny >= nz)
                return new Vector3(0f, d.y >= 0f ? 1f : -1f, 0f);
            return new Vector3(0f, 0f, d.z >= 0f ? 1f : -1f);
        }

        internal static Bounds ComputeAggregateLocalBounds(GameObject weaponRoot, Transform rootTf)
        {
            Renderer[] renderers = weaponRoot.GetComponentsInChildren<Renderer>(false);
            Bounds aggregate = new Bounds(Vector3.zero, Vector3.one * 0.1f);
            bool hasBounds = false;

            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !r.enabled || !TryGetRendererLocalBounds(r, out Bounds lb))
                        continue;

                    Matrix4x4 toRoot = rootTf.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Vector3 center = lb.center;
                    Vector3 ext = lb.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = toRoot.MultiplyPoint3x4(center + new Vector3(ext.x * sx, ext.y * sy, ext.z * sz));
                        if (!hasBounds)
                        {
                            aggregate = new Bounds(corner, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            aggregate.Encapsulate(corner);
                        }
                    }
                }
            }

            return aggregate;
        }
    }
}
