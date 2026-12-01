using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        CharacterController controller;
        GameBalance balance;
        float verticalSpeed, transitionElapsed, transitionDuration, diveRemaining;
        float fromEye, fromCapsule, targetCapsule;
        Vector3 diveDirection;
        bool sprintExhausted;

        public Stance Stance { get; private set; }
        public StaminaModel Stamina { get; private set; }
        public float EyeHeight { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Diving => diveRemaining > 0;
        public bool Transitioning => transitionElapsed < transitionDuration;
        public bool BlocksFiring => Diving || (Transitioning && Stance == Stance.Prone);
        public bool MovingOnGround { get; private set; }
        public int ObstructionMask => ~(1 << gameObject.layer);

        public void Initialize(GameBalance tuning)
        {
            balance = tuning;
            controller = GetComponent<CharacterController>();
            Stamina = new StaminaModel(balance);
            EyeHeight = balance.standEye;
            controller.radius = balance.radius;
            controller.skinWidth = balance.controllerSkinWidth;
            controller.minMoveDistance = 0;
            ResizeCapsule(balance.standHeight);
        }

        // Total carried weight; above 20 kg it slows movement and shortens sprint (GDD 3.2).
        public float CarriedWeightKg { get; set; }

        public void Tick(float dt, Vector2 move, bool sprintHeld, bool aiming, bool crouch, bool proneDive,
            float speedMultiplier = 1, float speedLimit = float.PositiveInfinity)
        {
            if (dt <= 0) return;

            bool wantsSprint = sprintHeld && move.x == 0 && move.y > 0;
            if (!wantsSprint) sprintExhausted = false;
            Sprinting = wantsSprint && !sprintExhausted && !Transitioning && !Diving
                && StanceRules.CanSprint(Stance, move.x, move.y, aiming, Stamina.Value);

            if (proneDive && !Transitioning && !Diving)
            {
                if (Sprinting && controller.isGrounded && Stamina.Dive())
                {
                    diveRemaining = balance.diveDuration;
                    diveDirection = transform.forward;
                    ChangeStance(Stance.Prone, balance.diveDuration);
                }
                else ChangeStance(Stance == Stance.Prone ? Stance.Stand : Stance.Prone);
            }
            else if (crouch && !Diving)
            {
                ChangeStance(Stance == Stance.Crouch ? Stance.Stand : Stance.Crouch);
            }

            Sprinting = Sprinting && Stance == Stance.Stand && !Transitioning && !Diving;
            float sprintTime = Sprinting ? Stamina.ConsumeSprint(dt, CarriedWeightKg) : 0;
            if (Sprinting && Stamina.Value <= 0) sprintExhausted = true;
            Stamina.Tick(dt - sprintTime, false);

            bool grounded = controller.isGrounded;
            UpdateStance(dt);
            Vector3 direction = transform.right * move.x + transform.forward * move.y;
            float moveTime = dt - Mathf.Min(dt, diveRemaining);
            float speed = StanceRules.Speed(balance, Stance, aiming, false, CarriedWeightKg);
            speed = Mathf.Min(speed * speedMultiplier, speedLimit);
            Vector3 displacement = direction * (speed * moveTime + (StanceRules.Speed(balance, Stance.Stand, false, true, CarriedWeightKg) - speed) * sprintTime);

            if (Diving)
            {
                float divingTime = dt - moveTime;
                displacement += diveDirection * (balance.diveDistance * divingTime / balance.diveDuration);
                diveRemaining = Mathf.Max(0, diveRemaining - dt);
            }
            else if (Stance == Stance.Prone && grounded && displacement.sqrMagnitude > 0
                && !HasGroundAhead(displacement))
            {
                displacement = Vector3.zero;
            }

            verticalSpeed = grounded ? -balance.gravity * dt : verticalSpeed - balance.gravity * dt;
            controller.stepOffset = grounded && Stance != Stance.Prone && CanStep(displacement)
                ? balance.step : 0;
            Vector3 before = transform.position;
            controller.Move(displacement + Vector3.up * verticalSpeed * dt);
            Vector3 traveled = transform.position - before;
            MovingOnGround = controller.isGrounded && (traveled.x != 0 || traveled.z != 0);
        }

        public void ChangeStance(Stance next) => ChangeStance(next, StanceRules.Transition(balance, Stance, next));

        void ChangeStance(Stance next, float duration)
        {
            if (next == Stance || Transitioning || !HasHeadroom(CapsuleHeight(next))) return;
            fromEye = EyeHeight;
            fromCapsule = controller.height;
            targetCapsule = CapsuleHeight(next);
            transitionElapsed = 0;
            transitionDuration = duration;
            Stance = next;
        }

        void UpdateStance(float dt)
        {
            if (!Transitioning) return;
            float elapsed = Mathf.Min(transitionDuration, transitionElapsed + dt);
            float progress = Mathf.SmoothStep(0, 1, elapsed / transitionDuration);
            float height = Mathf.Lerp(fromCapsule, targetCapsule, progress);
            if (!HasHeadroom(height)) return;

            transitionElapsed = elapsed;
            EyeHeight = Mathf.Lerp(fromEye, Stance == Stance.Stand ? balance.standEye
                : Stance == Stance.Crouch ? balance.crouchEye : balance.proneEye, progress);
            ResizeCapsule(height);
        }

        float CapsuleHeight(Stance stance) => stance == Stance.Stand ? balance.standHeight
            : stance == Stance.Crouch ? balance.crouchHeight : balance.proneHeight;

        bool HasHeadroom(float height)
        {
            if (height <= controller.height) return true;
            float radius = controller.radius;
            Vector3 top = transform.position + Vector3.up * (controller.height - controller.radius);
            return !Physics.CheckCapsule(top, top + Vector3.up * (height - controller.height + controller.skinWidth),
                radius, ObstructionMask, QueryTriggerInteraction.Ignore);
        }

        bool CanStep(Vector3 displacement)
        {
            if (displacement.sqrMagnitude == 0) return false;

            // PhysX lifts the capsule before moving it sideways. Under a low ceiling,
            // move at ground level so the temporary step lift does not block the passage.
            Vector3 raisedTop = transform.position + Vector3.up
                * (controller.height - controller.radius + balance.step + controller.skinWidth);
            return !Physics.CheckCapsule(raisedTop, raisedTop + displacement,
                controller.radius, ObstructionMask, QueryTriggerInteraction.Ignore);
        }

        bool HasGroundAhead(Vector3 displacement)
        {
            Vector3 probe = transform.position + displacement + displacement.normalized * controller.radius
                + Vector3.up * balance.step;
            return Physics.Raycast(probe, Vector3.down, balance.step * 2, ObstructionMask, QueryTriggerInteraction.Ignore);
        }

        void ResizeCapsule(float height)
        {
            controller.stepOffset = 0;
            controller.height = height;
            controller.center = Vector3.up * (height * .5f);
        }
    }
}
