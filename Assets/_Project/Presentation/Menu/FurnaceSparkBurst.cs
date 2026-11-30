using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Occasional bursts of ballistic sparks, as if a hammer just struck the billet. Sparks are thin
    /// streaks aligned with their velocity, drawn from a small pooled set of images.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FurnaceSparkBurst : MonoBehaviour
    {
        [SerializeField] private Sprite sparkSprite;
        [SerializeField, Range(4, 64)] private int sparksPerBurst = 18;
        [SerializeField] private Vector2 intervalRange = new Vector2(2.2f, 4.5f);
        [SerializeField] private Vector2 speedRange = new Vector2(260f, 620f);
        [SerializeField] private float gravity = -900f;
        [SerializeField] private Vector2 lifetimeRange = new Vector2(0.35f, 0.8f);
        [SerializeField] private Color hotColor = new Color(1f, 0.93f, 0.7f, 1f);
        [SerializeField] private Color coolColor = new Color(0.9f, 0.45f, 0.2f, 0f);
        [Tooltip("Optional flash image pulsed with each burst.")]
        [SerializeField] private Graphic flash;

        private Spark[] _sparks;
        private float _nextBurst;
        private float _flash;

        private struct Spark
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
        }

        /// <summary>Configures the burst before the scene is saved by the editor builder.</summary>
        /// <param name="sprite">Spark sprite.</param>
        /// <param name="perBurst">Sparks per burst.</param>
        /// <param name="interval">Seconds between bursts.</param>
        /// <param name="flashGraphic">Optional flash pulsed with each burst.</param>
        public void Configure(Sprite sprite, int perBurst, Vector2 interval, Graphic flashGraphic)
        {
            sparkSprite = sprite;
            sparksPerBurst = Mathf.Clamp(perBurst, 4, 64);
            intervalRange = interval;
            flash = flashGraphic;
        }

        private void Awake()
        {
            _sparks = new Spark[sparksPerBurst];
            for (int i = 0; i < _sparks.Length; i++)
            {
                GameObject sparkObject = new GameObject("Spark", typeof(RectTransform), typeof(Image));
                sparkObject.hideFlags = HideFlags.DontSave;
                sparkObject.transform.SetParent(transform, false);
                Image image = sparkObject.GetComponent<Image>();
                image.sprite = sparkSprite;
                image.raycastTarget = false;
                image.enabled = false;
                _sparks[i].Rect = image.rectTransform;
                _sparks[i].Image = image;
                _sparks[i].Age = 1f;
                _sparks[i].Lifetime = 0f;
            }

            _nextBurst = Time.unscaledTime + Random.Range(0.8f, intervalRange.y);
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            if (Time.unscaledTime >= _nextBurst)
            {
                Burst();
                _nextBurst = Time.unscaledTime + Random.Range(intervalRange.x, intervalRange.y);
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                ref Spark spark = ref _sparks[i];
                if (spark.Age >= spark.Lifetime)
                {
                    spark.Image.enabled = false;
                    continue;
                }

                spark.Age += deltaTime;
                spark.Velocity.y += gravity * deltaTime;
                spark.Position += spark.Velocity * deltaTime;
                float life = Mathf.Clamp01(spark.Age / spark.Lifetime);
                spark.Rect.anchoredPosition = spark.Position;
                float angle = Mathf.Atan2(spark.Velocity.y, spark.Velocity.x) * Mathf.Rad2Deg;
                spark.Rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                float length = Mathf.Lerp(26f, 8f, life);
                spark.Rect.sizeDelta = new Vector2(length, 3f);
                spark.Image.color = Color.Lerp(hotColor, coolColor, life);
            }

            if (flash != null)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, deltaTime * 4f);
                Color color = flash.color;
                color.a = _flash * 0.55f;
                flash.color = color;
            }
        }

        private void Burst()
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                ref Spark spark = ref _sparks[i];
                // Sparks spray up and outward from the strike point.
                float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float speed = Random.Range(speedRange.x, speedRange.y);
                spark.Position = new Vector2(Random.Range(-30f, 30f), 0f);
                spark.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                spark.Age = 0f;
                spark.Lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);
                spark.Image.enabled = true;
            }

            _flash = 1f;
        }
    }
}
