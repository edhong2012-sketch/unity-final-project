using LowSignal.Core;
using NUnit.Framework;

namespace LowSignal.Tests
{
    public sealed class HospitalRunTests
    {
        [Test]
        public void SampleRequiresLabAndKeycard()
        {
            var run = new HospitalRun(100, 5);
            run.EnterLab();
            run.TakeSample();
            Assert.That(run.Stage, Is.EqualTo(HospitalStage.Entry));

            run.EnterHospital();
            Assert.That(run.Stage, Is.EqualTo(HospitalStage.Keycard));
            run.TakeKeycard();
            Assert.That(run.HasKeycard, Is.True);
            run.EnterLab();
            run.TakeSample();
            Assert.That(run.HasSample, Is.True);
        }

        [Test]
        public void DamageAndReleasingInteractResetExtraction()
        {
            var run = new HospitalRun(100, 5);
            run.TakeKeycard();
            run.EnterLab();
            run.TakeSample();
            run.TickExtraction(4, true);
            run.TickExtraction(0, false);
            Assert.That(run.HoldTimeLeft, Is.Zero);

            run.TickExtraction(4, true);
            run.TakeDamage(1);
            Assert.That(run.HoldTimeLeft, Is.Zero);

            run.TickExtraction(4, true);
            Assert.That(run.Result, Is.EqualTo(HospitalResult.InProgress));
            run.TickExtraction(1, true);
            Assert.That(run.Result, Is.EqualTo(HospitalResult.Extracted));
        }

        [Test]
        public void ExtractionWithoutTheSampleFails()
        {
            var run = new HospitalRun(100, 5);
            run.TickExtraction(5, true);
            Assert.That(run.Result, Is.EqualTo(HospitalResult.InProgress));
            run.TakeKeycard();
            run.TickExtraction(5, true);
            Assert.That(run.Result, Is.EqualTo(HospitalResult.MissingSample));
        }

        [Test]
        public void FatalDamageEndsTheRun()
        {
            var run = new HospitalRun(100, 5);
            run.TakeKeycard();
            run.TakeDamage(100);
            run.TickExtraction(5, true);
            Assert.That(run.Result, Is.EqualTo(HospitalResult.Killed));
        }
    }
}
