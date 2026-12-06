using System;

namespace FurnaceRhythm.Events
{
    /// <summary>A card shown by the forge (reward reveal and run summary).</summary>
    public sealed class FurnaceForgeCardView
    {
        /// <summary>Gets or sets the card ID.</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets the rarity, 0 Common to 5 Mythic.</summary>
        public int Rarity { get; set; }
        /// <summary>Gets or sets the emblem motif.</summary>
        public int Motif { get; set; }
        /// <summary>Gets or sets whether it was new when granted.</summary>
        public bool IsNew { get; set; }
        /// <summary>Gets or sets copies now owned.</summary>
        public int Owned { get; set; }
        /// <summary>Gets or sets the workpiece that earned it, from 0.</summary>
        public int Workpiece { get; set; }
        /// <summary>Gets or sets the Forge Coins paid with it.</summary>
        public long Coins { get; set; }
    }

    /// <summary>
    /// Everything the forge views display, copied from the authoritative session each frame. Timeline values are on
    /// the audio clock so audio and visuals share one timeline; <see cref="Now"/> is that clock at publish time.
    /// </summary>
    public sealed class FurnaceForgeSnapshot
    {
        /// <summary>Gets or sets the screen state.</summary>
        public FurnaceForgeView View { get; set; }
        /// <summary>Gets or sets the state before pausing.</summary>
        public FurnaceForgeView ViewBeforePause { get; set; }
        /// <summary>Gets or sets whether this is the tutorial.</summary>
        public bool Tutorial { get; set; }
        /// <summary>Gets or sets the timeline segment; it changes when the timeline is re-anchored.</summary>
        public int Segment { get; set; }
        /// <summary>Gets or sets the audio clock time.</summary>
        public double Now { get; set; }
        /// <summary>Gets or sets the time of beat 0 of the segment.</summary>
        public double SegmentStart { get; set; }
        /// <summary>Gets or sets the beat length in seconds.</summary>
        public double SecondsPerBeat { get; set; } = 0.5d;
        /// <summary>Gets or sets the tempo.</summary>
        public double Bpm { get; set; }
        /// <summary>Gets or sets the visual cue speed multiplier.</summary>
        public double CueSpeed { get; set; } = 1d;
        /// <summary>Gets or sets the continuous beat position in the segment (beat 0 = first count-in beat).</summary>
        public double BeatPosition { get; set; }
        /// <summary>Gets or sets the first measure index of the current or next command.</summary>
        public long CommandMeasure { get; set; }
        /// <summary>Gets or sets whether the segment has a demonstration measure (tutorial).</summary>
        public bool HasDemonstration { get; set; }
        /// <summary>Gets or sets the required phrase as action indices.</summary>
        public int[] Phrase { get; set; } = new int[4];
        /// <summary>Gets or sets the pressed action per position, or −1.</summary>
        public int[] Pressed { get; set; } = { -1, -1, -1, -1 };
        /// <summary>Gets or sets the mark per position.</summary>
        public FurnaceForgeMark[] Marks { get; set; } = new FurnaceForgeMark[4];
        /// <summary>Gets or sets signed timing error per position in milliseconds, NaN when none.</summary>
        public double[] ErrorsMs { get; set; } = { double.NaN, double.NaN, double.NaN, double.NaN };
        /// <summary>Gets or sets whether the last phrase result exists.</summary>
        public bool HasLastPhrase { get; set; }
        /// <summary>Gets or sets whether the last phrase succeeded.</summary>
        public bool LastPhraseSuccess { get; set; }
        /// <summary>Gets or sets the last phrase's measure (its command measure).</summary>
        public long LastPhraseMeasure { get; set; } = long.MinValue;
        /// <summary>Gets or sets a short explanation of the last result, for example why it failed.</summary>
        public string LastPhraseMessage { get; set; } = string.Empty;
        /// <summary>Gets or sets progress added by the last applied phrase.</summary>
        public int LastProgressGain { get; set; }
        /// <summary>Gets or sets the workpiece number from 1.</summary>
        public int Workpiece { get; set; } = 1;
        /// <summary>Gets or sets the number of workpieces in the run.</summary>
        public int WorkpieceCount { get; set; } = 5;
        /// <summary>Gets or sets the rhythm recipe's name.</summary>
        public string RecipeName { get; set; } = string.Empty;
        /// <summary>Gets or sets workpiece progress.</summary>
        public int Progress { get; set; }
        /// <summary>Gets or sets progress required.</summary>
        public int ProgressRequired { get; set; } = 1;
        /// <summary>Gets or sets the run score.</summary>
        public int Score { get; set; }
        /// <summary>Gets or sets the phrase combo.</summary>
        public int Combo { get; set; }
        /// <summary>Gets or sets the best phrase combo this run.</summary>
        public int BestCombo { get; set; }
        /// <summary>Gets or sets whether Forge Fever is active.</summary>
        public bool FeverActive { get; set; }
        /// <summary>Gets or sets successes needed for Fever.</summary>
        public int FeverThreshold { get; set; } = 5;
        /// <summary>Gets or sets the Fever progress multiplier.</summary>
        public double FeverMultiplier { get; set; } = 1.5d;
        /// <summary>Gets or sets how many times Fever activated.</summary>
        public int FeverActivations { get; set; }
        /// <summary>Gets or sets finalized phrases.</summary>
        public int Phrases { get; set; }
        /// <summary>Gets or sets successful phrases.</summary>
        public int SuccessfulPhrases { get; set; }
        /// <summary>Gets or sets Perfect positions.</summary>
        public int PerfectCount { get; set; }
        /// <summary>Gets or sets Good positions.</summary>
        public int GoodCount { get; set; }
        /// <summary>Gets or sets Miss positions.</summary>
        public int MissCount { get; set; }
        /// <summary>Gets or sets Wrong Action positions.</summary>
        public int WrongActionCount { get; set; }
        /// <summary>Gets or sets the card being revealed, or null.</summary>
        public FurnaceForgeCardView Reward { get; set; }
        /// <summary>Gets or sets a warning shown with the reward, for example a failed save.</summary>
        public string RewardWarning { get; set; } = string.Empty;
        /// <summary>Gets or sets every card earned this run.</summary>
        public FurnaceForgeCardView[] EarnedCards { get; set; } = Array.Empty<FurnaceForgeCardView>();
        /// <summary>Gets or sets the active character's Forge Coins.</summary>
        public long ForgeCoins { get; set; }
        /// <summary>Gets or sets the Forge Coins earned this run.</summary>
        public long CoinsEarned { get; set; }
        /// <summary>Gets or sets the equipped hammer's spark color, #RRGGBB. Cosmetic only.</summary>
        public string HammerSparkColor { get; set; } = "#FFCC7A";
        /// <summary>Gets or sets the equipped hammer's head tint, #RRGGBB. Cosmetic only.</summary>
        public string HammerTint { get; set; } = "#526B70";
        /// <summary>Gets or sets the equipped hammer's strike sound pitch. Cosmetic only.</summary>
        public float HammerPitch { get; set; } = 1f;
        /// <summary>Gets or sets forge experience earned by the finished run.</summary>
        public long ExperienceGained { get; set; }
        /// <summary>Gets or sets the key name per action, for the control legend.</summary>
        public string[] KeyNames { get; set; } = { "D", "F", "J", "K" };
        /// <summary>Gets or sets the calibration offset in milliseconds (positive = presses register late).</summary>
        public int InputOffsetMs { get; set; }
        /// <summary>Gets or sets the last signed timing error in milliseconds, for diagnostics.</summary>
        public double LastErrorMs { get; set; } = double.NaN;
        /// <summary>Gets or sets whether effects are reduced.</summary>
        public bool ReducedEffects { get; set; }
        /// <summary>Gets or sets the music and beat volume, 0-1.</summary>
        public float MusicVolume { get; set; } = 0.8f;
        /// <summary>Gets or sets the effects volume, 0-1.</summary>
        public float EffectsVolume { get; set; } = 0.8f;
        /// <summary>Gets or sets the master volume, 0-1.</summary>
        public float MasterVolume { get; set; } = 0.8f;
        /// <summary>Gets or sets the tutorial step text.</summary>
        public string TutorialText { get; set; } = string.Empty;
        /// <summary>Gets or sets which actions the tutorial player has tried (intro step).</summary>
        public bool[] TutorialTried { get; set; } = new bool[4];
        /// <summary>Gets or sets calibration taps recorded.</summary>
        public int CalibrationTaps { get; set; }
        /// <summary>Gets or sets calibration taps needed.</summary>
        public int CalibrationTapsNeeded { get; set; } = 16;
        /// <summary>Gets or sets whether calibration is measuring.</summary>
        public bool CalibrationRunning { get; set; }
        /// <summary>Gets or sets the measured offset shown on the calibration screen (not yet saved).</summary>
        public int CalibrationCandidateMs { get; set; }
        /// <summary>Gets or sets the calibration status text.</summary>
        public string CalibrationMessage { get; set; } = string.Empty;
        /// <summary>Gets or sets whether development diagnostics may be shown.</summary>
        public bool DiagnosticsAllowed { get; set; }

        /// <summary>Every card in the catalog, in catalog order, with how many the active character owns (0 = not found yet). Filled while the collection is open.</summary>
        public FurnaceForgeCardView[] Collection { get; set; } = Array.Empty<FurnaceForgeCardView>();

        /// <summary>Distinct cards the active character owns.</summary>
        public int CollectionOwned { get; set; }

        /// <summary>Whether a smith is active (cards can be collected).</summary>
        public bool HasCharacter { get; set; }
    }
}
