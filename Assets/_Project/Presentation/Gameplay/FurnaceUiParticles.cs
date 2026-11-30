using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// A fixed pool of uGUI images used for one-shot bursts (sparks, embers, steam). Pooling keeps hits
    /// allocation-free, and the pool size caps how busy an effect can get.
    /// </summary>
    internal sealed class FurnaceUiParticles
    {
        /// <summary>Describes one burst.</summary>
        public struct Burst
        {
            /// <summary>Spawn point in the pool's local space.</summary>
            public Vector2 Origin;
            /// <summary>Random spawn offset radius.</summary>
            public Vector2 OriginJitter;
            /// <summary>Particles to spawn.</summary>
            public int Count;
            /// <summary>Center direction in degrees (0 = right, 90 = up).</summary>
            public float Angle;
            /// <summary>Total spread in degrees.</summary>
            public float Spread;
            /// <summary>Speed range in pixels per second.</summary>
            public Vector2 Speed;
            /// <summary>Vertical acceleration in pixels per second squared.</summary>
            public float Gravity;
            /// <summary>Velocity damping per second.</summary>
            public float Drag;
            /// <summary>Lifetime range in seconds.</summary>
            public Vector2 Lifetime;
            /// <summary>Base size range (width, uniform when not stretched).</summary>
            public Vector2 Size;
            /// <summary>Size multiplier at the end of life.</summary>
            public float EndScale;
            /// <summary>Length-to-thickness ratio; values above one stretch the sprite's x axis along the velocity.</summary>
            public float Aspect;
            /// <summary>True to rotate each particle along its velocity.</summary>
            public bool AlignToVelocity;
            /// <summary>Color at spawn.</summary>
            public Color StartColor;
            /// <summary>Color at death.</summary>
            public Color EndColor;
        }

        private struct Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float Size;
            public float EndScale;
            public float Aspect;
            public float Gravity;
            public float Drag;
            public bool Align;
            public Color Start;
            public Color End;
        }

        private readonly Particle[] _particles;
        private int _next;

        /// <summary>Creates a pool of hidden particles.</summary>
        /// <param name="parent">Parent rect; positions are in its local space.</param>
        /// <param name="sprite">Particle sprite.</param>
        /// <param name="capacity">Maximum live particles.</param>
        public FurnaceUiParticles(RectTransform parent, Sprite sprite, int capacity)
        {
            _particles = new Particle[Mathf.Max(1, capacity)];
            for (int i = 0; i < _particles.Length; i++)
            {
                Image image = FurnaceUi.Image(parent, "Particle", sprite, Color.clear);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                image.enabled = false;
                _particles[i].Rect = image.rectTransform;
                _particles[i].Image = image;
                _particles[i].Age = _particles[i].Lifetime = 1f;
            }
        }

        /// <summary>Spawns a burst, recycling the oldest particles when the pool is full.</summary>
        /// <param name="burst">Burst description.</param>
        public void Emit(Burst burst)
        {
            for (int n = 0; n < burst.Count; n++)
            {
                ref Particle p = ref _particles[_next];
                _next = (_next + 1) % _particles.Length;

                float angle = (burst.Angle + Random.Range(-0.5f, 0.5f) * burst.Spread) * Mathf.Deg2Rad;
                float speed = Random.Range(burst.Speed.x, burst.Speed.y);
                p.Position = burst.Origin + new Vector2(Random.Range(-1f, 1f) * burst.OriginJitter.x, Random.Range(-1f, 1f) * burst.OriginJitter.y);
                p.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.Age = 0f;
                p.Lifetime = Mathf.Max(0.05f, Random.Range(burst.Lifetime.x, burst.Lifetime.y));
                p.Size = Random.Range(burst.Size.x, burst.Size.y);
                p.EndScale = burst.EndScale;
                p.Aspect = burst.Aspect <= 0f ? 1f : burst.Aspect;
                p.Gravity = burst.Gravity;
                p.Drag = burst.Drag;
                p.Align = burst.AlignToVelocity;
                p.Start = burst.StartColor;
                p.End = burst.EndColor;
                p.Image.enabled = true;
                p.Rect.SetAsLastSibling();
                Apply(ref p);
            }
        }

        /// <summary>Advances every live particle.</summary>
        /// <param name="deltaTime">Unscaled frame time.</param>
        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                ref Particle p = ref _particles[i];
                if (p.Age >= p.Lifetime)
                    continue;

                p.Age += deltaTime;
                if (p.Age >= p.Lifetime)
                {
                    p.Image.enabled = false;
                    continue;
                }

                p.Velocity.y += p.Gravity * deltaTime;
                p.Velocity *= Mathf.Max(0f, 1f - p.Drag * deltaTime);
                p.Position += p.Velocity * deltaTime;
                Apply(ref p);
            }
        }

        /// <summary>Hides every particle immediately.</summary>
        public void Clear()
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i].Age = _particles[i].Lifetime;
                _particles[i].Image.enabled = false;
            }
        }

        private static void Apply(ref Particle p)
        {
            float life = p.Age / p.Lifetime;
            float size = p.Size * Mathf.Lerp(1f, p.EndScale, life);
            p.Rect.anchoredPosition = p.Position;
            p.Rect.sizeDelta = new Vector2(size * p.Aspect, size);
            if (p.Align && p.Velocity.sqrMagnitude > 1f)
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.Velocity.y, p.Velocity.x) * Mathf.Rad2Deg);
            Color color = Color.Lerp(p.Start, p.End, life);
            // A short fade-in keeps large soft particles (steam) from popping.
            color.a *= Mathf.Clamp01(p.Age / 0.04f);
            p.Image.color = color;
        }
    }
}
