using System;

namespace Haden.RobotBehavior
{
    // One instance represents one episode. Hardware I/O stays with the caller.
    public sealed class TripletSeekController
    {
        private readonly LightTripletDecisionPolicy _decision;
        private readonly BoredomDirectionPolicy _boredom;
        private readonly LightSignalSmoother _smoother;
        private readonly TripletSeekOptions _options;
        private BoredomDirectionState _state = new BoredomDirectionState(1, 0, 0, 0, 0, 0);
        private bool _hasPrevious;
        private int _previous;
        private bool _recoveryPending;

        public TripletSeekController(TripletSeekOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _decision = new LightTripletDecisionPolicy(options.WheelBasePower, options.WheelMaxPower, options.WheelTurnGain, options.WheelTurnFloor, options.DecisionDeadband);
            _boredom = new BoredomDirectionPolicy(options.BoredomDeltaThreshold, options.BoredomFlatLimit, options.BoredomUncertainLimit, options.PeakUnsureMargin, options.PeakConfirmTicks, options.StuckSameDirectionLimit, options.UncertainAlternateSteps);
            _smoother = new LightSignalSmoother(Math.Clamp(options.SmoothWindow, 1, 10));
            AdaptiveProbePower = Math.Clamp(options.ProbePower, 1, 100);
            AdaptiveProbeDegrees = Math.Clamp(options.ProbeDegrees, 5, 90);
        }

        public int AdaptiveProbePower { get; private set; }
        public int AdaptiveProbeDegrees { get; private set; }
        public int FlatProbeCount { get; private set; }
        public int PeakLightValue { get; private set; } = int.MinValue;
        public int PeakStableTicks { get; private set; }
        public int RecoveryEvents { get; private set; }

        public TripletSeekStep Advance(int left, int center, int right)
        {
            int smooth = _smoother.AddSample(center);
            int delta = _hasPrevious ? smooth - _previous : 0;
            _previous = smooth;
            _hasPrevious = true;
            if (smooth > PeakLightValue)
            {
                PeakLightValue = smooth;
                PeakStableTicks = 1;
                if (_recoveryPending) { RecoveryEvents++; _recoveryPending = false; }
            }
            else if (Math.Abs(PeakLightValue - smooth) <= _options.PeakTolerance)
            {
                PeakStableTicks++;
                if (_recoveryPending) { RecoveryEvents++; _recoveryPending = false; }
            }
            else { PeakStableTicks = 0; _recoveryPending = true; }

            LightTripletDecision decision = _decision.Decide(left, center, right);
            bool evidence = decision.Direction != TurnDirection.None && decision.Confidence >= Math.Clamp(_options.MinConfidencePercent / 100.0, 0.0, 1.0);
            if (evidence)
            {
                FlatProbeCount = 0;
                AdaptiveProbePower = Math.Clamp(_options.ProbePower, 1, 100);
                AdaptiveProbeDegrees = Math.Clamp(_options.ProbeDegrees, 5, 90);
            }
            else if (++FlatProbeCount >= Math.Max(1, _options.ProbeFlatLimit))
            {
                AdaptiveProbePower = Math.Min(Math.Clamp(_options.ProbePowerMax, 1, 100), AdaptiveProbePower + Math.Max(1, _options.ProbePowerStep));
                AdaptiveProbeDegrees = Math.Min(Math.Clamp(_options.ProbeDegreesMax, 5, 90), AdaptiveProbeDegrees + Math.Max(1, _options.ProbeDegreesStep));
                FlatProbeCount = 0;
            }

            int direction = evidence ? (decision.Direction == TurnDirection.Left ? -1 : 1) : 0;
            BoredomDirectionStep boredom = _boredom.Next(_state, evidence, direction, delta, smooth, PeakLightValue, PeakStableTicks);
            _state = boredom.State;
            int scan = boredom.ActionDirection;
            int leftPower = 0, rightPower = 0;
            if (evidence) { leftPower = decision.LeftWheelPower; rightPower = decision.RightWheelPower; }
            else if (boredom.Exploring && scan != 0)
            {
                int power = Math.Clamp(_options.ExplorationWheelPower, 0, 100);
                int turn = Math.Clamp(_options.ExplorationTurnMagnitude, 0, 100);
                leftPower = Math.Clamp(power + (scan < 0 ? -turn : turn), 0, 100);
                rightPower = Math.Clamp(power + (scan < 0 ? turn : -turn), 0, 100);
            }
            if (_options.SteerInvert) { int swap = leftPower; leftPower = rightPower; rightPower = swap; }
            return new TripletSeekStep(smooth, delta, decision, evidence, boredom, scan, scan == 0 ? 0 : scan * Math.Clamp(AdaptiveProbePower, 1, 100), leftPower, rightPower);
        }
    }

    public sealed class TripletSeekOptions
    {
        public int WheelBasePower { get; set; } = 35;
        public int WheelMaxPower { get; set; } = 70;
        public int WheelTurnGain { get; set; } = 2;
        public int WheelTurnFloor { get; set; } = 6;
        public int DecisionDeadband { get; set; } = 2;
        public int BoredomDeltaThreshold { get; set; } = 1;
        public int BoredomFlatLimit { get; set; } = 6;
        public int BoredomUncertainLimit { get; set; } = 4;
        public int PeakUnsureMargin { get; set; } = 2;
        public int PeakConfirmTicks { get; set; } = 4;
        public int StuckSameDirectionLimit { get; set; } = 5;
        public int UncertainAlternateSteps { get; set; } = 3;
        public int SmoothWindow { get; set; } = 3;
        public int PeakTolerance { get; set; } = 2;
        public int ProbePower { get; set; } = 22;
        public int ProbeDegrees { get; set; } = 20;
        public int ProbePowerMax { get; set; } = 40;
        public int ProbeDegreesMax { get; set; } = 60;
        public int ProbePowerStep { get; set; } = 4;
        public int ProbeDegreesStep { get; set; } = 8;
        public int ProbeFlatLimit { get; set; } = 3;
        public int MinConfidencePercent { get; set; } = 6;
        public int ExplorationWheelPower { get; set; } = 28;
        public int ExplorationTurnMagnitude { get; set; } = 14;
        public bool SteerInvert { get; set; }
    }

    public readonly struct TripletSeekStep
    {
        public TripletSeekStep(int smooth, int delta, LightTripletDecision decision, bool evidence, BoredomDirectionStep boredom, int scanDirection, int scanPower, int leftPower, int rightPower)
        { Smooth = smooth; Delta = delta; Decision = decision; HasEvidence = evidence; Boredom = boredom; ScanDirection = scanDirection; ScanPower = scanPower; LeftPower = leftPower; RightPower = rightPower; }
        public int Smooth { get; }
        public int Delta { get; }
        public LightTripletDecision Decision { get; }
        public bool HasEvidence { get; }
        public BoredomDirectionStep Boredom { get; }
        public int ScanDirection { get; }
        public int ScanPower { get; }
        public int LeftPower { get; }
        public int RightPower { get; }
    }
}
