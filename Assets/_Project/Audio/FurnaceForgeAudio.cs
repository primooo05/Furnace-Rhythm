using System.Collections.Generic;
using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Audio
{
    /// <summary>
    /// Sound for the command-and-response forge (R-6.1: it only reacts to snapshots and cues).
    /// <para>
    /// Beat-locked sounds (count-in, metronome, the forge's demonstration and response) are scheduled ahead on the DSP
    /// clock with <see cref="AudioSource.PlayScheduled"/>, a short lookahead at a time. A beat whose time has already
    /// passed is skipped rather than played late, so a stall never produces a burst of catch-up sounds. Everything
    /// scheduled for a beat grid is stopped as soon as that grid is replaced (pause, restart, next workpiece).
    /// Press acknowledgements and judgments play immediately, with a voice limit.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceForgeAudio : MonoBehaviour
    {
        private const int _scheduledVoices = 12;
        private const int _immediateVoiceLimit = 4;
        private const float _immediateVoiceWindow = 0.08f;

        [Header("Action sounds (optional; synthesized when empty)")]
        [SerializeField] private AudioClip heatClip;
        [SerializeField] private AudioClip strikeClip;
        [SerializeField] private AudioClip turnClip;
        [SerializeField] private AudioClip quenchClip;

        [Header("Timing and result sounds (optional; synthesized when empty)")]
        [SerializeField] private AudioClip metronomeClip;
        [SerializeField] private AudioClip metronomeAccentClip;
        [SerializeField] private AudioClip perfectClip;
        [SerializeField] private AudioClip goodClip;
        [SerializeField] private AudioClip missClip;
        [SerializeField] private AudioClip wrongClip;
        [SerializeField] private AudioClip feverOnClip;
        [SerializeField] private AudioClip feverOffClip;
        [SerializeField] private AudioClip workpieceClip;
        [SerializeField] private AudioClip runCompleteClip;
        [SerializeField] private AudioClip revealClip;
        [SerializeField] private AudioClip ambienceClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float metronomeLevel = 0.32f;
        [SerializeField, Range(0f, 1f)] private float forgeLevel = 0.75f;
        [SerializeField, Range(0f, 1f)] private float pressLevel = 0.8f;
        [SerializeField, Range(0f, 1f)] private float judgmentLevel = 0.45f;
        [SerializeField, Range(0f, 1f)] private float stingerLevel = 0.7f;
        [SerializeField, Range(0f, 1f)] private float ambienceLevel = 0.15f;
        [Tooltip("How far ahead beat sounds are scheduled on the audio clock.")]
        [SerializeField, Range(0.05f, 0.5f)] private float lookaheadSeconds = 0.15f;

        private readonly AudioSource[] _voices = new AudioSource[_scheduledVoices];
        private readonly double[] _voiceEnds = new double[_scheduledVoices];
        private readonly Queue<float> _recentImmediate = new Queue<float>();
        private AudioClip[] _actionClips;
        private AudioSource _immediate;
        // Strikes play on their own source so the equipped hammer's pitch never changes any other sound.
        private AudioSource _strike;
        private AudioSource _ambience;
        private FurnaceForgeSnapshot _snapshot;
        private int _segment = int.MinValue;
        private long _nextBeat;
        private float _effectsVolume = 0.8f;

        private void Awake()
        {
            heatClip = heatClip != null ? heatClip : FurnaceGameplayClips.CreateHeatFlare();
            strikeClip = strikeClip != null ? strikeClip : FurnaceGameplayClips.CreateHammerStrike();
            turnClip = turnClip != null ? turnClip : FurnaceGameplayClips.CreateTurnScrape();
            quenchClip = quenchClip != null ? quenchClip : FurnaceGameplayClips.CreateQuenchHiss();
            metronomeClip = metronomeClip != null ? metronomeClip : FurnaceGameplayClips.CreateMetronome(false);
            metronomeAccentClip = metronomeAccentClip != null ? metronomeAccentClip : FurnaceGameplayClips.CreateMetronome(true);
            perfectClip = perfectClip != null ? perfectClip : FurnaceGameplayClips.CreatePerfectChime();
            goodClip = goodClip != null ? goodClip : FurnaceGameplayClips.CreateGoodChime();
            missClip = missClip != null ? missClip : FurnaceGameplayClips.CreateMissThud();
            wrongClip = wrongClip != null ? wrongClip : FurnaceGameplayClips.CreateWrongBuzz();
            feverOnClip = feverOnClip != null ? feverOnClip : FurnaceGameplayClips.CreateFeverStinger(true);
            feverOffClip = feverOffClip != null ? feverOffClip : FurnaceGameplayClips.CreateFeverStinger(false);
            workpieceClip = workpieceClip != null ? workpieceClip : FurnaceGameplayClips.CreateWorkpieceComplete();
            runCompleteClip = runCompleteClip != null ? runCompleteClip : FurnaceGameplayClips.CreateShiftComplete();
            revealClip = revealClip != null ? revealClip : FurnaceGameplayClips.CreateRevealShimmer();
            ambienceClip = ambienceClip != null ? ambienceClip : FurnaceSynthesizedClips.CreateFurnaceAmbience();
            _actionClips = new[] { heatClip, strikeClip, turnClip, quenchClip };

            for (int index = 0; index < _voices.Length; index++)
            {
                _voices[index] = gameObject.AddComponent<AudioSource>();
                _voices[index].playOnAwake = false;
            }

            _immediate = gameObject.AddComponent<AudioSource>();
            _immediate.playOnAwake = false;
            _strike = gameObject.AddComponent<AudioSource>();
            _strike.playOnAwake = false;
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.playOnAwake = false;
            _ambience.loop = true;
            _ambience.clip = ambienceClip;
        }

        private void OnEnable()
        {
            FurnaceForgeEventBus.SnapshotChanged += OnSnapshot;
            FurnaceForgeEventBus.CueRaised += OnCue;
        }

        private void OnDisable()
        {
            FurnaceForgeEventBus.SnapshotChanged -= OnSnapshot;
            FurnaceForgeEventBus.CueRaised -= OnCue;
            StopScheduled();
        }

        private void Start()
        {
            _ambience.Play();
        }

        private void OnSnapshot(FurnaceForgeSnapshot snapshot)
        {
            _snapshot = snapshot;
            if (_strike != null)
                _strike.pitch = Mathf.Clamp(snapshot.HammerPitch, 0.8f, 1.25f);
            AudioListener.volume = Mathf.Clamp01(snapshot.MasterVolume);
            _effectsVolume = Mathf.Clamp01(snapshot.EffectsVolume);
            _ambience.volume = ambienceLevel * Mathf.Clamp01(snapshot.MusicVolume);

            bool beatLocked = IsBeatLocked(snapshot);
            if (!beatLocked || snapshot.Segment != _segment)
            {
                StopScheduled();
                _segment = beatLocked ? snapshot.Segment : int.MinValue;
                _nextBeat = 0;
            }

            if (beatLocked)
                Schedule(snapshot);
        }

        private static bool IsBeatLocked(FurnaceForgeSnapshot snapshot)
        {
            switch (snapshot.View)
            {
                case FurnaceForgeView.CountIn:
                case FurnaceForgeView.Demonstration:
                case FurnaceForgeView.Command:
                case FurnaceForgeView.Response:
                    return true;
                case FurnaceForgeView.Calibration:
                    return snapshot.CalibrationRunning;
                default:
                    return false;
            }
        }

        private void Schedule(FurnaceForgeSnapshot snapshot)
        {
            double spb = snapshot.SecondsPerBeat;
            if (spb <= 0d)
                return;
            double dsp = AudioSettings.dspTime;
            // Session time is mapped onto the DSP clock, so beat times can be scheduled directly.
            long current = (long)System.Math.Ceiling((dsp - snapshot.SegmentStart) / spb);
            if (_nextBeat < current)
                _nextBeat = current; // Skip beats that already passed: never play late, never burst.

            while (true)
            {
                double beatTime = snapshot.SegmentStart + _nextBeat * spb;
                if (beatTime > dsp + lookaheadSeconds)
                    break;
                if (beatTime >= dsp)
                    ScheduleBeat(snapshot, _nextBeat, beatTime);
                _nextBeat++;
            }
        }

        private void ScheduleBeat(FurnaceForgeSnapshot snapshot, long beat, double time)
        {
            long measure = beat / 4;
            int beatInMeasure = (int)(beat % 4);
            AudioClip tick = beatInMeasure == 0 ? metronomeAccentClip : metronomeClip;
            if (snapshot.View == FurnaceForgeView.Calibration)
            {
                Play(tick, time, metronomeLevel * 1.4f);
                return;
            }

            long firstCommand = snapshot.HasDemonstration ? 2 : 1;
            if (measure < 1)
            {
                // Count-in: four clear clicks.
                Play(tick, time, metronomeLevel * 1.3f);
                return;
            }

            int action = snapshot.Phrase[beatInMeasure];
            if (measure < firstCommand)
            {
                // Demonstration: the forge plays the phrase the player is about to command.
                Play(_actionClips[action], time, forgeLevel);
                Play(tick, time, metronomeLevel * 0.6f);
                return;
            }

            if ((measure - firstCommand) % 2 == 0)
            {
                // The player's command: only a light click to hold the beat.
                Play(tick, time, metronomeLevel);
                return;
            }

            // The forge's response answers the phrase; softer when the command failed.
            bool failed = snapshot.HasLastPhrase && snapshot.LastPhraseMeasure == measure - 1 && !snapshot.LastPhraseSuccess;
            Play(_actionClips[action], time, forgeLevel * (failed ? 0.4f : 0.85f));
        }

        private void Play(AudioClip clip, double time, float level)
        {
            if (clip == null)
                return;
            int voice = FreeVoice();
            AudioSource source = _voices[voice];
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(level * _effectsVolume);
            source.PlayScheduled(time);
            _voiceEnds[voice] = time + clip.length;
        }

        private int FreeVoice()
        {
            double dsp = AudioSettings.dspTime;
            int oldest = 0;
            for (int index = 0; index < _voices.Length; index++)
            {
                if (_voiceEnds[index] <= dsp)
                    return index;
                if (_voiceEnds[index] < _voiceEnds[oldest])
                    oldest = index;
            }

            return oldest;
        }

        private void StopScheduled()
        {
            double dsp = AudioSettings.dspTime;
            for (int index = 0; index < _voices.Length; index++)
            {
                // Sounds still waiting to start are cancelled; ones already sounding ring out naturally.
                if (_voices[index] != null && _voiceEnds[index] > dsp && _voiceEnds[index] - (_voices[index].clip != null ? _voices[index].clip.length : 0d) > dsp)
                {
                    _voices[index].Stop();
                    _voiceEnds[index] = 0d;
                }
            }
        }

        private void OnCue(FurnaceForgeCue cue)
        {
            switch (cue.Kind)
            {
                case FurnaceForgeCueKind.ActionPressed:
                    if (cue.Action >= 0 && cue.Action < _actionClips.Length)
                        PlayNow(_actionClips[cue.Action], pressLevel * (cue.Credited ? 1f : 0.55f), false, cue.Action == 1 ? _strike : null);
                    break;
                case FurnaceForgeCueKind.Judged:
                    switch (cue.Mark)
                    {
                        case FurnaceForgeMark.Perfect: PlayNow(perfectClip, judgmentLevel); break;
                        case FurnaceForgeMark.Good: PlayNow(goodClip, judgmentLevel * 0.8f); break;
                        case FurnaceForgeMark.WrongAction: PlayNow(wrongClip, judgmentLevel); break;
                        case FurnaceForgeMark.Miss: PlayNow(missClip, judgmentLevel * 0.8f); break;
                    }
                    break;
                case FurnaceForgeCueKind.FeverOn:
                    PlayNow(feverOnClip, stingerLevel, true);
                    break;
                case FurnaceForgeCueKind.FeverOff:
                    PlayNow(feverOffClip, stingerLevel * 0.7f, true);
                    break;
                case FurnaceForgeCueKind.WorkpieceComplete:
                    PlayNow(workpieceClip, stingerLevel, true);
                    break;
                case FurnaceForgeCueKind.RunComplete:
                    PlayNow(runCompleteClip, stingerLevel, true);
                    break;
                case FurnaceForgeCueKind.RewardRevealed:
                    PlayNow(revealClip, stingerLevel, true);
                    break;
                case FurnaceForgeCueKind.CalibrationTap:
                    PlayNow(strikeClip, pressLevel * 0.5f);
                    break;
            }
        }

        private void PlayNow(AudioClip clip, float level, bool important = false, AudioSource source = null)
        {
            if (clip == null)
                return;
            float now = Time.unscaledTime;
            while (_recentImmediate.Count > 0 && now - _recentImmediate.Peek() > _immediateVoiceWindow)
                _recentImmediate.Dequeue();
            if (!important && _recentImmediate.Count >= _immediateVoiceLimit)
                return;
            _recentImmediate.Enqueue(now);
            (source != null ? source : _immediate).PlayOneShot(clip, Mathf.Clamp01(level * _effectsVolume));
        }
    }
}
