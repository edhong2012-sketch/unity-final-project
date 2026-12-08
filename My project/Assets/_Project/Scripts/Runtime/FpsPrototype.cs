using System.Collections.Generic;
using System.Linq;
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
        internal HospitalEncounter Hospital => hospital;
        internal List<string> Carried => Loadout?.items;
        internal Loadout Loadout { get; private set; }
        internal ItemDatabase Items { get; private set; }
        internal bool HasScanner => !string.IsNullOrEmpty(Loadout?.scanner);
        internal bool InInventory => hud?.IsOpen == true;
        internal float FlashBlind { get; set; }
        RaidHud hud;
        public SquadController Squad { get; private set; }
        Footsteps steps;
        // Test-only: agents drive the editor while it is in the background, where focus and pointer
        // lock are lost. When set, those two conditions no longer pause the game. Off by default.
        public static bool KeepRunningUnfocused;
        RaidVision vision;
        MedicalDef treatment;
        BodyRegion treatmentRegion;
        float treatmentLeft;
        GrenadeDef grenadeReady;
        int grenadeChoice;
        readonly WeaponDef[] slotWeapons = new WeaponDef[2];
        readonly FireModel[] slotFire = new FireModel[2];
        readonly MagazineDef[] slotAmmo = new MagazineDef[2];
        int activeSlot;
        ArmorPiece helmet, vest;

        PlayerMotor motor;
        PlayerLook look;
        PlayerInputRouter input;
        AimEnduranceModel aim;
        IRandom rng;
        float noticeUntil, elapsed, kick, flashUntil;
        float? timeScaleBeforePause;
        float worldFov;
        string notice = "";

        readonly Vector3 hip = new Vector3(.23f, -.24f, .45f);
        readonly Vector3 ads = new Vector3(0, -.095f, .36f);

        // The baked occlusion data (T26) describes the static level only. Guards, weapons and loot tested
        // against it were hidden while still in view, so only the generated level is occlusion culled.
        void LimitOcclusionToLevel()
        {
            foreach (var camera in eye.GetComponentsInChildren<Camera>(true))
                if (camera != worldCamera) camera.useOcclusionCulling = false;
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!InGeneratedLevel(renderer.transform)) renderer.allowOcclusionWhenDynamic = false;
        }

        static bool InGeneratedLevel(Transform t)
        {
            for (; t; t = t.parent)
                if (t.name == "Generated") return true;
            return false;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            look = GetComponent<PlayerLook>();
            input = GetComponent<PlayerInputRouter>();
            motor.Initialize(balance);
            look.Initialize(balance, eye);
            input.Initialize(balance.magHold);
            worldFov = balance.worldFov;
            aim = new AimEnduranceModel(balance);
            Fire = new FireModel(weapon);
            rng = new SeededRandom(417);
            if (hospital)
            {
                Condition = new BodyCondition(balance);
                Items = ItemDatabase.Instance;
                Loadout = RaidSession.Carried ?? InventoryRules.BasicKit();
                vision = new RaidVision(worldCamera);
                Squad = new SquadController(this);
                steps = gameObject.AddComponent<Footsteps>();
                EquipFromLoadout();
                ApplySettings(ProfileService.Load(balance).settings);
                LimitOcclusionToLevel();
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

        void ApplySettings(SettingsData settings)
        {
            look.Sensitivity = settings.sensitivity;
            look.InvertY = settings.invertY;
            look.HeadBob = settings.headBob;
            worldFov = settings.fov;
            GameAudio.Configure(settings, balance);
        }

        // Builds runtime weapons for the primary and sidearm slots and armor pieces from the loadout.
        void EquipFromLoadout()
        {
            string[] keys = { Loadout.primary, Loadout.sidearm };
            for (int i = 0; i < 2; i++)
            {
                if (Items.Get(ItemKey.BaseId(keys[i])) is not FirearmDef gun) continue;
                var parts = ItemKey.Parts(keys[i]).Select(id => Items.Get<PartDef>(id)).Where(part => part);
                slotWeapons[i] = WeaponDef.From(gun, parts);
                slotFire[i] = new FireModel(slotWeapons[i]);
                slotAmmo[i] = Items.All<MagazineDef>().FirstOrDefault(mag => mag.calibre == gun.calibre && mag.freeKit)
                    ?? Items.All<MagazineDef>().FirstOrDefault(mag => mag.calibre == gun.calibre);
            }
            activeSlot = slotWeapons[0] ? 0 : 1;
            if (slotWeapons[activeSlot]) SelectWeapon(activeSlot, false);
            helmet = Items.Get<ArmorDef>(ItemKey.BaseId(Loadout.helmet))?.CreatePiece();
            vest = Items.Get<ArmorDef>(ItemKey.BaseId(Loadout.vest))?.CreatePiece();
        }

        void SelectWeapon(int slot, bool notify = true)
        {
            if (!slotWeapons[slot] || (slot == activeSlot && Fire != null && Fire.Def == slotWeapons[slot])) return;
            activeSlot = slot;
            weapon = slotWeapons[slot];
            Fire = slotFire[slot];
            float scale = weapon.weaponClass == WeaponClass.Pistol ? .7f : weapon.weaponClass == WeaponClass.Shotgun ? 1.15f : 1f;
            gun.localScale = Vector3.one * scale;
            if (notify) Notify(weapon.displayName);
        }

        internal MagazineDef LoadedAmmo => hospital ? slotAmmo[activeSlot] : null;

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

        public void ReceiveHospitalHit(float damage, float penetration = 15)
        {
            if (damage <= 0 || !hospital || Paused) return;
            GameAudio.Flat("hit_flesh", .8f);
            var region = (BodyRegion)Mathf.Min(14, Mathf.FloorToInt(rng.Value() * 15));
            ReceiveHit(region, damage, penetration, rng.Value() < .5f);
        }

        // A hit on one region, resolved against the helmet or vest when they cover it (GDD 5.4).
        public void ReceiveHit(BodyRegion region, float damage, float penetration, bool headTop = false)
        {
            if (damage <= 0 || !hospital || Paused) return;
            var armor = helmet != null && helmet.Covers(region, headTop) ? helmet : vest != null && vest.Covers(region, headTop) ? vest : null;
            bool bleed = true;
            if (armor != null)
            {
                var result = ArmorResolver.Resolve(damage, penetration, armor, rng, balance);
                damage = result.Damage;
                bleed = !result.Blunt;
            }
            Condition.Hit(region, damage, bleed);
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

        // A shrapnel fragment: the region comes from where it struck the player's capsule.
        public void ReceiveFragment(Vector3 point, Vector3 direction, float damage)
        {
            float top = motor.EyeHeight + .15f;
            float height = Mathf.Clamp01((point.y - transform.position.y) / top);
            var local = transform.InverseTransformPoint(point);
            bool behind = Vector3.Dot(transform.forward, direction) > 0;
            var region = Mathf.Abs(local.x) > .19f && height > .44f && height < .81f
                ? (height > .62f ? (local.x < 0 ? BodyRegion.LeftArm : BodyRegion.RightArm) : (local.x < 0 ? BodyRegion.LeftForearm : BodyRegion.RightForearm))
                : ShrapnelPattern.RegionAtHeight(height, local.x < 0, behind);
            ReceiveHit(region, damage, 5, height > .94f);
        }

        // A crawler drags the player down: crouch now, stand again when the hold ends.
        public void ForceCrouch(float seconds)
        {
            if (motor.Stance == Stance.Stand) motor.ChangeStance(Stance.Crouch);
        }

        public void ReceiveFlash(float strength, float seconds)
        {
            if (!hospital || Paused || strength <= 0) return;
            FlashBlind = Mathf.Max(FlashBlind, strength * seconds);
            VhsController.Pulse(balance.vhsShockGlitchSeconds);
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
            grenadeReady = null;
            hud.Show(this, source, CloseInventory, (item, region) => StartTreatment(item, region));
        }

        void CloseInventory()
        {
            hud.Close();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        internal bool StartTreatment(MedicalDef item, BodyRegion region, float timeScale = 1)
        {
            if (!item || treatmentLeft > 0 || !Condition.CanTreat(item.kind, region) || !Carried.Contains(item.id)) return false;
            treatment = item;
            treatmentRegion = region;
            treatmentLeft = item.useSeconds * timeScale;
            Notify("Applying " + item.displayName);
            return true;
        }

        // H: the carried medical item that fixes the most urgent problem, 25% slower without the scanner.
        void QuickHeal()
        {
            float scale = HasScanner ? 1 : balance.quickHealSlowdown;
            foreach (var kind in new[] { MedicalKind.Bandage, MedicalKind.Hemostatic, MedicalKind.Surgical, MedicalKind.Splint, MedicalKind.Medkit, MedicalKind.HemoStim })
            {
                var item = Carried.Select(id => Items.Get<MedicalDef>(id)).FirstOrDefault(def => def && def.kind == kind);
                var region = item ? Condition.MostUrgent(kind) : null;
                if (region.HasValue && StartTreatment(item, region.Value, scale)) return;
            }
            Notify("Nothing to treat");
        }

        void TickTreatment(float dt)
        {
            if (treatmentLeft <= 0) return;
            treatmentLeft = Mathf.Max(0, treatmentLeft - dt);
            if (treatmentLeft > 0) return;
            if (Carried.Contains(treatment.id) && Condition.Treat(treatment.kind, treatmentRegion, treatment.amount))
            {
                Carried.Remove(treatment.id);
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

        void OnDestroy()
        {
            vision?.Dispose();
            GameAudio.StopLoops();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && isActiveAndEnabled && !KeepRunningUnfocused) SetPaused(true);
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
            if (!InInventory && (input.Pause || (Cursor.lockState != CursorLockMode.Locked && !KeepRunningUnfocused)))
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
                if (!InInventory && input.Primary) SelectWeapon(0);
                if (!InInventory && input.Sidearm) SelectWeapon(1);
                if (!InInventory && input.Scanner)
                {
                    if (HasScanner) OpenInventory(null);
                    else Notify("No Diagnostic Scanner");
                }
                FlashBlind = Mathf.Max(0, FlashBlind - dt);
                motor.CarriedWeightKg = InventoryRules.Weight(Loadout, Items);
                vision.Update(Condition.Pain || Condition.Shock, Condition.Shock,
                    balance.injurySaturation, balance.shockBlur);
            }
            Aiming = !InInventory && !grenadeReady && treatmentLeft == 0 && input.Aim && Fire.ReloadLeft == 0 && !motor.Diving;
            Squad?.Tick(dt, !InInventory && input.CommandWheel, input.CommandWheelReleased, !InInventory && input.CycleOrderTarget,
                input.Look, !InInventory && input.InteractHeld);
            if (!InInventory && Squad?.WheelOpen != true) look.Turn(input.Look);
            bool sprint = !InInventory && input.Sprint && Condition?.Pain != true && Condition?.CanSprint != false && treatmentLeft == 0;
            motor.Tick(dt, InInventory ? Vector2.zero : input.Move, sprint, Aiming,
                !InInventory && input.Crouch, !InInventory && input.ProneDive,
                Condition?.MovementMultiplier ?? 1, treatmentLeft > 0 ? balance.crouchWalk : float.PositiveInfinity);
            Aiming &= !motor.Diving;
            aim.Tick(dt, Aiming);
            kick = Mathf.MoveTowards(kick, 0, dt * weapon.recovery);
            look.PositionEye(dt, motor, input.Lean, Aiming, kick);
            worldCamera.fieldOfView = Mathf.Lerp(worldCamera.fieldOfView,
                Aiming ? balance.adsFov : worldFov, dt / balance.adsTime);

            if (!InInventory) UpdateWeapon(dt);
            else muzzle.enabled = false;
            hud.Update(aim.Remaining, Stamina.Value, Condition, !InInventory);
            hud.Flash(FlashBlind);
            if (steps) steps.volume = SoundRules.StepVolume(motor.Stance, Sprinting) * .5f;
            if (hospital)
            {
                Vector3 ear = worldCamera.transform.position;
                var room = RoomZone.At(ear);
                GameAudio.Ambience(!room ? "amb_outside" : ear.y < -2f ? "amb_lab" : "amb_hospital");
                GameAudio.Ears(Condition.EarsDestroyed > 0);
            }
            if (hospital) hud.Squad(Squad, RadioService.Current(Time.time, balance.radioLineSeconds));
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
                // 3 readies a grenade; pressing it again cycles types, then puts it away.
                var types = Carried.Select(id => Items.Get<GrenadeDef>(id)).Where(def => def).Distinct().ToList();
                if (types.Count == 0) { grenadeReady = null; Notify("No grenades"); return; }
                grenadeChoice = grenadeReady ? grenadeChoice + 1 : 0;
                grenadeReady = grenadeChoice < types.Count ? types[grenadeChoice] : null;
                Notify(grenadeReady ? grenadeReady.displayName + "  /  LMB throw  /  RMB roll" : weapon.displayName);
                return;
            }
            if (grenadeReady && (input.Fire(false) || input.AimPressed))
            {
                bool roll = !input.Fire(false);
                if (Carried.Remove(grenadeReady.id)) RaidGrenade.Throw(this, grenadeReady, roll);
                grenadeReady = null;
                return;
            }

            if (input.TacticalDevice) flashlight.enabled = !flashlight.enabled;
            if (input.CycleFireMode && weapon.automatic)
            {
                Fire.Auto = !Fire.Auto;
                Notify(Fire.Auto ? "Automatic" : "Semi automatic");
            }
            if (input.MagazineCheckStarted)
            {
                Notify(Fire.Check());
                GameAudio.Flat("mag_check", .6f);
            }
            if (input.Reload && treatmentLeft <= 0 && !grenadeReady && Fire.Rounds < weapon.capacity && Fire.ReloadLeft == 0)
            {
                GameAudio.At("reload", transform.position + Vector3.up, .7f, balance.reloadNoiseRadius);
                if (!hospital) Fire.Reload();
                else
                {
                    // Reload from the first carried magazine of this calibre; its ammo type is now loaded.
                    string mag = Carried.FirstOrDefault(id => Items.Get<MagazineDef>(id)?.calibre == weapon.calibre);
                    if (mag != null)
                    {
                        Carried.Remove(mag);
                        slotAmmo[activeSlot] = Items.Get<MagazineDef>(mag);
                        Fire.Reload(Condition.ReloadMultiplier);
                        hospital.HearNoise(transform.position, balance.reloadNoiseRadius);
                    }
                    else Notify("No spare magazines");
                }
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

        float EffectiveSway => (aim.Sway + (Condition?.SwayMultiplier ?? 1) - 1) * weapon.sway;

        public void Shoot()
        {
            if (Paused || InInventory || treatmentLeft > 0 || grenadeReady || motor.BlocksFiring || !Fire.Fire()) return;
            if (hospital) hospital.HearShot(transform.position, weapon.loudness);
            GameAudio.Shot(weapon.weaponClass, weapon.loudness, transform.position + Vector3.up * 1.4f, worldCamera.transform.position);

            var ammo = LoadedAmmo;
            int pellets = ammo && ammo.pelletDamage > 0 ? ammo.pellets : weapon.pellets;
            float scale = ammo ? (ammo.pelletDamage > 0 ? ammo.pelletDamage / weapon.damage : ammo.damageMultiplier) : 1;
            float penetration = ammo ? ammo.penetration : weapon.penetration;
            float spread = Aiming ? weapon.adsSpread : weapon.hipSpread;
            var swayAngle = Mathf.Atan2(balance.tiredSway * EffectiveSway, ads.z) * Mathf.Rad2Deg;
            var sightSway = Aiming ? Quaternion.Euler(-Mathf.Cos(elapsed) * swayAngle, Mathf.Sin(elapsed) * swayAngle, 0)
                : Quaternion.identity;
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                // Shotgun pellets spread at least 2 degrees even when aimed.
                float cone = pellets > 1 ? Mathf.Max(spread, 2f) : spread;
                Quaternion dispersion = Quaternion.Euler((rng.Value() * 2 - 1) * cone, (rng.Value() * 2 - 1) * cone, 0);
                var direction = worldCamera.transform.rotation * sightSway * dispersion * Vector3.forward;
                if (!Physics.Raycast(worldCamera.transform.position, direction, out var hit, weapon.maxRange,
                    motor.ObstructionMask, QueryTriggerInteraction.Ignore)) continue;
                float damage = Fire.Damage(hit.distance) * scale;
                var target = hit.collider.GetComponentInParent<TrainingTarget>();
                if (target) target.Hit(damage);
                else if (hospital)
                {
                    var enemy = hit.collider.GetComponentInParent<RaidEnemy>();
                    if (enemy) enemy.ReceiveHit(damage, hit.point, direction, penetration);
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
