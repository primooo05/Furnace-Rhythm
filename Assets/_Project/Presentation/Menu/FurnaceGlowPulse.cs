using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Breathes and flickers a graphic's alpha and scale, like firelight. A slow sine gives the
    /// breathing; layered noise gives the irregular flicker of live coals.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceGlowPulse : MonoBehaviour
    {
        [SerializeField] private Graphic target;
        [SerializeField, Range(0f, 1f)] private float baseAlpha = 0.6f;
        [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.15f;
        [SerializeField, Min(0f)] private float pulseSpeed = 0.6f;
        [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.12f;
        [SerializeField, Min(0f)] private float flickerSpeed = 3f;
        [SerializeField, Range(0f, 0.3f)] private float scaleAmount = 0.03f;

        private float _seed;

        /// <summary>Configures the pulse before the scene is saved by the editor builder.</summary>
        /// <param name="graphic">Graphic to animate.</param>
        /// <param name="alpha">Average alpha.</param>
        /// <param name="pulse">Breathing alpha amplitude.</param>
        /// <param name="speed">Breathing cycles per second.</param>
        /// <param name="flicker">Flicker alpha amplitude.</param>
        /// <param name="scale">Scale amplitude.</param>
        public void Configure(Graphic graphic, float alpha, float pulse, float speed, float flicker, float scale)
        {
            target = graphic;
            baseAlpha = alpha;
            pulseAmount = pulse;
            pulseSpeed = speed;
            flickerAmount = flicker;
            scaleAmount = scale;
        }

        private void Awake()
        {
            if (target == null)
                target = GetComponent<Graphic>();
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            if (target == null)
                return;

            float time = Time.unscaledTime;
            float breathe = Mathf.Sin(time * pulseSpeed * 2f * Mathf.PI + _seed);
            float noise = (Mathf.PerlinNoise(time * flickerSpeed, _seed) - 0.5f) * 2f +
                          (Mathf.PerlinNoise(time * flickerSpeed * 2.7f, _seed + 17f) - 0.5f);
            Color color = target.color;
            color.a = Mathf.Clamp01(baseAlpha + breathe * pulseAmount + noise * flickerAmount);
            target.color = color;

            float scale = 1f + (breathe * 0.6f + noise * 0.4f) * scaleAmount;
            target.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
