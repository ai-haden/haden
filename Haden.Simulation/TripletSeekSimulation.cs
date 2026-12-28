using System;
using Haden.RobotBehavior;

namespace Haden.Simulation
{
    // Angular model only: no position, collision, motor lag or physical scan-head limits.
    public sealed class TripletSeekSimulation
    {
        public TripletSeekSimulation(TripletSeekOptions options) { _options = options ?? throw new ArgumentNullException(nameof(options)); }
        private readonly TripletSeekOptions _options;

        public TripletSeekSimulationResult Run(TripletSeekScenario scenario)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            if (scenario.Iterations <= 0 || scenario.BeamHalfWidthDegrees <= 0 || scenario.NoiseAmplitude < 0)
                throw new ArgumentOutOfRangeException(nameof(scenario));
            var controller = new TripletSeekController(_options);
            var random = new Random(scenario.Seed);
            double heading = scenario.InitialHeadingDegrees;
            double source = scenario.SourceHeadingDegrees;
            int seeks = 0, holds = 0, explorations = 0, flips = 0, best = 0, final = 0;
            for (int i = 0; i < scenario.Iterations; i++)
            {
                if (i == scenario.PerturbationIteration) source += scenario.PerturbationDegrees;
                int angle = controller.AdaptiveProbeDegrees;
                int left = Sense(heading - angle, source, scenario, random);
                int center = Sense(heading, source, scenario, random);
                int right = Sense(heading + angle, source, scenario, random);
                TripletSeekStep step = controller.Advance(left, center, right);
                if (step.HasEvidence) seeks++;
                else if (step.Boredom.Exploring) explorations++;
                else holds++;
                if (step.Boredom.BoredomTriggered || step.Boredom.ForcedFlip) flips++;
                best = Math.Max(best, center);
                final = center;
                heading += (step.LeftPower - step.RightPower) * scenario.HeadingGainPerWheelDelta;
            }
            return new TripletSeekSimulationResult(heading, final, best, seeks, holds, explorations, flips);
        }

        private static int Sense(double heading, double source, TripletSeekScenario scenario, Random random)
        {
            double offset = (source - heading) % 360;
            if (offset > 180) offset -= 360;
            if (offset < -180) offset += 360;
            double light = scenario.Intensity * Math.Max(0, 1 - Math.Abs(offset) / scenario.BeamHalfWidthDegrees);
            int noise = scenario.NoiseAmplitude == 0 ? 0 : random.Next(-scenario.NoiseAmplitude, scenario.NoiseAmplitude + 1);
            return Math.Clamp((int)Math.Round(light) + noise, 0, 100);
        }
    }

    public sealed class TripletSeekScenario
    {
        public int Iterations { get; set; } = 60;
        public double InitialHeadingDegrees { get; set; }
        public double SourceHeadingDegrees { get; set; } = 30;
        public double Intensity { get; set; } = 100;
        public double BeamHalfWidthDegrees { get; set; } = 90;
        public double HeadingGainPerWheelDelta { get; set; } = 0.1;
        public int PerturbationIteration { get; set; } = -1;
        public double PerturbationDegrees { get; set; }
        public int NoiseAmplitude { get; set; }
        public int Seed { get; set; } = 1;
    }

    public readonly struct TripletSeekSimulationResult
    {
        public TripletSeekSimulationResult(double heading, int final, int best, int seeks, int holds, int explorations, int flips)
        { FinalHeadingDegrees = heading; FinalLight = final; BestLight = best; SeekCount = seeks; HoldCount = holds; ExplorationCount = explorations; FlipCount = flips; }
        public double FinalHeadingDegrees { get; }
        public int FinalLight { get; }
        public int BestLight { get; }
        public int SeekCount { get; }
        public int HoldCount { get; }
        public int ExplorationCount { get; }
        public int FlipCount { get; }
    }
}
