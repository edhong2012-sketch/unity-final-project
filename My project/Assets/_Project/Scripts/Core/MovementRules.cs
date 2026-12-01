using System;

namespace LowSignal.Core
{
    // Pure C# contract; GameBalance supplies the live, serialized tuning values.
    public interface IMovementBalance
    {
        float Walk { get; }
        float AdsWalk { get; }
        float CrouchWalk { get; }
        float ProneWalk { get; }
        float Sprint { get; }
        float SprintDuration { get; }
        float RegenDelay { get; }
        float RegenDuration { get; }
        float DiveCost { get; }
        float AimDuration { get; }
        float AimRamp { get; }
        float AimRecovery { get; }
        float CrouchTransition { get; }
        float ProneTransition { get; }
        float StandProneTransition { get; }
        float UnpenalizedWeightKg { get; }
        float MaximumPenaltyWeightKg { get; }
        float MaximumWeightPenalty { get; }
    }

    public enum Stance { Stand, Crouch, Prone }

    public sealed class StaminaModel
    {
        readonly IMovementBalance balance;
        float rest;
        public float Value { get; private set; } = 1;

        public StaminaModel(IMovementBalance balance)
        {
            this.balance = balance ?? throw new ArgumentNullException(nameof(balance));
        }

        public void Tick(float dt, bool sprint, float carriedWeightKg = 0)
        {
            if (dt <= 0) return;
            if (sprint)
            {
                ConsumeSprint(dt, carriedWeightKg);
            }
            else
            {
                // Count only the part of this tick after the regeneration delay.
                float before = rest;
                rest += dt;
                float recoveryTime = Math.Max(0, rest - balance.RegenDelay)
                    - Math.Max(0, before - balance.RegenDelay);
                Value = Math.Min(1, Value + recoveryTime / balance.RegenDuration);
            }
        }

        public float ConsumeSprint(float requestedTime, float carriedWeightKg = 0)
        {
            if (requestedTime <= 0 || Value <= 0) return 0;
            float duration = balance.SprintDuration * StanceRules.WeightMultiplier(balance, carriedWeightKg);
            float available = Value * duration;
            float spent = Math.Min(requestedTime, available);
            Value = spent == available ? 0 : Value - spent / duration;
            rest = 0;
            return spent;
        }

        public bool Dive()
        {
            if (Value < balance.DiveCost) return false;
            Value = Math.Max(0, Value - balance.DiveCost);
            rest = 0;
            return true;
        }
    }

    public sealed class AimEnduranceModel
    {
        readonly IMovementBalance balance;
        public float Seconds { get; private set; }
        public float Remaining => Math.Max(0, 1 - Seconds / (balance.AimDuration + balance.AimRamp));
        public float Sway => Math.Max(0, Math.Min(1, (Seconds - balance.AimDuration) / balance.AimRamp));

        public AimEnduranceModel(IMovementBalance balance)
        {
            this.balance = balance ?? throw new ArgumentNullException(nameof(balance));
        }

        public void Tick(float dt, bool ads)
        {
            if (dt <= 0) return;
            Seconds = Math.Max(0, Math.Min(balance.AimDuration + balance.AimRamp,
                Seconds + dt * (ads ? 1 : -balance.AimRecovery)));
        }
    }

    public static class StanceRules
    {
        public static bool CanSprint(Stance stance, float sideways, float forward, bool ads, float stamina)
            => stance == Stance.Stand && forward > 0 && sideways == 0 && !ads && stamina > 0;

        public static float WeightMultiplier(IMovementBalance balance, float carriedWeightKg)
        {
            float fraction = Math.Max(0, Math.Min(1, (carriedWeightKg - balance.UnpenalizedWeightKg)
                / (balance.MaximumPenaltyWeightKg - balance.UnpenalizedWeightKg)));
            return 1 - fraction * balance.MaximumWeightPenalty;
        }

        public static float Speed(IMovementBalance balance, Stance stance, bool ads, bool sprint,
            float carriedWeightKg = 0)
        {
            float speed = stance == Stance.Prone ? balance.ProneWalk
                : stance == Stance.Crouch ? balance.CrouchWalk
                : ads ? balance.AdsWalk : sprint ? balance.Sprint : balance.Walk;
            return speed * WeightMultiplier(balance, carriedWeightKg);
        }

        public static float Transition(IMovementBalance balance, Stance from, Stance to)
        {
            if (from == to) return 0;
            if (from == Stance.Prone || to == Stance.Prone)
                return from == Stance.Stand || to == Stance.Stand
                    ? balance.StandProneTransition : balance.ProneTransition;
            return balance.CrouchTransition;
        }
    }
}
