using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class VehicleMirror : MonoBehaviour
    {
        [SerializeField] private Camera mirrorCamera;
        [SerializeField] private Transform viewOrientation;
        [SerializeField] private RenderTexture textureTemplate;
        [SerializeField] private RawImage mirrorSurface;
        [SerializeField, Range(20f, 110f)] private float fieldOfView = 55f;
        [SerializeField] private Vector2Int resolution = new Vector2Int(320, 144);
        [SerializeField, Range(1f, 60f)] private float updatesPerSecond = 18f;
        [SerializeField, Min(0f)] private float startingDelay;
        [SerializeField] private bool mirrorEnabled = true;

        [SerializeField] private bool startActive = true;

        private bool feedActive;
        private RenderTexture output;
        private float nextFrame;

        public int RenderedFrames { get; private set; }

        private void Awake()
        {
            if (!mirrorCamera || !viewOrientation || !textureTemplate || !mirrorSurface)
            {
                Debug.LogError("Vehicle mirror references are incomplete.", this);
                enabled = false;
                return;
            }

            feedActive = startActive;
            mirrorCamera.enabled = false;
            mirrorSurface.uvRect = new Rect(1f, 0f, -1f, 1f);
            nextFrame = Time.unscaledTime + startingDelay;
        }

        private void LateUpdate()
        {
            bool visible = mirrorEnabled && feedActive;
            if (mirrorSurface.enabled != visible)
                mirrorSurface.enabled = visible;

            if (!visible || Time.timeScale <= 0f || Time.unscaledTime < nextFrame)
                return;

            RenderScheduledFrame();
        }

        public void SetFeedActive(bool active)
        {
            if (feedActive == active) return;

            feedActive = active;
            mirrorSurface.enabled = active && mirrorEnabled && isActiveAndEnabled;
            if (mirrorSurface.enabled && Time.timeScale > 0f)
                RenderScheduledFrame();
        }

        private void RenderScheduledFrame()
        {
            nextFrame = Time.unscaledTime + 1f / Mathf.Max(1f, updatesPerSecond);
            RenderFrame();
        }

        private void RenderFrame()
        {
            int width = Mathf.Clamp(resolution.x, 32, 1024);
            int height = Mathf.Clamp(resolution.y, 32, 1024);
            if (!output || output.width != width || output.height != height)
            {
                ReleaseTexture();
                var descriptor = textureTemplate.descriptor;
                descriptor.width = width;
                descriptor.height = height;
                output = new RenderTexture(descriptor)
                {
                    name = textureTemplate.name + " Instance",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                output.Create();
                mirrorCamera.targetTexture = output;
                mirrorCamera.aspect = (float)width / height;
                mirrorSurface.texture = output;
            }

            mirrorCamera.transform.SetPositionAndRotation(viewOrientation.position, viewOrientation.rotation);
            mirrorCamera.fieldOfView = fieldOfView;
            mirrorCamera.Render();
            RenderedFrames++;
        }

        private void OnDisable()
        {
            if (mirrorSurface) mirrorSurface.enabled = false;
            ReleaseTexture();
        }

        private void ReleaseTexture()
        {
            if (!output) return;
            mirrorCamera.targetTexture = textureTemplate;
            mirrorSurface.texture = textureTemplate;
            output.Release();
            Destroy(output);
            output = null;
        }
    }
}
