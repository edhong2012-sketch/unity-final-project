using LowSignal.Core;
using TMPro;
using UnityEngine;

namespace LowSignal
{
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerLook), typeof(PlayerInputRouter))]
    public sealed class FpsPrototype : MonoBehaviour
    {
        public GameBalance balance;
        public WeaponDef weapon;
        public Transform eye, gun;
        public Camera worldCamera;
        public Light flashlight, muzzle;
        public TMP_Text rec, compass, objective, message, instructions, headBobLabel;
        public GameObject pausePanel;
        [SerializeField] HospitalEncounter hospital;

        public Stance CurrentStance => motor.Stance;
        public StaminaModel Stamina => motor.Stamina;
        public FireModel Fire { get; private set; }
        public bool Paused { get; private set; } = true;
        public bool Aiming { get; private set; }
        public bool Sprinting => !Paused && motor.Sprinting;

        PlayerMotor motor;
        PlayerLook look;
        PlayerInputRouter input;
        AimEnduranceModel aim;
        IRandom rng;
        float noticeUntil, elapsed, kick, flashUntil;
        float? timeScaleBeforePause;
        string notice = "";

        readonly Vector3 hip = new Vector3(.23f, -.24f, .45f);
        readonly Vector3 ads = new Vector3(0, -.095f, .36f);

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            look = GetComponent<PlayerLook>();
            input = GetComponent<PlayerInputRouter>();
            motor.Initialize(balance);
            look.Initialize(balance, eye);
            input.Initialize(balance.magHold);
            aim = new AimEnduranceModel(balance);
            Fire = new FireModel(weapon);
            rng = new SeededRandom(417);
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.stickyCursorLock = false;
#endif
            UpdateHeadBobLabel();
        }

        void OnEnable() => SetPaused(true);

        public void SetPaused(bool paused)
        {
            Paused = paused;
            pausePanel.SetActive(paused);
            input.SetGameplayEnabled(!paused);
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;

            message.enabled = !paused;
            if (paused)
            {
                if (hospital) hospital.ShowMenu();
                timeScaleBeforePause ??= Time.timeScale;
                Time.timeScale = 0;
                Aiming = false;
                muzzle.enabled = false;
            }
            else RestoreTimeScale();
        }

        void RestoreTimeScale()
        {
            if (!timeScaleBeforePause.HasValue) return;
            Time.timeScale = timeScaleBeforePause.Value;
            timeScaleBeforePause = null;
        }

        public void Resume() => SetPaused(false);

        public void AttachHospital(HospitalEncounter encounter) => hospital = encounter;

        public void ReceiveHospitalHit(float damage)
        {
            if (hospital && !Paused) hospital.ReceiveHit(damage);
        }

        public void ToggleHeadBob()
        {
            look.HeadBob = !look.HeadBob;
            UpdateHeadBobLabel();
        }

        void UpdateHeadBobLabel() => headBobLabel.text = look.HeadBob ? "HEAD BOB  ON" : "HEAD BOB  OFF";

        void OnDisable()
        {
            RestoreTimeScale();
            input.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && isActiveAndEnabled) SetPaused(true);
        }

        void Update()
        {
            if (Paused) return;
            if (input.Pause || Cursor.lockState != CursorLockMode.Locked)
            {
                SetPaused(true);
                return;
            }

            float dt = Time.deltaTime;
            elapsed += dt;
            Fire.Tick(dt);
            Aiming = input.Aim && Fire.ReloadLeft == 0 && !motor.Diving;

            look.Turn(input.Look);
            motor.Tick(dt, input.Move, input.Sprint, Aiming, input.Crouch, input.ProneDive);
            Aiming &= !motor.Diving;
            aim.Tick(dt, Aiming);
            kick = Mathf.MoveTowards(kick, 0, dt * weapon.recovery);
            look.PositionEye(dt, motor, input.Lean, Aiming, kick);
            worldCamera.fieldOfView = Mathf.Lerp(worldCamera.fieldOfView,
                Aiming ? balance.adsFov : balance.worldFov, dt / balance.adsTime);

            UpdateWeapon(dt);
            rec.text = "<color=#d05d4d>●</color> REC  " + System.TimeSpan.FromSeconds(elapsed).ToString(@"hh\:mm\:ss");
            compass.text = $"{Mathf.Repeat(look.Yaw, 360):000}°   /   ST. ALDRIC";
            if (hospital) hospital.Tick(dt, input.InteractPressed, input.InteractHeld);
            else objective.gameObject.SetActive(elapsed < balance.objectiveDuration);
            message.text = elapsed < noticeUntil ? notice : "";
        }

        void UpdateWeapon(float dt)
        {
            if (input.TacticalDevice) flashlight.enabled = !flashlight.enabled;
            if (input.CycleFireMode)
            {
                Fire.Auto = !Fire.Auto;
                Notify(Fire.Auto ? "Automatic" : "Semi automatic");
            }
            if (input.MagazineCheckStarted) Notify(Fire.Check());
            if (input.Reload) Fire.Reload();
            if (input.Fire(Fire.Auto) && !input.HandlingMagazine) Shoot();

            Vector3 pose = Aiming ? ads : hip;
            Quaternion rotation = Quaternion.identity;
            if (Fire.ReloadLeft > 0)
            {
                pose += Vector3.down * .22f;
                rotation = Quaternion.Euler(15, 0, -25);
            }
            else if (input.CheckingMagazine)
            {
                pose += Vector3.up * .02f;
                rotation = Quaternion.Euler(0, 0, 40);
            }
            pose += new Vector3(Mathf.Sin(elapsed) * aim.Sway * balance.tiredSway, 0, -kick * .015f);
            gun.localPosition = Vector3.Lerp(gun.localPosition, pose, dt / balance.adsTime);
            gun.localRotation = Quaternion.Slerp(gun.localRotation, rotation, dt / balance.adsTime);
            muzzle.enabled = elapsed < flashUntil;
        }

        public void ChangeStance(Stance next) => motor.ChangeStance(next);

        public void Shoot()
        {
            if (Paused || motor.BlocksFiring || !Fire.Fire()) return;
            if (hospital) hospital.HearShot(transform.position);

            float spread = Aiming ? weapon.adsSpread : weapon.hipSpread;
            Quaternion dispersion = Quaternion.Euler((rng.Value() * 2 - 1) * spread,
                (rng.Value() * 2 - 1) * spread, 0);
            var direction = worldCamera.transform.rotation * dispersion * Vector3.forward;
            if (Physics.Raycast(worldCamera.transform.position, direction, out var hit, weapon.maxRange,
                motor.ObstructionMask, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<TrainingTarget>();
                if (target) target.Hit(Fire.Damage(hit.distance));
                else if (hospital)
                {
                    var guard = hit.collider.GetComponentInParent<HospitalGuard>();
                    if (guard) guard.ReceiveHit(Fire.Damage(hit.distance));
                }
            }
            kick += weapon.recoil;
            look.AddRecoilYaw((rng.Value() * 2 - 1) * weapon.recoilSide);
            flashUntil = elapsed + weapon.flashDuration;
        }

        void Notify(string text)
        {
            notice = text;
            noticeUntil = elapsed + balance.magTextDuration;
        }
    }
}
