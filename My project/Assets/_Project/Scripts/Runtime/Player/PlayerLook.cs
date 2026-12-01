using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    public sealed class PlayerLook : MonoBehaviour
    {
        GameBalance balance;
        Transform eye;
        float pitch, lean, bobPhase;

        public float Yaw { get; private set; }
        public bool HeadBob { get; set; }
        public float Sensitivity { get; set; } = 1;
        public bool InvertY { get; set; }

        public void Initialize(GameBalance tuning, Transform pivot)
        {
            balance = tuning;
            eye = pivot;
            Yaw = transform.eulerAngles.y;
            HeadBob = balance.headBob;
        }

        public void Turn(Vector2 delta)
        {
            float scale = balance.lookSensitivity * Sensitivity;
            Yaw += delta.x * scale;
            pitch = Mathf.Clamp(pitch - delta.y * scale * (InvertY ? -1 : 1), -balance.pitchLimit, balance.pitchLimit);
            transform.rotation = Quaternion.Euler(0, Yaw, 0);
        }

        public void AddRecoilYaw(float delta) => Yaw += delta;

        public void PositionEye(float dt, PlayerMotor motor, float requestedLean, bool aiming, float kick)
        {
            bool prone = motor.Stance == Stance.Prone;
            bool bobbing = HeadBob && motor.MovingOnGround && !aiming && !motor.Diving;
            if (bobbing) bobPhase += dt * balance.bobFrequency;
            float bob = bobbing ? Mathf.Sin(bobPhase) * balance.bobAmount : 0;
            float height = motor.EyeHeight + bob;

            lean = Mathf.Lerp(lean, requestedLean, dt * balance.motionResponse);
            float offset = prone ? 0 : lean * balance.leanOffset;
            float roll = lean;
            Vector3 origin = transform.position + Vector3.up * height;
            if (offset != 0 && Physics.SphereCast(origin, balance.leanProbe, transform.right * Mathf.Sign(offset),
                out var wall, Mathf.Abs(offset), motor.ObstructionMask, QueryTriggerInteraction.Ignore))
            {
                float allowed = Mathf.Clamp01((wall.distance - balance.leanProbe) / Mathf.Abs(offset));
                offset *= allowed;
                roll *= allowed;
            }

            eye.localPosition = new Vector3(offset, height, 0);
            eye.localRotation = Quaternion.Euler(pitch - kick, 0, -roll * (prone ? balance.proneLeanAngle : balance.leanAngle));
        }
    }
}
