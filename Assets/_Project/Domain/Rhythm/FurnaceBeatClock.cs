using System;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// Maps time on the authoritative audio clock to beats and measures. Positions are always computed from elapsed
    /// time (never accumulated from frame deltas), so a stalled frame cannot drift or duplicate a beat.
    /// Beat 0 starts at <see cref="StartTime"/>; beats and measures before it have negative indices.
    /// </summary>
    public sealed class FurnaceBeatClock
    {
        /// <summary>Slowest supported tempo.</summary>
        public const double MinBpm = 40d;
        /// <summary>Fastest supported tempo.</summary>
        public const double MaxBpm = 240d;

        /// <summary>Creates a clock.</summary>
        /// <param name="bpm">Tempo in beats per minute, <see cref="MinBpm"/> to <see cref="MaxBpm"/>.</param>
        /// <param name="startTime">Clock time, in seconds, of beat 0.</param>
        /// <param name="beatsPerMeasure">Beats per measure; Furnace Rhythm uses 4.</param>
        /// <exception cref="ArgumentOutOfRangeException">A value is out of range or not finite.</exception>
        public FurnaceBeatClock(double bpm, double startTime, int beatsPerMeasure = 4)
        {
            if (double.IsNaN(bpm) || bpm < MinBpm || bpm > MaxBpm)
                throw new ArgumentOutOfRangeException(nameof(bpm));
            if (double.IsNaN(startTime) || double.IsInfinity(startTime))
                throw new ArgumentOutOfRangeException(nameof(startTime));
            if (beatsPerMeasure < 1 || beatsPerMeasure > 16)
                throw new ArgumentOutOfRangeException(nameof(beatsPerMeasure));

            Bpm = bpm;
            StartTime = startTime;
            BeatsPerMeasure = beatsPerMeasure;
            SecondsPerBeat = 60d / bpm;
        }

        /// <summary>Gets the tempo.</summary>
        public double Bpm { get; }
        /// <summary>Gets the clock time of beat 0.</summary>
        public double StartTime { get; }
        /// <summary>Gets the beats per measure.</summary>
        public int BeatsPerMeasure { get; }
        /// <summary>Gets the length of one beat in seconds.</summary>
        public double SecondsPerBeat { get; }

        /// <summary>Gets the scheduled clock time of a beat.</summary>
        /// <param name="beatIndex">Beat index from the start.</param>
        /// <returns>The time in seconds. Computed by multiplication, so beat 10,000 is as exact as beat 1.</returns>
        public double TimeOfBeat(long beatIndex)
        {
            return StartTime + beatIndex * SecondsPerBeat;
        }

        /// <summary>Gets the clock time of the first beat of a measure.</summary>
        /// <param name="measureIndex">Measure index from the start.</param>
        /// <returns>The time in seconds.</returns>
        public double TimeOfMeasure(long measureIndex)
        {
            return TimeOfBeat(measureIndex * BeatsPerMeasure);
        }

        /// <summary>Gets the continuous beat position at a time.</summary>
        /// <param name="time">Clock time in seconds.</param>
        /// <returns>Beats since beat 0; 2.5 is halfway between beats 2 and 3.</returns>
        public double BeatPosition(double time)
        {
            return (time - StartTime) / SecondsPerBeat;
        }

        /// <summary>Describes where a time falls on the beat grid.</summary>
        /// <param name="time">Clock time in seconds.</param>
        /// <returns>The beat, its measure and the fraction elapsed.</returns>
        public FurnaceBeatInfo Query(double time)
        {
            double position = BeatPosition(time);
            long beat = (long)Math.Floor(position);
            long measure = FloorDiv(beat, BeatsPerMeasure);
            int inMeasure = (int)(beat - measure * BeatsPerMeasure);
            return new FurnaceBeatInfo(beat, measure, inMeasure, position - beat, TimeOfBeat(beat));
        }

        private static long FloorDiv(long value, int divisor)
        {
            long quotient = value / divisor;
            return value % divisor < 0 ? quotient - 1 : quotient;
        }
    }

    /// <summary>A position on the beat grid.</summary>
    public readonly struct FurnaceBeatInfo
    {
        /// <summary>Creates beat info.</summary>
        /// <param name="beatIndex">Beat index.</param>
        /// <param name="measureIndex">Measure index.</param>
        /// <param name="beatInMeasure">Beat within the measure, 0 to beats-per-measure − 1.</param>
        /// <param name="fraction">Fraction of the beat elapsed, 0 to just under 1.</param>
        /// <param name="beatTime">Scheduled time of the beat.</param>
        public FurnaceBeatInfo(long beatIndex, long measureIndex, int beatInMeasure, double fraction, double beatTime)
        {
            BeatIndex = beatIndex;
            MeasureIndex = measureIndex;
            BeatInMeasure = beatInMeasure;
            Fraction = fraction;
            BeatTime = beatTime;
        }

        /// <summary>Gets the stable beat identifier within a session.</summary>
        public long BeatIndex { get; }
        /// <summary>Gets the stable measure identifier within a session.</summary>
        public long MeasureIndex { get; }
        /// <summary>Gets the beat within its measure.</summary>
        public int BeatInMeasure { get; }
        /// <summary>Gets the fraction of the beat elapsed.</summary>
        public double Fraction { get; }
        /// <summary>Gets the scheduled time of the beat.</summary>
        public double BeatTime { get; }
    }
}
