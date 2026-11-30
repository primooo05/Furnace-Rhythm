using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Gently bobs and tilts a UI element, matching the gameplay billet's idle float.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FurnaceFloatMotion : MonoBehaviour
    {
        [SerializeField] private float amplitude = 8f;
        [SerializeField, Min(0f)] private float speed = 0.35f;
        [SerializeField] private float tiltDegrees = 0.6f;

        private RectTransform _rect;
        private Vector2 _rest;

        /// <summary>Configures the motion before the scene is saved by the editor builder.</summary>
        /// <param name="height">Bob height in reference pixels.</param>
        /// <param name="cyclesPerSecond">Bob speed.</param>
        /// <param name="tilt">Tilt amplitude in degrees.</param>
        public void Configure(float height, float cyclesPerSecond, float tilt)
        {
            amplitude = height;
            speed = cyclesPerSecond;
            tiltDegrees = tilt;
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _rest = _rect.anchoredPosition;
        }

        private void Update()
        {
            float phase = Time.unscaledTime * speed * 2f * Mathf.PI;
            _rect.anchoredPosition = _rest + new Vector2(0f, Mathf.Sin(phase) * amplitude);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * tiltDegrees);
        }
    }
}
