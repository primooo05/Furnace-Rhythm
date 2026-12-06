namespace FurnaceRhythm.Events
{
    /// <summary>The forge screen's state, as views see it (a copy of the domain state plus the screens around it).</summary>
    public enum FurnaceForgeView
    {
        /// <summary>Nothing to show yet.</summary>
        Idle = 0,
        /// <summary>Tutorial introduction: learning the four controls before play.</summary>
        TutorialIntro = 1,
        /// <summary>Four-beat count-in.</summary>
        CountIn = 2,
        /// <summary>Tutorial demonstration measure.</summary>
        Demonstration = 3,
        /// <summary>The player's command turn.</summary>
        Command = 4,
        /// <summary>The forge's response turn.</summary>
        Response = 5,
        /// <summary>Paused.</summary>
        Paused = 6,
        /// <summary>A workpiece is done; the reward reveal is showing.</summary>
        Reward = 7,
        /// <summary>The run is over; the summary is showing.</summary>
        Summary = 8,
        /// <summary>The tutorial is complete.</summary>
        TutorialDone = 9,
        /// <summary>Calibration screen.</summary>
        Calibration = 10,
        /// <summary>The character's card collection.</summary>
        Collection = 11,
        /// <summary>The workshop (mining, weapon recipes or a craft result) is showing; its own view draws it.</summary>
        Workshop = 12
    }

    /// <summary>What a phrase position shows. Mirrors the domain outcome plus the not-yet-judged state.</summary>
    public enum FurnaceForgeMark
    {
        /// <summary>Not judged yet.</summary>
        Pending = 0,
        /// <summary>Perfect.</summary>
        Perfect = 1,
        /// <summary>Good.</summary>
        Good = 2,
        /// <summary>Miss (late, early or no press).</summary>
        Miss = 3,
        /// <summary>Wrong action.</summary>
        WrongAction = 4
    }

    /// <summary>Commands raised by forge UI. Views never change state; controllers handle these.</summary>
    public enum FurnaceForgeCommand
    {
        /// <summary>Pause the run.</summary>
        Pause = 0,
        /// <summary>Resume with a fresh count-in.</summary>
        Resume = 1,
        /// <summary>Restart the whole run.</summary>
        Restart = 2,
        /// <summary>Acknowledge the reward and move on.</summary>
        Continue = 3,
        /// <summary>Leave for the main menu.</summary>
        MainMenu = 4,
        /// <summary>Play the tutorial again.</summary>
        ReplayTutorial = 5,
        /// <summary>Open timing calibration.</summary>
        OpenCalibration = 6,
        /// <summary>Close calibration and go back.</summary>
        CloseCalibration = 7,
        /// <summary>Start a calibration measurement.</summary>
        StartCalibration = 8,
        /// <summary>Save the calibration offset shown.</summary>
        SaveCalibration = 9,
        /// <summary>Offset −5 ms.</summary>
        OffsetDown = 10,
        /// <summary>Offset +5 ms.</summary>
        OffsetUp = 11,
        /// <summary>Toggle reduced effects.</summary>
        ToggleReducedEffects = 12,
        /// <summary>Start forging after the tutorial or from the tutorial intro.</summary>
        StartRun = 13,
        /// <summary>Forge again after the summary.</summary>
        ForgeAgain = 14,
        /// <summary>Begin the tutorial practice from its introduction.</summary>
        BeginTutorialPractice = 15,
        /// <summary>Open the card collection.</summary>
        OpenCollection = 16,
        /// <summary>Close the card collection.</summary>
        CloseCollection = 17,
        /// <summary>Open the workshop on the rocks.</summary>
        OpenMine = 18,
        /// <summary>Open the workshop on the weapon recipes.</summary>
        OpenRecipes = 19,
        /// <summary>Open the workshop on the owned weapons.</summary>
        OpenArmory = 20,
        /// <summary>Open the workshop on the shop.</summary>
        OpenShop = 21
    }

    /// <summary>Kinds of one-shot feedback cues for audio and effects.</summary>
    public enum FurnaceForgeCueKind
    {
        /// <summary>A gameplay key was pressed (always acknowledged, credited or not).</summary>
        ActionPressed = 0,
        /// <summary>A position was judged.</summary>
        Judged = 1,
        /// <summary>A phrase succeeded.</summary>
        PhraseSuccess = 2,
        /// <summary>A phrase failed.</summary>
        PhraseFailed = 3,
        /// <summary>Forge Fever started.</summary>
        FeverOn = 4,
        /// <summary>Forge Fever ended.</summary>
        FeverOff = 5,
        /// <summary>A workpiece was completed.</summary>
        WorkpieceComplete = 6,
        /// <summary>A reward card is revealed.</summary>
        RewardRevealed = 7,
        /// <summary>The run finished.</summary>
        RunComplete = 8,
        /// <summary>A calibration tap was recorded.</summary>
        CalibrationTap = 9
    }

    /// <summary>A one-shot cue. <see cref="Segment"/> lets listeners drop cues from a timeline that was restarted.</summary>
    public readonly struct FurnaceForgeCue
    {
        /// <summary>Creates a cue.</summary>
        /// <param name="kind">Kind.</param>
        /// <param name="segment">Timeline segment.</param>
        /// <param name="action">Action index 0-3 (Heat, Strike, Turn, Quench), or −1.</param>
        /// <param name="mark">Judgment, when relevant.</param>
        /// <param name="position">Phrase position, or −1.</param>
        /// <param name="credited">For presses: whether the press was credited to a position.</param>
        public FurnaceForgeCue(FurnaceForgeCueKind kind, int segment, int action = -1, FurnaceForgeMark mark = FurnaceForgeMark.Pending, int position = -1,
            bool credited = false)
        {
            Kind = kind;
            Segment = segment;
            Action = action;
            Mark = mark;
            Position = position;
            Credited = credited;
        }

        /// <summary>Gets the kind.</summary>
        public FurnaceForgeCueKind Kind { get; }
        /// <summary>Gets the timeline segment.</summary>
        public int Segment { get; }
        /// <summary>Gets the action index, or −1.</summary>
        public int Action { get; }
        /// <summary>Gets the judgment.</summary>
        public FurnaceForgeMark Mark { get; }
        /// <summary>Gets the phrase position, or −1.</summary>
        public int Position { get; }
        /// <summary>Gets whether a press was credited.</summary>
        public bool Credited { get; }
    }
}
