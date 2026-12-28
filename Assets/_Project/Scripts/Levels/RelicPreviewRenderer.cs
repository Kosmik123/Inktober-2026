using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Renders 3D relic prefabs to offscreen textures for the level select UI:
    /// one-shot snapshots for completed tiles and a single live spinning preview on hover.
    /// </summary>
    public class RelicPreviewRenderer : MonoBehaviour
    {
        [SerializeField]
        private Vector3 previewOrigin = new Vector3(0f, -500f, 0f);

        [SerializeField]
        private Vector3 defaultAngles = new Vector3(18f, 25f, 0f);

        [SerializeField, Min(16)]
        private int snapshotSize = 128;

        [SerializeField, Min(16)]
        private int liveSize = 192;

        [SerializeField, Min(10f)]
        private float fieldOfView = 30f;

        [SerializeField, Min(0.5f)]
        private float framingPadding = 1.25f;

        [SerializeField]
        private float spinSpeed = 75f;

        private readonly Dictionary<GameObject, RenderTexture> snapshots = new Dictionary<GameObject, RenderTexture>();
        private readonly Dictionary<GameObject, Quaternion> savedRotations = new Dictionary<GameObject, Quaternion>();

        private GameObject previewRig;
        private Transform previewPivot;
        private Camera previewCamera;
        private RenderTexture liveTexture;
        private GameObject liveInstance;
        private GameObject livePrefab;

        public RenderTexture GetSnapshot(GameObject relicPrefab)
        {
            if (relicPrefab == null)
                return null;

            if (snapshots.TryGetValue(relicPrefab, out var cached) && cached)
                return cached;

            EnsureRig();
            var instance = CreateFramedPreviewInstance(relicPrefab, GetSavedRotation(relicPrefab));

            var texture = CreateRenderTexture(snapshotSize);
            previewCamera.targetTexture = texture;
            previewCamera.Render();
            previewCamera.targetTexture = null;

            instance.SetActive(false);
            Destroy(instance);
            snapshots[relicPrefab] = texture;
            return texture;
        }

        public RenderTexture StartLivePreview(GameObject relicPrefab)
        {
            StopLivePreview();
            if (relicPrefab == null)
                return null;

            EnsureRig();
            if (liveTexture == null)
                liveTexture = CreateRenderTexture(liveSize);

            livePrefab = relicPrefab;
            liveInstance = CreateFramedPreviewInstance(relicPrefab, GetSavedRotation(relicPrefab));

            previewCamera.targetTexture = liveTexture;
            previewCamera.Render();
            previewCamera.enabled = true;
            return liveTexture;
        }

        public void StopLivePreview()
        {
            if (liveInstance && livePrefab && previewCamera && previewPivot)
            {
                savedRotations[livePrefab] = previewPivot.rotation;
                var snapshot = GetOrCreateSnapshotTexture(livePrefab);
                previewCamera.enabled = false;
                previewCamera.targetTexture = snapshot;
                previewCamera.Render();
                previewCamera.targetTexture = null;
            }
            else if (previewCamera)
            {
                previewCamera.enabled = false;
                previewCamera.targetTexture = null;
            }

            if (liveInstance)
            {
                liveInstance.SetActive(false);
                Destroy(liveInstance);
                liveInstance = null;
            }

            livePrefab = null;
        }

        private void Update()
        {
            if (liveInstance == null || previewPivot == null)
                return;

            previewPivot.Rotate(0f, spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }

        private void EnsureRig()
        {
            if (previewPivot)
                return;

            // Keep the 3D preview rig unparented in world space so UI Canvas layout/scaling never shifts it.
            previewRig = new GameObject("RelicPreviewRig");
            previewRig.transform.position = previewOrigin;

            var pivotObject = new GameObject("RelicPreviewPivot");
            pivotObject.transform.SetParent(previewRig.transform, false);
            previewPivot = pivotObject.transform;

            var cameraObject = new GameObject("RelicPreviewCamera");
            cameraObject.transform.SetParent(previewRig.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.fieldOfView = fieldOfView;
            previewCamera.nearClipPlane = 0.05f;
            previewCamera.farClipPlane = 20f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
        }

        private Quaternion GetSavedRotation(GameObject relicPrefab)
        {
            return savedRotations.TryGetValue(relicPrefab, out var rotation)
                ? rotation
                : Quaternion.Euler(defaultAngles);
        }

        private RenderTexture GetOrCreateSnapshotTexture(GameObject relicPrefab)
        {
            if (snapshots.TryGetValue(relicPrefab, out var existing) && existing)
                return existing;

            var texture = CreateRenderTexture(snapshotSize);
            snapshots[relicPrefab] = texture;
            return texture;
        }

        private GameObject CreateFramedPreviewInstance(GameObject relicPrefab, Quaternion targetRotation)
        {
            previewPivot.rotation = Quaternion.Euler(defaultAngles);
            var instance = Instantiate(relicPrefab, previewPivot);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            var colliders = instance.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            var rotators = instance.GetComponentsInChildren<RelicRotation>();
            for (int i = 0; i < rotators.Length; i++)
                rotators[i].enabled = false;

            FrameCamera(instance);
            previewPivot.rotation = targetRotation;
            return instance;
        }

        private void FrameCamera(GameObject instance)
        {
            var bounds = CalculateBounds(instance);
            var offset = bounds.center - previewPivot.position;
            instance.transform.position -= offset;

            float radius = Mathf.Max(0.1f, bounds.extents.magnitude);
            float halfFovRad = fieldOfView * 0.5f * Mathf.Deg2Rad;
            float distance = (radius / Mathf.Sin(halfFovRad)) * framingPadding;

            previewCamera.transform.position = previewOrigin - Vector3.forward * distance;
            previewCamera.transform.LookAt(previewOrigin);
        }

        private Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(previewOrigin, Vector3.one);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            return bounds;
        }

        private static RenderTexture CreateRenderTexture(int size)
        {
            var texture = new RenderTexture(size, size, 16, RenderTextureFormat.Default);
            texture.Create();
            return texture;
        }

        private void OnDisable()
        {
            StopLivePreview();
        }

        private void OnDestroy()
        {
            StopLivePreview();
            foreach (var texture in snapshots.Values)
            {
                if (texture == null)
                    continue;

                texture.Release();
                Destroy(texture);
            }
            snapshots.Clear();

            if (liveTexture)
            {
                liveTexture.Release();
                Destroy(liveTexture);
                liveTexture = null;
            }

            if (previewRig)
            {
                Destroy(previewRig);
                previewRig = null;
            }
        }
    }
}
