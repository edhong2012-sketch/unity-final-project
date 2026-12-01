using System.Collections.Generic;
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

        public BodyCondition Condition { get; private set; }
        internal HospitalGuard[] HospitalGuards => hospital.Guards;
        internal List<string> Carried { get; private set; }
        internal bool InInventory => hud?.IsOpen == true;
        RaidHud hud;
        RaidVision vision;
        RaidItem treatment;
        BodyRegion treatmentRegion;
        float treatmentLeft;
        bool grenadeReady;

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
            if (hospital)
            {
                Condition = new BodyCondition(balance);
                Carried = OperationsMenu.ActiveKit ?? RaidInventory.Kit();
                vision = new RaidVision(worldCamera);
            }
            hud = new RaidHud(this, hospital);
            hud.Update(1, 1, Condition, false);
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGLInput is in an engine module our assemblies do not reference; link.xml keeps it.
            System.Type.GetType("UnityEngine.WebGLInput, UnityEngine.WebGLModule")
                ?.GetProperty("stickyCursorLock")?.SetValue(null, false);
#endif
            var date = rec.canvas.transform.Find("Date")?.GetComponent<TMP_Text>();
            if (date) date.text = System.DateTime.Now.ToString("MMM dd yyyy").ToUpperInvariant();
            AddVhsButton();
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
                if (InInventory) hud.Close();
                hud?.Update(aim.Remaining, Stamina.Value, Condition, false);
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
            if (damage <= 0 || !hospital || Paused) return;
            var region = (BodyRegion)Mathf.Min(14, Mathf.FloorToInt(rng.Value() * 15));
            Condition.Hit(region, damage);
            hospital.OnConditionDamage();
        }

        public void ReceiveGrenadeShock(float damage)
        {
            if (!hospital || Paused) return;
            Condition.ReceiveShock();
            Condition.Blast(damage);
            VhsController.Pulse(balance.vhsShockGlitchSeconds);
            hospital.OnConditionDamage();
        }

        public void ToggleInventory()
        {
            if (InInventory) CloseInventory();
            else if (hospital && hospital.HasDeployed && hospital.Run.Result == HospitalResult.InProgress)
            {
                if (Paused) Resume();
                OpenInventory(null);
            }
        }

        internal void OpenInventory(RaidSupplies.Source source)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Aiming = false;
            grenadeReady = false;
            hud.Show(Carried, source, Condition, balance.raidSlots, CloseInventory, StartTreatment);
        }

        void CloseInventory()
        {
            hud.Close();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        bool StartTreatment(RaidItem item, BodyRegion region)
        {
            if (treatmentLeft > 0 || !Condition.CanTreat(item, region) ||
                !Carried.Contains(item.ToString())) return false;
            treatment = item;
            treatmentRegion = region;
            treatmentLeft = item switch
            {
                RaidItem.Bandage => balance.bandageSeconds,
                RaidItem.SurgicalKit => balance.surgicalSeconds,
                _ => balance.medkitSeconds
            };
            Notify("Applying " + RaidInventory.Label(item));
            return true;
        }

        void QuickHeal()
        {
            foreach (var item in new[] { RaidItem.Bandage, RaidItem.SurgicalKit, RaidItem.Medkit })
            {
                for (int i = 0; i < balance.bodyRegionHp.Length; i++)
                    if (StartTreatment(item, (BodyRegion)i)) return;
            }
        }

        void TickTreatment(float dt)
        {
            if (treatmentLeft <= 0) return;
            treatmentLeft = Mathf.Max(0, treatmentLeft - dt);
            if (treatmentLeft > 0) return;
            if (Carried.Contains(treatment.ToString()) && Condition.Treat(treatment, treatmentRegion))
            {
                Carried.Remove(treatment.ToString());
                Notify("Treatment complete");
            }
            else Notify("Treatment interrupted");
        }

        void AddVhsButton()
        {
            TMP_Text label = null;
            label = new DeskUi(rec.font).Button(pausePanel.transform, VhsLabel(VhsController.Intensity),
                new Rect(290, 620, 225, 48), () => label.text = VhsLabel(VhsController.NextIntensity()))
                .GetComponentInChildren<TMP_Text>();
        }

        static string VhsLabel(float intensity) => $"VHS  {Mathf.RoundToInt(intensity * 100)}%";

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

        void OnDestroy() => vision?.Dispose();

        void OnApplicationFocus(bool focus)
        {
            if (!focus && isActiveAndEnabled) SetPaused(true);
        }

        void Update()
        {
            if (Paused) return;
            if (InInventory && (input.Inventory || input.Pause))
            {
                CloseInventory();
                return;
            }
            if (!InInventory && hospital && input.Inventory)
            {
                OpenInventory(null);
                return;
            }
            if (!InInventory && (input.Pause || Cursor.lockState != CursorLockMode.Locked))
            {
                SetPaused(true);
                return;
            }

            float dt = Time.deltaTime;
            elapsed += dt;
            Fire.Tick(dt);
            if (hospital)
            {
                if (Condition.Tick(dt, hospital.InGas)) hospital.OnConditionDamage(false);
                if (Paused) return;
                TickTreatment(dt);
                if (!InInventory && input.QuickHeal) QuickHeal();
                vision.Update(Condition.Pain || Condition.Shock, Condition.Shock,
                    balance.injurySaturation, balance.shockBlur);
            }
            Aiming = !InInventory && !grenadeReady && treatmentLeft == 0 && input.Aim && Fire.ReloadLeft == 0 && !motor.Diving;
            if (!InInventory) look.Turn(input.Look);
            bool sprint = !InInventory && input.Sprint && Condition?.Pain != true && Condition?.CanSprint != false && treatmentLeft == 0;
            motor.Tick(dt, InInventory ? Vector2.zero : input.Move, sprint, Aiming,
                !InInventory && input.Crouch, !InInventory && input.ProneDive,
                Condition?.MovementMultiplier ?? 1, treatmentLeft > 0 ? balance.crouchWalk : float.PositiveInfinity);
            Aiming &= !motor.Diving;
            aim.Tick(dt, Aiming);
            kick = Mathf.MoveTowards(kick, 0, dt * weapon.recovery);
            look.PositionEye(dt, motor, input.Lean, Aiming, kick);
            worldCamera.fieldOfView = Mathf.Lerp(worldCamera.fieldOfView,
                Aiming ? balance.adsFov : balance.worldFov, dt / balance.adsTime);

            if (!InInventory) UpdateWeapon(dt);
            else muzzle.enabled = false;
            hud.Update(aim.Remaining, Stamina.Value, Condition, !InInventory);
            rec.text = "<color=#d05d4d>●</color> REC  " + System.TimeSpan.FromSeconds(elapsed).ToString(@"hh\:mm\:ss");
            compass.text = $"{Mathf.Repeat(look.Yaw, 360):000}°   /   ST. ALDRIC";
            if (hospital) hospital.Tick(dt, !InInventory && input.InteractPressed, !InInventory && input.InteractHeld);
            else objective.gameObject.SetActive(elapsed < balance.objectiveDuration);
            message.text = elapsed < noticeUntil ? notice : "";
        }

        void UpdateWeapon(float dt)
        {
            if (hospital && input.Grenade && treatmentLeft <= 0)
            {
                grenadeReady = !grenadeReady && Carried.Contains(nameof(RaidItem.Grenade));
                Notify(grenadeReady ? "Blast grenade ready  /  LMB throw" : "Halden K7");
                return;
            }
            if (grenadeReady && input.Fire(false))
            {
                if (Carried.Remove(nameof(RaidItem.Grenade))) RaidGrenade.Throw(this);
                grenadeReady = false;
                return;
            }

            if (input.TacticalDevice) flashlight.enabled = !flashlight.enabled;
            if (input.CycleFireMode)
            {
                Fire.Auto = !Fire.Auto;
                Notify(Fire.Auto ? "Automatic" : "Semi automatic");
            }
            if (input.MagazineCheckStarted) Notify(Fire.Check());
            if (input.Reload && treatmentLeft <= 0 && !grenadeReady && Fire.Rounds < weapon.capacity && Fire.ReloadLeft == 0)
            {
                if (!hospital || Carried.Remove(nameof(RaidItem.Ammunition))) Fire.Reload();
                else Notify("No spare magazines");
            }
            if (!grenadeReady && input.Fire(Fire.Auto) && !input.HandlingMagazine) Shoot();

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
            float sway = EffectiveSway;
            pose += new Vector3(Mathf.Sin(elapsed) * sway * balance.tiredSway,
                Mathf.Cos(elapsed) * sway * balance.tiredSway, -kick * .015f);
            gun.localPosition = Vector3.Lerp(gun.localPosition, pose, dt / balance.adsTime);
            gun.localRotation = Quaternion.Slerp(gun.localRotation, rotation, dt / balance.adsTime);
            muzzle.enabled = elapsed < flashUntil;
        }

        public void ChangeStance(Stance next) => motor.ChangeStance(next);

        float EffectiveSway => aim.Sway + (Condition?.SwayMultiplier ?? 1) - 1;

        public void Shoot()
        {
            if (Paused || InInventory || treatmentLeft > 0 || grenadeReady || motor.BlocksFiring || !Fire.Fire()) return;
            if (hospital) hospital.HearShot(transform.position);

            float spread = Aiming ? weapon.adsSpread : weapon.hipSpread;
            Quaternion dispersion = Quaternion.Euler((rng.Value() * 2 - 1) * spread,
                (rng.Value() * 2 - 1) * spread, 0);
            var swayAngle = Mathf.Atan2(balance.tiredSway * EffectiveSway, ads.z) * Mathf.Rad2Deg;
            var sightSway = Aiming ? Quaternion.Euler(-Mathf.Cos(elapsed) * swayAngle, Mathf.Sin(elapsed) * swayAngle, 0)
                : Quaternion.identity;
            var direction = worldCamera.transform.rotation * sightSway * dispersion * Vector3.forward;
            if (Physics.Raycast(worldCamera.transform.position, direction, out var hit, weapon.maxRange,
                motor.ObstructionMask, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<TrainingTarget>();
                if (target) target.Hit(Fire.Damage(hit.distance));
                else if (hospital)
                {
                    var guard = hit.collider.GetComponentInParent<HospitalGuard>();
                    if (guard) guard.ReceiveHit(Fire.Damage(hit.distance), hit.point, direction);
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
