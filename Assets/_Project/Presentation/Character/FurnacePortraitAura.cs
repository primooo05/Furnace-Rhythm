using FurnaceRhythm.Config;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>A race's optional ambient effect around its portrait: a few pooled motes whose motion depends on the effect.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FurnacePortraitAura : MonoBehaviour
    {
        [SerializeField] private Sprite moteSprite;
        [SerializeField, Range(4, 40)] private int moteCount = 18;
        [SerializeField] private Vector2 area = new Vector2(380f, 380f);

        private Image[] _motes;
        private Vector2[] _seeds;
        private FurnaceRaceVisualEffect _effect = FurnaceRaceVisualEffect.None;
        private Color _color = Color.white;
        private float _time;

        /// <summary>Configures the aura before the scene is saved by the editor builder.</summary>
        /// <param name="sprite">Mote sprite.</param>
        /// <param name="count">Number of motes.</param>
        /// <param name="size">Area the motes move in.</param>
        public void Configure(Sprite sprite, int count, Vector2 size)
        {
            moteSprite = sprite;
            moteCount = Mathf.Clamp(count, 4, 40);
            area = size;
        }

        /// <summary>Switches the effect.</summary>
        /// <param name="effect">The race's effect.</param>
        /// <param name="color">The race's accent colour.</param>
        public void SetEffect(FurnaceRaceVisualEffect effect, Color color)
        {
            EnsureMotes();
            _effect = effect;
            _color = color;
            bool visible = effect != FurnaceRaceVisualEffect.None;
            foreach (Image mote in _motes)
                mote.enabled = visible;
        }

        private void Awake()
        {
            EnsureMotes();
            SetEffect(_effect, _color);
        }

        private void EnsureMotes()
        {
            if (_motes != null)
                return;

            _motes = new Image[moteCount];
            _seeds = new Vector2[moteCount];
            for (int i = 0; i < moteCount; i++)
            {
                GameObject moteObject = new GameObject("Mote", typeof(RectTransform), typeof(Image));
                moteObject.hideFlags = HideFlags.DontSave;
                moteObject.transform.SetParent(transform, false);
                Image image = moteObject.GetComponent<Image>();
                image.sprite = moteSprite;
                image.raycastTarget = false;
                image.enabled = false;
                _motes[i] = image;
                // Golden-ratio spread keeps the motes evenly distributed without a random source.
                _seeds[i] = new Vector2((i * 0.618034f) % 1f, (i * 0.381966f + 0.17f) % 1f);
            }
        }

        private void Update()
        {
            if (_effect == FurnaceRaceVisualEffect.None || _motes == null)
                return;

            _time += Time.unscaledDeltaTime;
            for (int i = 0; i < _motes.Length; i++)
            {
                Vector2 seed = _seeds[i];
                float phase = (_time * Speed() + seed.y) % 1f;
                float x = (seed.x - 0.5f) * area.x;
                float y;
                float size;
                float alpha;
                switch (_effect)
                {
                    case FurnaceRaceVisualEffect.Frost:
                        // Slow downward drift with a sideways sway.
                        y = (0.5f - phase) * area.y;
                        x += Mathf.Sin((_time + i) * 1.3f) * 18f;
                        size = 6f + seed.y * 6f;
                        alpha = Mathf.Sin(phase * Mathf.PI) * 0.8f;
                        break;
                    case FurnaceRaceVisualEffect.Glints:
                        // Stationary twinkles.
                        y = (seed.y - 0.5f) * area.y;
                        size = 5f + Mathf.Abs(Mathf.Sin((_time * 2.2f) + i)) * 9f;
                        alpha = Mathf.Pow(Mathf.Abs(Mathf.Sin(_time * 1.7f + i * 1.9f)), 6f);
                        break;
                    case FurnaceRaceVisualEffect.Stardust:
                        // A slow orbit.
                        float angle = seed.x * Mathf.PI * 2f + _time * 0.25f;
                        float radius = area.x * (0.32f + seed.y * 0.2f);
                        x = Mathf.Cos(angle) * radius;
                        y = Mathf.Sin(angle) * radius;
                        size = 3f + seed.y * 5f;
                        alpha = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(_time * 3f + i));
                        break;
                    case FurnaceRaceVisualEffect.SpiritFlame:
                        // Tight, fast rising wisps near the centre.
                        x *= 0.55f;
                        x += Mathf.Sin((_time * 3f) + i) * 10f;
                        y = (phase - 0.5f) * area.y;
                        size = 10f * (1f - phase) + 4f;
                        alpha = (1f - phase) * 0.9f;
                        break;
                    default:
                        // Embers rise and fade.
                        y = (phase - 0.5f) * area.y;
                        x += Mathf.Sin((_time + i) * 2f) * 8f;
                        size = 5f + seed.y * 5f;
                        alpha = (1f - phase) * 0.85f;
                        break;
                }

                RectTransform rect = _motes[i].rectTransform;
                rect.anchoredPosition = new Vector2(x, y);
                rect.sizeDelta = new Vector2(size, size);
                Color color = _color;
                color.a = Mathf.Clamp01(alpha);
                _motes[i].color = color;
            }
        }

        private float Speed()
        {
            switch (_effect)
            {
                case FurnaceRaceVisualEffect.Frost: return 0.12f;
                case FurnaceRaceVisualEffect.SpiritFlame: return 0.55f;
                case FurnaceRaceVisualEffect.Embers: return 0.3f;
                default: return 0.2f;
            }
        }
    }
}
