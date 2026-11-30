using FurnaceRhythm.Domain;
using NUnit.Framework;

namespace FurnaceRhythm.Tests
{
    /// <summary>Checks that player settings stay valid even when built from untrusted save data.</summary>
    public sealed class FurnaceSettingsTests
    {
        /// <summary>Checks that volumes are clamped into the 0..1 range.</summary>
        /// <param name="raw">Stored value.</param>
        /// <param name="expected">Value after validation.</param>
        [TestCase(-1f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(0.35f, 0.35f)]
        [TestCase(1f, 1f)]
        [TestCase(7.5f, 1f)]
        public void SanitizeVolume_ClampsToUnitRange(float raw, float expected)
        {
            Assert.That(FurnaceSettings.SanitizeVolume(raw), Is.EqualTo(expected));
        }

        /// <summary>Checks that non-finite volumes fall back to the default.</summary>
        /// <param name="raw">Corrupt stored value.</param>
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void SanitizeVolume_NonFinite_UsesDefault(float raw)
        {
            Assert.That(FurnaceSettings.SanitizeVolume(raw), Is.EqualTo(FurnaceSettings.DefaultVolume));
        }

        /// <summary>Checks that a partial or negative resolution is treated as no preference.</summary>
        /// <param name="width">Stored width.</param>
        /// <param name="height">Stored height.</param>
        [TestCase(0, 1080)]
        [TestCase(1920, 0)]
        [TestCase(-1920, 1080)]
        [TestCase(1920, -1)]
        public void Constructor_InvalidResolution_ClearsPreference(int width, int height)
        {
            FurnaceSettings settings = new FurnaceSettings(0.5f, 0.5f, 0.5f, true, width, height);

            Assert.That(settings.HasResolution, Is.False);
            Assert.That(settings.ResolutionWidth, Is.Zero);
            Assert.That(settings.ResolutionHeight, Is.Zero);
        }

        /// <summary>Checks that the With methods change only their own value.</summary>
        [Test]
        public void WithMethods_ChangeOnlyTheirValue()
        {
            FurnaceSettings original = new FurnaceSettings(0.1f, 0.2f, 0.3f, false, 1280, 720);

            FurnaceSettings changed = original.WithMusicVolume(0.9f);

            Assert.That(changed.MasterVolume, Is.EqualTo(0.1f));
            Assert.That(changed.MusicVolume, Is.EqualTo(0.9f));
            Assert.That(changed.EffectsVolume, Is.EqualTo(0.3f));
            Assert.That(changed.Fullscreen, Is.False);
            Assert.That(changed.ResolutionWidth, Is.EqualTo(1280));
            Assert.That(original.MusicVolume, Is.EqualTo(0.2f));
        }

        /// <summary>Checks that out-of-range values passed through With methods are still clamped.</summary>
        [Test]
        public void WithEffectsVolume_OutOfRange_IsClamped()
        {
            FurnaceSettings settings = FurnaceSettings.Default.WithEffectsVolume(3f);

            Assert.That(settings.EffectsVolume, Is.EqualTo(1f));
        }

        /// <summary>Checks the first-launch defaults.</summary>
        [Test]
        public void Default_IsFullscreenWithoutResolutionPreference()
        {
            FurnaceSettings settings = FurnaceSettings.Default;

            Assert.That(settings.Fullscreen, Is.True);
            Assert.That(settings.HasResolution, Is.False);
            Assert.That(settings.MasterVolume, Is.EqualTo(FurnaceSettings.DefaultVolume));
        }
    }
}
