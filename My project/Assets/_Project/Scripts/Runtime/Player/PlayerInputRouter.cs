using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LowSignal
{
    public sealed class PlayerInputRouter : MonoBehaviour
    {
        [SerializeField] InputActionAsset controls;

        InputActionAsset instance;
        InputActionMap player;
        InputAction move, look, sprint, crouch, proneDive, leanLeft, leanRight, pause;
        InputAction aim, fire, reload, magazineCheck, cycleFireMode, tacticalDevice, interact;
        InputAction inventory, quickHeal, grenade, primary, sidearm, scanner, commandWheel, cycleOrderTarget;

        public InputActionAsset Controls => controls;
        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 Look => look.ReadValue<Vector2>();
        public bool Sprint => sprint.IsPressed();
        public bool Crouch => crouch.WasPressedThisFrame();
        public bool ProneDive => proneDive.WasPressedThisFrame();
        public float Lean => (leanRight.IsPressed() ? 1 : 0) - (leanLeft.IsPressed() ? 1 : 0);
        public bool Pause => pause.WasPressedThisFrame();
        public bool Aim => aim.IsPressed();
        public bool AimPressed => aim.WasPressedThisFrame();
        public bool Fire(bool automatic) => automatic ? fire.IsPressed() : fire.WasPressedThisFrame();
        public bool Reload => reload.WasPerformedThisFrame();
        public bool HandlingMagazine => reload.IsPressed() || magazineCheck.IsPressed();
        public bool MagazineCheckStarted => magazineCheck.WasPerformedThisFrame();
        public bool CheckingMagazine => magazineCheck.phase == InputActionPhase.Performed;
        public bool CycleFireMode => cycleFireMode.WasPressedThisFrame();
        public bool TacticalDevice => tacticalDevice.WasPressedThisFrame();

        public bool Inventory => inventory.WasPressedThisFrame();
        public bool QuickHeal => quickHeal.WasPressedThisFrame();
        public bool Grenade => grenade.WasPressedThisFrame();
        public bool Primary => primary.WasPressedThisFrame();
        public bool Sidearm => sidearm.WasPressedThisFrame();
        public bool Scanner => scanner.WasPressedThisFrame();
        public bool CommandWheel => commandWheel.IsPressed();
        public bool CommandWheelReleased => commandWheel.WasReleasedThisFrame();
        public bool CycleOrderTarget => cycleOrderTarget.WasPressedThisFrame();
        public bool FireReleased => fire.WasReleasedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool InteractHeld => interact.IsPressed();

        public void Configure(InputActionAsset asset) => controls = asset;

        public void Initialize(float magHold)
        {
            instance = Instantiate(controls);
            player = instance.FindActionMap("Player", true);
            move = Find("Move");
            look = Find("Look");
            sprint = Find("Sprint");
            crouch = Find("Crouch");
            proneDive = Find("ProneDive");
            leanLeft = Find("LeanLeft");
            leanRight = Find("LeanRight");
            pause = Find("Pause");
            aim = Find("Aim");
            fire = Find("Fire");
            reload = Find("Reload");
            magazineCheck = Find("MagazineCheck");
            cycleFireMode = Find("CycleFireMode");
            tacticalDevice = Find("TacticalDevice");
            interact = Find("Interact");
            inventory = Find("Inventory");
            quickHeal = Find("QuickHeal");
            grenade = Find("Grenade");
            primary = Find("Primary");
            sidearm = Find("Sidearm");
            scanner = Find("Scanner");
            commandWheel = Find("CommandWheel");
            cycleOrderTarget = Find("CycleOrderTarget");

            string duration = magHold.ToString(CultureInfo.InvariantCulture);
            reload.ApplyBindingOverride(new InputBinding { overrideInteractions = $"tap(duration={duration})" });
            magazineCheck.ApplyBindingOverride(new InputBinding { overrideInteractions = $"hold(duration={duration})" });
        }

        InputAction Find(string action) => player.FindAction(action, true);

        public void SetGameplayEnabled(bool enabled)
        {
            if (enabled) player.Enable();
            else player.Disable();
        }

        void OnDisable() => player?.Disable();

        void OnDestroy()
        {
            if (instance) Destroy(instance);
        }
    }
}
