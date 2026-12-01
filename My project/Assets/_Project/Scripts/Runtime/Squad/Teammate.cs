using System.Collections.Generic;
using LowSignal.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LowSignal
{
    public enum SquadOrder { Follow, Hold, MoveHere, CheckRoom, SplitUp }

    // Alpha and Bravo (GDD 8.4): follow, hold, move, sweep rooms, engage on their own,
    // go down instead of dying and bleed out after 90 s unless revived.
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class Teammate : MonoBehaviour
    {
        static readonly List<Teammate> active = new();
        public static IReadOnlyList<Teammate> Active => active;

        [SerializeField] FpsPrototype player;
        [SerializeField] HospitalGuardDef definition;
        [SerializeField] string callsign = "Alpha";
        [SerializeField] int slot;
        [SerializeField] Transform body, upperBody, arms, leftLeg, rightLeg;
        [SerializeField] GameObject flash;

        NavMeshAgent agent;
        BodyCondition condition;
        IRandom random;
        SquadOrder order = SquadOrder.Follow;
        Vector3 holdPoint;
        RoomZone room;
        int checkIndex;
        RaidEnemy target;
        float scanTimer, shotTimer, flashTimer, bleedOut, stride, reviveProgress;
        bool deployed;

        public string Callsign => callsign;
        public bool Down { get; private set; }
        public bool Gone { get; private set; }
        public SquadOrder Order => order;
        public Vector3 Eye => transform.position + Vector3.up * 1.6f;
        public float ReviveProgress => reviveProgress;

        public void Configure(FpsPrototype owner, HospitalGuardDef tuning, string name, int index,
            Transform visual, Transform torso, Transform weaponArms, Transform left, Transform right, GameObject muzzle)
        {
            player = owner;
            definition = tuning;
            callsign = name;
            slot = index;
            body = visual;
            upperBody = torso;
            arms = weaponArms;
            leftLeg = left;
            rightLeg = right;
            flash = muzzle;
        }

        void Awake()
        {
            if (!GetComponent<Footsteps>()) gameObject.AddComponent<Footsteps>();
            agent = GetComponent<NavMeshAgent>();
            condition = new BodyCondition(player.balance);
            random = new SeededRandom(callsign.GetHashCode());
        }

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        // Teammates only join raids started from the menu; the encounter enables them.
        public void Deploy(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas)) return;
            transform.position = hit.position;
            agent.enabled = true;
            agent.speed = player.balance.walk * 1.6f;
            agent.stoppingDistance = .6f;
            deployed = true;
        }

        public void Command(SquadOrder next, Vector3 point)
        {
            if (Down || Gone) return;
            order = next;
            holdPoint = point;
            checkIndex = 0;
            room = null;
            switch (next)
            {
                case SquadOrder.Follow: RadioService.Say(callsign, "Moving."); break;
                case SquadOrder.Hold: holdPoint = transform.position; RadioService.Say(callsign, "Holding."); break;
                case SquadOrder.MoveHere: RadioService.Say(callsign, "Moving."); break;
                case SquadOrder.CheckRoom:
                    room = RoomZone.At(point + Vector3.up) ?? RoomZone.At(point);
                    if (room) RadioService.Say(callsign, "Checking " + room.DisplayName + ".");
                    else { order = SquadOrder.Follow; RadioService.Say(callsign, "No room there."); }
                    break;
                case SquadOrder.SplitUp:
                    var here = RoomZone.At(transform.position + Vector3.up);
                    room = RoomZone.NearestUnchecked(transform.position, player.balance.splitUpRadius, here);
                    foreach (var mate in active)
                        if (mate != this && mate.room == room) room = RoomZone.NearestUnchecked(transform.position, player.balance.splitUpRadius, room);
                    if (room) { room.Checked = true; RadioService.Say(callsign, "Taking " + room.DisplayName + "."); }
                    else { order = SquadOrder.Follow; RadioService.Say(callsign, "Nothing left to clear nearby."); }
                    break;
            }
        }

        public void ReceiveHit(float damage, float penetration)
        {
            if (Down || Gone || damage <= 0) return;
            condition.Hit((BodyRegion)Mathf.Min(14, Mathf.FloorToInt(random.Value() * 15)), damage * player.balance.teammateArmorFactor);
            if (random.Value() < .3f) RadioService.Say(callsign, "I'm hit!");
            if (!condition.Dead) return;
            Down = true;
            bleedOut = player.balance.teammateBleedOutSeconds;
            if (agent.isOnNavMesh) agent.ResetPath();
            RadioService.Say(callsign, "I'm down!");
        }

        // Player holds F nearby; returns true when the revive completes.
        public bool Revive(float dt)
        {
            if (!Down || Gone) return false;
            reviveProgress += dt;
            if (reviveProgress < player.balance.reviveSeconds) return false;
            Down = false;
            reviveProgress = 0;
            condition = new BodyCondition(player.balance);
            condition.Hit(BodyRegion.Torso, player.balance.revivedTorsoDamage, false);
            RadioService.Say(callsign, "Thanks. I'm up.");
            return true;
        }

        public void CancelRevive() => reviveProgress = 0;

        void Update()
        {
            if (!deployed || player.Paused || Gone || Time.deltaTime <= 0) return;
            float dt = Time.deltaTime;
            if (Down)
            {
                bleedOut -= dt;
                body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.Euler(-90f, 0, 0), 300 * dt);
                body.localPosition = Vector3.MoveTowards(body.localPosition, Vector3.up * .25f, dt);
                if (bleedOut <= 0)
                {
                    Gone = true;
                    RadioService.Say("Radio", callsign + " is gone.");
                    agent.enabled = false;
                    GetComponent<Collider>().enabled = false;
                }
                return;
            }
            body.localRotation = Quaternion.identity;
            body.localPosition = Vector3.zero;
            condition.Tick(dt, false);
            Engage(dt);
            if (!target) Navigate();
            Animate(dt);
        }

        void Engage(float dt)
        {
            scanTimer -= dt;
            if (scanTimer <= 0)
            {
                scanTimer = .3f;
                var previous = target;
                target = null;
                float best = definition.attackRange;
                foreach (var enemy in RaidEnemy.All)
                {
                    if (enemy.IsDown) continue;
                    Vector3 to = enemy.AimPoint - Eye;
                    if (to.magnitude >= best || !Clear(Eye, to, enemy.transform)) continue;
                    best = to.magnitude;
                    target = enemy;
                }
                if (target && target != previous)
                {
                    var where = RoomZone.At(target.transform.position + Vector3.up);
                    RadioService.Say(callsign, "Contact" + (where ? ", " + where.DisplayName : "") + "!");
                }
            }
            if (!target) return;
            if (agent.isOnNavMesh) agent.isStopped = true;
            Vector3 heading = target.transform.position - transform.position;
            heading.y = 0;
            if (heading.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 400 * dt);
            shotTimer -= dt;
            if (shotTimer > 0) return;
            shotTimer = definition.attackInterval;
            flashTimer = definition.flashSeconds;
            player.Hospital?.HearShot(transform.position, player.balance.teammateShotLoudness);
            GameAudio.Shot(callsign == "Bravo" ? WeaponClass.Shotgun : WeaponClass.Smg, player.balance.teammateShotLoudness,
                transform.position + Vector3.up * 1.4f, player.worldCamera.transform.position);
            float fraction = Mathf.Clamp01(heading.magnitude / definition.attackRange);
            float chance = Mathf.Lerp(definition.closeAccuracy, definition.farAccuracy, fraction);
            if (random.Value() < chance)
                target.ReceiveHit(definition.damage, target.AimPoint + Vector3.up * (random.Value() - .5f) * .6f,
                    heading.normalized, definition.penetration);
        }

        void Navigate()
        {
            if (!agent.isOnNavMesh) return;
            agent.isStopped = false;
            Vector3 goal;
            switch (order)
            {
                case SquadOrder.Hold:
                case SquadOrder.MoveHere:
                    goal = holdPoint;
                    break;
                case SquadOrder.CheckRoom:
                case SquadOrder.SplitUp:
                    if (!room || room.CheckPoints.Length == 0) { order = SquadOrder.Follow; return; }
                    goal = room.CheckPoints[Mathf.Min(checkIndex, room.CheckPoints.Length - 1)].position;
                    if ((transform.position - goal).sqrMagnitude < 1.2f)
                    {
                        checkIndex++;
                        if (checkIndex >= room.CheckPoints.Length)
                        {
                            room.Checked = true;
                            RadioService.Say(callsign, room.DisplayName + " clear.");
                            order = SquadOrder.Follow;
                            room = null;
                            return;
                        }
                    }
                    break;
                default:
                    // Loose formation 2-4 m behind the player; stop when close enough.
                    Vector3 behind = -player.transform.forward * player.balance.followDistance + player.transform.right * (slot == 0 ? -1.1f : 1.1f);
                    goal = player.transform.position + behind;
                    if ((transform.position - player.transform.position).magnitude < player.balance.followDistance + 1.2f)
                    {
                        agent.ResetPath();
                        return;
                    }
                    break;
            }
            if (NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas) && (agent.destination - hit.position).sqrMagnitude > .25f)
                agent.SetDestination(hit.position);
        }

        bool Clear(Vector3 from, Vector3 to, Transform targetRoot) =>
            !Physics.Raycast(from, to.normalized, out var hit, to.magnitude, ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(targetRoot);

        void Animate(float dt)
        {
            flashTimer = Mathf.Max(0, flashTimer - dt);
            if (flash) flash.SetActive(flashTimer > 0);
            float speed = agent.isOnNavMesh ? agent.velocity.magnitude : 0;
            stride += speed * dt * 7f;
            float swing = Mathf.Sin(stride) * Mathf.Min(26f, speed * 15f);
            if (leftLeg) leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
            if (rightLeg) rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
            if (arms) arms.localRotation = Quaternion.RotateTowards(arms.localRotation, Quaternion.Euler(target ? 0 : 32, 0, 0), 260 * dt);
        }
    }
}
