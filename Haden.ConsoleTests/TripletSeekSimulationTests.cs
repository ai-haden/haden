using Haden.RobotBehavior;
using Haden.Simulation;
using NUnit.Framework;

namespace Haden.ConsoleTests
{
    [TestFixture]
    public class TripletSeekSimulationTests
    {
        [Test]
        public void Controller_FlatReadingsEscalateProbe_ThenEvidenceResetsIt()
        {
            var controller = new TripletSeekController(new TripletSeekOptions { ProbeFlatLimit = 2 });
            var first = controller.Advance(20, 20, 20);
            Assert.That(first.LeftPower, Is.Zero);
            Assert.That(first.RightPower, Is.Zero);
            controller.Advance(20, 20, 20);
            Assert.That(controller.AdaptiveProbeDegrees, Is.EqualTo(28));
            var evidence = controller.Advance(50, 20, 20);
            Assert.That(evidence.HasEvidence, Is.True);
            Assert.That(evidence.RightPower, Is.GreaterThan(evidence.LeftPower));
            Assert.That(controller.AdaptiveProbeDegrees, Is.EqualTo(20));
        }

        [TestCase(-30)]
        [TestCase(30)]
        public void DirectionalLight_UsesSharedControllerToImproveReading(double source)
        {
            var simulation = new TripletSeekSimulation(new TripletSeekOptions());
            var result = simulation.Run(new TripletSeekScenario { SourceHeadingDegrees = source });
            Assert.That(result.SeekCount, Is.GreaterThan(0));
            Assert.That(result.BestLight, Is.GreaterThan(70));
        }

        [Test]
        public void FlatField_HoldsBeforeExploring()
        {
            var simulation = new TripletSeekSimulation(new TripletSeekOptions { PeakConfirmTicks = 100 });
            var result = simulation.Run(new TripletSeekScenario { Intensity = 0, Iterations = 12 });
            Assert.That(result.HoldCount, Is.GreaterThan(0));
            Assert.That(result.ExplorationCount, Is.GreaterThan(0));
            Assert.That(result.FlipCount, Is.GreaterThan(0));
        }

        [Test]
        public void NoisyScenario_IsRepeatableAcrossRuns()
        {
            var simulation = new TripletSeekSimulation(new TripletSeekOptions());
            var scenario = new TripletSeekScenario { NoiseAmplitude = 3, Seed = 42 };
            var first = simulation.Run(scenario);
            var second = simulation.Run(scenario);
            Assert.That(second.FinalHeadingDegrees, Is.EqualTo(first.FinalHeadingDegrees));
            Assert.That(second.FinalLight, Is.EqualTo(first.FinalLight));
        }
    }
}
