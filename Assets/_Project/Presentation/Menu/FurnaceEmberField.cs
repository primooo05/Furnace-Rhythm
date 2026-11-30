using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Rising particles drawn as pooled uGUI images, used for embers and smoke. Screen-space overlay
    /// canvases cannot show ParticleSystems, and a small fixed pool keeps the cost predictable.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FurnaceEmberField : MonoBehaviour
    {
        [SerializeField] private Sprite particleSprite;
        [SerializeField, Range(1, 160)] private int count = 40;
        [SerializeField] private Color startColor = new Color(1f, 0.75f, 0.35f, 1f);
        [SerializeField] private Color endColor = new Color(0.79f, 0.42f, 0.44f, 0f);
        [SerializeField] private Vector2 lifetimeRange = new Vector2(2.5f, 5f);
        [Tooltip("Vertical rise speed range in reference pixels per second.")]
        [SerializeField] private Vector2 riseSpeedRange = new Vector2(40f, 120f);
        [SerializeField] private Vector2 sizeRange = new Vector2(4f, 10f);
        [Tooltip("Size multiplier reached at the end of each particle's life (smoke grows).")]
        [SerializeField, Min(0f)] private float endSizeMultiplier = 0.4f;
        [SerializeField, Min(0f)] private float swayAmplitude = 22f;
        [SerializeField, Min(0f)] private float swayFrequency = 0.8f;
        [Tooltip("Constant sideways drift, like a draft through the workshop.")]
        [SerializeField] private float drift = 8f;
        [Tooltip("Adds a slow twinkle so embers read as burning rather than flat dots.")]
        [SerializeField, Range(0f, 1f)] private float flicker = 0.35f;

        private RectTransform _area;
        private Particle[] _particles;

        private struct Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Origin;
            public float Age;
            public float Lifetime;
            public float Speed;
            public float Size;
            public float Phase;
        }

        /// <summary>Configures the field before the scene is saved by the editor builder.</summary>
        /// <param name="sprite">Particle sprite.</param>
        /// <param name="particleCount">Pool size.</param>
        /// <param name="colorStart">Color at birth.</param>
        /// <param name="colorEnd">Color at death.</param>
        /// <param name="lifetime">Lifetime range in seconds.</param>
        /// <param name="rise">Rise speed range.</param>
        /// <param name="size">Size range.</param>
        /// <param name="endSize">Size multiplier at death.</param>
        /// <param name="sway">Sway amplitude.</param>
        /// <param name="sideDrift">Sideways drift.</param>
        /// <param name="twinkle">Flicker amount.</param>
        public void Configure(Sprite sprite, int particleCount, Color colorStart, Color colorEnd, Vector2 lifetime, Vector2 rise,
            Vector2 size, float endSize, float sway, float sideDrift, float twinkle)
        {
            particleSprite = sprite;
            count = Mathf.Clamp(particleCount, 1, 160);
            startColor = colorStart;
            endColor = colorEnd;
            lifetimeRange = lifetime;
            riseSpeedRange = rise;
            sizeRange = size;
            endSizeMultiplier = endSize;
            swayAmplitude = sway;
            drift = sideDrift;
            flicker = twinkle;
        }

        private void Awake()
        {
            _area = (RectTransform)transform;
            _particles = new Particle[count];
            for (int i = 0; i < count; i++)
            {
                GameObject particleObject = new GameObject("Particle", typeof(RectTransform), typeof(Image));
                particleObject.hideFlags = HideFlags.DontSave;
                particleObject.transform.SetParent(transform, false);
                Image image = particleObject.GetComponent<Image>();
                image.sprite = particleSprite;
                image.raycastTarget = false;
                _particles[i].Rect = image.rectTransform;
                _particles[i].Image = image;
                Respawn(ref _particles[i]);
                // Pre-age the pool so the field starts full instead of all particles rising together.
                _particles[i].Age = Random.value * _particles[i].Lifetime;
            }
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;
            for (int i = 0; i < _particles.Length; i++)
            {
                ref Particle particle = ref _particles[i];
                particle.Age += deltaTime;
                if (particle.Age >= particle.Lifetime)
                    Respawn(ref particle);

                float life = particle.Age / particle.Lifetime;
                float sway = Mathf.Sin(time * swayFrequency * 2f * Mathf.PI + particle.Phase) * swayAmplitude * life;
                particle.Rect.anchoredPosition = particle.Origin +
                    new Vector2(sway + drift * particle.Age, particle.Speed * particle.Age);

                float size = particle.Size * Mathf.Lerp(1f, endSizeMultiplier, life);
                particle.Rect.sizeDelta = new Vector2(size, size);

                Color color = Color.Lerp(startColor, endColor, life);
                // Fade in quickly so particles never pop into view.
                float fadeIn = Mathf.Clamp01(particle.Age / 0.25f);
                float twinkle = 1f - flicker * (0.5f + 0.5f * Mathf.Sin(time * 9f + particle.Phase * 3f));
                color.a *= fadeIn * twinkle;
                particle.Image.color = color;
            }
        }

        private void Respawn(ref Particle particle)
        {
            Rect rect = _area.rect;
            particle.Origin = new Vector2(
                Random.Range(rect.xMin, rect.xMax),
                Random.Range(rect.yMin, rect.yMin + rect.height * 0.25f));
            particle.Age = 0f;
            particle.Lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);
            particle.Speed = Random.Range(riseSpeedRange.x, riseSpeedRange.y);
            particle.Size = Random.Range(sizeRange.x, sizeRange.y);
            particle.Phase = Random.value * Mathf.PI * 2f;
        }
    }
}
