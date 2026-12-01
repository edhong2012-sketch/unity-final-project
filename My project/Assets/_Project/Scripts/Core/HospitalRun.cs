using System;

namespace LowSignal.Core
{
    public enum HospitalStage { Entry, Keycard, Lab, Sample, Extraction }
    public enum HospitalResult { InProgress, Extracted, MissingSample, Killed }

    public sealed class HospitalRun
    {
        readonly float extractionSeconds;
        float remainingCondition;

        public HospitalRun(float condition, float extractionSeconds)
        {
            remainingCondition = condition;
            this.extractionSeconds = extractionSeconds;
        }

        public HospitalStage Stage { get; private set; }
        public HospitalResult Result { get; private set; }
        public bool HasKeycard => Stage >= HospitalStage.Lab;
        public bool HasSample => Stage == HospitalStage.Extraction;
        public float HoldTimeLeft { get; private set; }

        public void EnterHospital()
        {
            if (Result == HospitalResult.InProgress && Stage == HospitalStage.Entry)
                Stage = HospitalStage.Keycard;
        }

        public void TakeKeycard()
        {
            if (Result == HospitalResult.InProgress && Stage <= HospitalStage.Keycard)
                Stage = HospitalStage.Lab;
        }

        public void EnterLab()
        {
            if (Result == HospitalResult.InProgress && Stage == HospitalStage.Lab)
                Stage = HospitalStage.Sample;
        }

        public void TakeSample()
        {
            if (Result == HospitalResult.InProgress && Stage == HospitalStage.Sample)
                Stage = HospitalStage.Extraction;
        }

        // The case left the player's inventory (moved into a container): go back to the sample objective.
        public void LoseSample()
        {
            if (Stage == HospitalStage.Extraction && Result == HospitalResult.InProgress) Stage = HospitalStage.Sample;
        }

        public void TickExtraction(float dt, bool holding, bool survival = false)
        {
            if (Result != HospitalResult.InProgress) return;
            if ((!survival && !HasKeycard) || !holding)
            {
                HoldTimeLeft = 0;
                return;
            }

            if (HoldTimeLeft <= 0) HoldTimeLeft = extractionSeconds;
            HoldTimeLeft = Math.Max(0, HoldTimeLeft - dt);
            if (HoldTimeLeft == 0)
                Result = survival || HasSample ? HospitalResult.Extracted : HospitalResult.MissingSample;
        }

        public void InterruptExtraction() => HoldTimeLeft = 0;

        public void Kill()
        {
            if (Result == HospitalResult.InProgress) Result = HospitalResult.Killed;
        }

        public void TakeDamage(float damage)
        {
            if (Result != HospitalResult.InProgress || damage <= 0) return;
            remainingCondition -= damage;
            HoldTimeLeft = 0;
            if (remainingCondition <= 0) Result = HospitalResult.Killed;
        }
    }
}
