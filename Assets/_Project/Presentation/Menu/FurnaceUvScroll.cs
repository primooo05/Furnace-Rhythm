using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Scrolls a tiling RawImage, used for the moving hazard stripes inside the loading bar.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RawImage))]
    public sealed class FurnaceUvScroll : MonoBehaviour
    {
        [SerializeField] private Vector2 speed = new Vector2(-0.6f, 0f);
        [Tooltip("Reference pixels covered by one texture repeat.")]
        [SerializeField, Min(1f)] private float tileSize = 48f;

        private RawImage _image;
        private RectTransform _rect;
        private Vector2 _offset;

        /// <summary>Configures the scroll before the scene is saved by the editor builder.</summary>
        /// <param name="uvPerSecond">Scroll speed in texture repeats per second.</param>
        /// <param name="repeatSize">Reference pixels per repeat.</param>
        public void Configure(Vector2 uvPerSecond, float repeatSize)
        {
            speed = uvPerSecond;
            tileSize = Mathf.Max(1f, repeatSize);
        }

        private void Awake()
        {
            _image = GetComponent<RawImage>();
            _rect = (RectTransform)transform;
        }

        private void Update()
        {
            _offset += speed * Time.unscaledDeltaTime;
            _offset.x = Mathf.Repeat(_offset.x, 1f);
            _offset.y = Mathf.Repeat(_offset.y, 1f);
            Rect rect = _rect.rect;
            _image.uvRect = new Rect(_offset.x, _offset.y, rect.width / tileSize, rect.height / tileSize);
        }
    }
}
