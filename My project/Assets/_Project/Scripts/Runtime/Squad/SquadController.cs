using System.Linq;
using UnityEngine;

namespace LowSignal
{
    // Player-side squad commands (GDD 8.4): hold G for the wheel, move the mouse toward an order,
    // release to issue it. B cycles the order target. Hold F next to a downed teammate to revive.
    public sealed class SquadController
    {
        public static readonly SquadOrder[] Orders =
            { SquadOrder.Follow, SquadOrder.Hold, SquadOrder.MoveHere, SquadOrder.CheckRoom, SquadOrder.SplitUp };
        static readonly string[] targets = { "Both", "Alpha", "Bravo" };

        readonly FpsPrototype player;
        Vector2 pointer;
        int targetIndex;

        public bool WheelOpen { get; private set; }
        public int Selected { get; private set; }
        public string Target => targets[targetIndex];
        public string Prompt { get; private set; }

        public SquadController(FpsPrototype owner) => player = owner;

        public static string Label(SquadOrder order) => order switch
        {
            SquadOrder.MoveHere => "Move Here",
            SquadOrder.CheckRoom => "Check Room",
            SquadOrder.SplitUp => "Split Up",
            _ => order.ToString()
        };

        public void Tick(float dt, bool wheelHeld, bool wheelReleased, bool cycle, Vector2 look, bool interactHeld)
        {
            Prompt = null;
            if (Teammate.Active.Count == 0) { WheelOpen = false; return; }
            if (cycle)
            {
                targetIndex = (targetIndex + 1) % targets.Length;
                RadioService.Say("Order target", Target);
            }
            if (wheelHeld)
            {
                if (!WheelOpen) pointer = Vector2.zero;
                WheelOpen = true;
                pointer = Vector2.ClampMagnitude(pointer + look, 120);
                if (pointer.magnitude > 25)
                {
                    // Five slices clockwise from straight up.
                    float angle = Mathf.Repeat(Mathf.Atan2(pointer.x, pointer.y) * Mathf.Rad2Deg + 36, 360);
                    Selected = Mathf.Clamp(Mathf.FloorToInt(angle / 72), 0, Orders.Length - 1);
                }
            }
            else if (WheelOpen && wheelReleased)
            {
                WheelOpen = false;
                Issue(Orders[Selected]);
            }
            else WheelOpen = false;

            var downed = Teammate.Active.FirstOrDefault(mate => mate.Down && !mate.Gone &&
                (mate.transform.position - player.transform.position).sqrMagnitude < 4f);
            foreach (var mate in Teammate.Active)
                if (mate != downed) mate.CancelRevive();
            if (!downed) return;
            if (interactHeld)
            {
                if (downed.Revive(dt)) return;
                Prompt = $"Keep holding F  {Mathf.CeilToInt(player.balance.reviveSeconds - downed.ReviveProgress)} s";
            }
            else
            {
                downed.CancelRevive();
                Prompt = "Hold F   Revive " + downed.Callsign;
            }
        }

        public void Issue(SquadOrder order)
        {
            var camera = player.worldCamera.transform;
            Vector3 point = Physics.Raycast(camera.position, camera.forward, out var hit, 40f, ~(1 << player.gameObject.layer),
                QueryTriggerInteraction.Ignore) ? hit.point : camera.position + camera.forward * 10f;
            int index = 0;
            foreach (var mate in Teammate.Active)
            {
                if (Target != "Both" && mate.Callsign != Target) continue;
                // Move Here spreads two teammates a little apart.
                Vector3 offset = order == SquadOrder.MoveHere ? camera.right * (index++ == 0 ? -.8f : .8f) : Vector3.zero;
                mate.Command(order, point + offset);
            }
        }
    }
}
