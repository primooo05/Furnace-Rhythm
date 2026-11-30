using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Audio
{
    /// <summary>
    /// Plays gameplay sound in response to shift snapshots (R-6.1): an approach tick, the phase action
    /// (heat flare, hammer strike, quench hiss) layered with a grade accent, and workpiece and shift
    /// completion cues. Results-screen buttons are voiced through the menu cue channel. Assigned clips
    /// take priority; empty slots are synthesized placeholders. The volume settings from the menu apply.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceGameplayAudio : MonoBehaviour
    {
        [Header("Timing cues (optional; synthesized when empty)")]
        [SerializeField] private AudioClip approachClip;
        [SerializeField] private AudioClip perfectClip;
        [SerializeField] private AudioClip goodClip;
        [SerializeField] private AudioClip missClip;

        [Header("Phase actions (optional; synthesized when empty)")]
        [SerializeField] private AudioClip heatClip;
        [SerializeField] private AudioClip hammerClip;
        [SerializeField] private AudioClip quenchClip;

        [Header("Progress cues (optional; synthesized when empty)")]
        [SerializeField] private AudioClip workpieceCompleteClip;
        [SerializeField] private AudioClip shiftCompleteClip;

        [Header("Interface and ambience (optional; synthesized when empty)")]
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip backClip;
        [SerializeField] private AudioClip ambienceClip;

        [Header("Mix")]
        [Tooltip("Kept low: the tick helps anticipation but must never compete with the hit.")]
        [SerializeField, Range(0f, 1f)] private float approachLevel = 0.22f;
        [SerializeField, Range(0f, 1f)] private float accentLevel = 0.7f;
        [SerializeField, Range(0f, 1f)] private float actionLevel = 0.85f;
        [SerializeField, Range(0f, 1f)] private float progressLevel = 0.6f;
        [SerializeField, Range(0f, 1f)] private float interfaceLevel = 0.6f;
        [Tooltip("Ambience sits well under the cues so the beat stays readable.")]
        [SerializeField, Range(0f, 1f)] private float ambienceLevel = 0.18f;
        [Tooltip("How far before the Good band (in sweep fractions) the approach tick plays.")]
        [SerializeField, Range(0.02f, 0.4f)] private float approachLead = 0.16f;

        private AudioSource _effects;
        private AudioSource _ambience;
        private float _musicVolume = 0.8f;
        private float _effectsVolume = 0.8f;
        private FurnaceRhythmRunState _state = FurnaceRhythmRunState.Ready;
        private bool _approachPlayed;
        private bool _returning;
        private bool _hasSnapshot;
        private float _lastHover = -1f;

        private void Awake()
        {
            approachClip = approachClip != null ? approachClip : FurnaceGameplayClips.CreateApproachTick();
            perfectClip = perfectClip != null ? perfectClip : FurnaceGameplayClips.CreatePerfectChime();
            goodClip = goodClip != null ? goodClip : FurnaceGameplayClips.CreateGoodChime();
            missClip = missClip != null ? missClip : FurnaceGameplayClips.CreateMissThud();
            heatClip = heatClip != null ? heatClip : FurnaceGameplayClips.CreateHeatFlare();
            hammerClip = hammerClip != null ? hammerClip : FurnaceGameplayClips.CreateHammerStrike();
            quenchClip = quenchClip != null ? quenchClip : FurnaceGameplayClips.CreateQuenchHiss();
            workpieceCompleteClip = workpieceCompleteClip != null ? workpieceCompleteClip : FurnaceGameplayClips.CreateWorkpieceComplete();
            shiftCompleteClip = shiftCompleteClip != null ? shiftCompleteClip : FurnaceGameplayClips.CreateShiftComplete();
            hoverClip = hoverClip != null ? hoverClip : FurnaceSynthesizedClips.CreateHoverTick();
            confirmClip = confirmClip != null ? confirmClip : FurnaceSynthesizedClips.CreateConfirmTing();
            backClip = backClip != null ? backClip : FurnaceSynthesizedClips.CreateBackClunk();
            ambienceClip = ambienceClip != null ? ambienceClip : FurnaceSynthesizedClips.CreateFurnaceAmbience();

            _effects = gameObject.AddComponent<AudioSource>();
            _effects.playOnAwake = false;
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.playOnAwake = false;
            _ambience.loop = true;
            _ambience.clip = ambienceClip;
        }

        private void OnEnable()
        {
            FurnaceRhythmEventBus.SnapshotChanged += OnSnapshot;
            FurnaceMenuEventBus.CueRequested += OnCue;
            FurnaceMenuEventBus.SettingsChanged += OnSettings;
            if (FurnaceMenuEventBus.CurrentSettings.HasValue)
                OnSettings(FurnaceMenuEventBus.CurrentSettings.Value);
        }

        private void OnDisable()
        {
            FurnaceRhythmEventBus.SnapshotChanged -= OnSnapshot;
            FurnaceMenuEventBus.CueRequested -= OnCue;
            FurnaceMenuEventBus.SettingsChanged -= OnSettings;
        }

        private void Start()
        {
            _ambience.Play();
        }

        private void Update()
        {
            _ambience.volume = ambienceLevel * _musicVolume;
        }

        private void OnSettings(FurnaceSettingsSnapshot snapshot)
        {
            AudioListener.volume = snapshot.MasterVolume;
            _musicVolume = snapshot.MusicVolume;
            _effectsVolume = snapshot.EffectsVolume;
        }

        private void OnSnapshot(FurnaceRhythmSnapshot snapshot)
        {
            FurnaceRhythmRunState previous = _state;
            _state = snapshot.State;
            bool entered = !_hasSnapshot || previous != _state;
            _hasSnapshot = true;

            switch (_state)
            {
                case FurnaceRhythmRunState.Playing:
                    if (entered || snapshot.MarkerReturning != _returning)
                        _approachPlayed = false;
                    _returning = snapshot.MarkerReturning;
                    bool near = snapshot.MarkerReturning
                        ? snapshot.Progress <= snapshot.TravelTarget + snapshot.GoodWindow + approachLead
                        : snapshot.Progress >= snapshot.TravelTarget - snapshot.GoodWindow - approachLead;
                    if (!_approachPlayed && near)
                    {
                        _approachPlayed = true;
                        Play(approachClip, approachLevel);
                    }

                    break;
                case FurnaceRhythmRunState.Resolving:
                    if (entered)
                        PlayJudgment(snapshot.PhaseIndex, snapshot.LastGrade);
                    break;
                case FurnaceRhythmRunState.OrderResult:
                    if (entered)
                        Play(workpieceCompleteClip, progressLevel);
                    break;
                case FurnaceRhythmRunState.ShiftResult:
                    if (entered)
                        Play(shiftCompleteClip, progressLevel);
                    break;
            }
        }

        private void PlayJudgment(int phase, FurnaceRhythmGrade grade)
        {
            float strength = grade == FurnaceRhythmGrade.Perfect ? 1f : grade == FurnaceRhythmGrade.Good ? 0.75f : 0.4f;
            AudioClip action = phase == 0 ? heatClip : phase == 1 ? hammerClip : quenchClip;
            Play(action, actionLevel * strength);

            switch (grade)
            {
                case FurnaceRhythmGrade.Perfect:
                    Play(perfectClip, accentLevel);
                    break;
                case FurnaceRhythmGrade.Good:
                    Play(goodClip, accentLevel * 0.8f);
                    break;
                default:
                    Play(missClip, accentLevel);
                    break;
            }
        }

        private void OnCue(FurnaceUiCue cue)
        {
            switch (cue)
            {
                case FurnaceUiCue.Hover:
                    if (Time.unscaledTime - _lastHover < 0.05f)
                        return;
                    _lastHover = Time.unscaledTime;
                    Play(hoverClip, interfaceLevel * 0.6f);
                    break;
                case FurnaceUiCue.Back:
                    Play(backClip, interfaceLevel);
                    break;
                default:
                    Play(confirmClip, interfaceLevel);
                    break;
            }
        }

        private void Play(AudioClip clip, float level)
        {
            if (clip != null && level > 0f)
                _effects.PlayOneShot(clip, level * _effectsVolume);
        }
    }
}
