using System;

namespace LowSignal.Core
{
    public enum HospitalGuardState { Patrol, Investigate, Combat, Search, Down }

    public sealed class HospitalGuardRules
    {
        readonly HospitalGuardDef definition;
        readonly IRandom random;
        float detection, timeInState, shotDelay, durability;

        public HospitalGuardState State { get; private set; }

        public HospitalGuardRules(HospitalGuardDef definition, IRandom random)
        {
            this.definition = definition;
            this.random = random;
            durability = definition.durability;
        }

        public bool Hear(float planarDistance, float height, float radius)
        {
            if (State != HospitalGuardState.Patrol && State != HospitalGuardState.Investigate)
                return false;
            if (planarDistance > radius || Math.Abs(height) > definition.hearingHeight)
                return false;

            Enter(HospitalGuardState.Investigate);
            return true;
        }

        public void TakeHit(float damage)
        {
            if (State == HospitalGuardState.Down || damage <= 0f) return;
            durability = Math.Max(0f, durability - damage);
            if (durability == 0f) Enter(HospitalGuardState.Down);
        }

        public bool Tick(float deltaTime, bool visible, float distance, Stance stance, bool sprinting,
            bool flashlight)
        {
            if (State == HospitalGuardState.Down || deltaTime <= 0f) return false;

            timeInState += deltaTime;
            if (!visible)
            {
                detection = Math.Max(0f, detection - deltaTime * definition.detectionDecay);
                if (State == HospitalGuardState.Combat)
                    Enter(HospitalGuardState.Search);
                else if ((State == HospitalGuardState.Investigate && timeInState >= definition.investigateSeconds) ||
                         (State == HospitalGuardState.Search && timeInState >= definition.searchSeconds))
                {
                    Enter(HospitalGuardState.Patrol);
                }
                return false;
            }

            if (State != HospitalGuardState.Combat)
            {
                var exposure = StanceMultiplier(stance, definition.crouchExposure, definition.proneExposure);
                if (sprinting) exposure *= definition.sprintExposure;
                if (flashlight) exposure *= definition.flashlightExposure;
                exposure *= Math.Max(definition.distanceExposureFloor, 1f - distance / definition.sightRange);
                detection += deltaTime * exposure / definition.noticeSeconds;
                if (State != HospitalGuardState.Search && detection < 1f) return false;

                Enter(HospitalGuardState.Combat);
                shotDelay = definition.warningSeconds;
                return false;
            }

            if (distance > definition.attackRange)
            {
                shotDelay = Math.Max(shotDelay, definition.warningSeconds);
                return false;
            }

            shotDelay -= deltaTime;
            if (shotDelay > 0f) return false;

            shotDelay = definition.attackInterval;
            return true;
        }

        public bool AttackHits(float distance, Stance stance, bool sprinting)
        {
            float fraction = Math.Clamp(distance / definition.attackRange, 0f, 1f);
            float chance = definition.closeAccuracy + (definition.farAccuracy - definition.closeAccuracy) * fraction;
            chance *= StanceMultiplier(stance, definition.crouchAccuracy, definition.proneAccuracy);
            if (sprinting) chance *= definition.sprintAccuracy;
            return random.Value() < chance;
        }

        void Enter(HospitalGuardState state)
        {
            State = state;
            timeInState = 0f;
        }

        static float StanceMultiplier(Stance stance, float crouch, float prone)
        {
            switch (stance)
            {
                case Stance.Crouch: return crouch;
                case Stance.Prone: return prone;
                default: return 1f;
            }
        }
    }
}
