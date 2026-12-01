using LowSignal.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LowSignal
{
    // Stalker and Crawler (GDD 8.3). Both lurk near their home room, hunt what they see or hear,
    // and attack in melee. Stalkers retreat from a flashlight beam; crawlers grab legs.
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class Creature : RaidEnemy
    {
        enum Mode { Lurk, Hunt, Retreat, Down }

        [SerializeField] FpsPrototype player;
        [SerializeField] CreatureDef definition;
        [SerializeField] Transform body;

        NavMeshAgent agent;
        CapsuleCollider hitCollider;
        BodyCondition condition;
        IRandom random;
        Mode mode;
        Vector3 home, lastKnown;
        float noticed, attackTimer, retreatTimer, wanderTimer, stunTimer, bob, callTimer;
        bool started;

        public override bool IsDown => mode == Mode.Down;
        public override string LootTable => definition ? definition.lootTable : "enemy.creature";
        public override Vector3 AimPoint => transform.position + Vector3.up * (definition && definition.kind == CreatureKind.Crawler ? .4f : 1.3f);
        public CreatureKind Kind => definition ? definition.kind : CreatureKind.Stalker;

        public void Configure(FpsPrototype target, CreatureDef tuning, Transform visual)
        {
            player = target;
            definition = tuning;
            body = visual;
        }

        void Awake()
        {
            var steps = GetComponent<Footsteps>() ?? gameObject.AddComponent<Footsteps>();
            steps.creature = true;
            steps.stride = 1.1f;
            agent = GetComponent<NavMeshAgent>();
            hitCollider = GetComponent<CapsuleCollider>();
            if (!player || !definition) { enabled = false; return; }
            random = new SeededRandom(Mathf.RoundToInt(transform.position.x * 31 + transform.position.z * 17));
            condition = new BodyCondition(player.balance, definition.hpScale);
        }

        void Start() => Spawn(transform.position);

        // Places the creature on the NavMesh and resets it (used again by Survival waves).
        public void Spawn(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas)) { enabled = false; return; }
            transform.position = home = hit.position;
            condition = new BodyCondition(player.balance, definition.hpScale);
            mode = Mode.Lurk;
            noticed = retreatTimer = stunTimer = 0;
            hitCollider.enabled = true;
            if (body) { body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero; }
            agent.enabled = true;
            started = true;
        }

        public override void HearNoise(Vector3 source, float radius)
        {
            if (IsDown || !started) return;
            if ((source - transform.position).magnitude > radius * definition.hearing) return;
            lastKnown = source;
            if (mode == Mode.Lurk) mode = Mode.Hunt;
        }

        public override void Stun(float seconds) => stunTimer = Mathf.Max(stunTimer, seconds);

        public override void ReceiveBlast(float damage)
        {
            if (IsDown) return;
            condition.Blast(damage);
            AfterDamage();
        }

        public override void ReceiveHit(float damage, Vector3 point, Vector3 direction, float penetration = 15f)
        {
            if (IsDown || damage <= 0) return;
            var local = transform.InverseTransformPoint(point);
            BodyRegion region;
            if (definition.kind == CreatureKind.Crawler)
            {
                // Low profile like a prone human: the front of the body is head and torso, the back is legs.
                float along = Mathf.InverseLerp(-.8f, .8f, local.z);
                region = along > .8f ? BodyRegion.Face : along > .55f ? BodyRegion.Torso : along > .35f ? BodyRegion.Abdomen
                    : along > .15f ? (local.x < 0 ? BodyRegion.LeftThigh : BodyRegion.RightThigh) : (local.x < 0 ? BodyRegion.LeftLeg : BodyRegion.RightLeg);
            }
            else
            {
                float height = Mathf.Clamp01(local.y / 1.9f);
                region = Mathf.Abs(local.x) > .2f && height > .44f && height < .81f
                    ? (local.x < 0 ? BodyRegion.LeftArm : BodyRegion.RightArm)
                    : ShrapnelPattern.RegionAtHeight(height, local.x < 0, Vector3.Dot(transform.forward, direction) > 0);
            }
            condition.Hit(region, damage);
            lastKnown = player.transform.position;
            if (mode == Mode.Lurk) mode = Mode.Hunt;
            AfterDamage();
        }

        void AfterDamage()
        {
            if (!condition.Dead) return;
            mode = Mode.Down;
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
            hitCollider.enabled = false;
        }

        void Update()
        {
            if (!started || !player || player.Paused || Time.deltaTime <= 0) return;
            float dt = Time.deltaTime;
            if (IsDown)
            {
                if (body) body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.Euler(0, 0, 90), 300 * dt);
                return;
            }
            condition.Tick(dt, false);
            if (condition.Dead) { AfterDamage(); return; }
            if (stunTimer > 0)
            {
                stunTimer -= dt;
                if (agent.isOnNavMesh) agent.isStopped = true;
                return;
            }
            if (agent.isOnNavMesh) agent.isStopped = false;
            // Stalkers click, crawlers breathe: the player hears them before seeing them (GDD 10.3).
            callTimer -= dt;
            if (callTimer <= 0)
            {
                callTimer = (definition.kind == CreatureKind.Stalker ? 3f : 2.5f) + random.Value() * 3f;
                GameAudio.At(definition.kind == CreatureKind.Stalker ? "stalker_click" : "crawler_breath", AimPoint, .9f, 18f, .12f);
            }

            Vector3 eye = transform.position + Vector3.up * (definition.kind == CreatureKind.Crawler ? .5f : 1.6f);
            Vector3 toPlayer = player.worldCamera.transform.position - eye;
            bool sees = toPlayer.magnitude < definition.sightRange &&
                !Physics.Raycast(eye, toPlayer.normalized, toPlayer.magnitude, ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore);
            noticed = sees ? noticed + dt : Mathf.Max(0, noticed - dt * .5f);
            if (noticed >= definition.noticeSeconds) { mode = mode == Mode.Retreat ? Mode.Retreat : Mode.Hunt; lastKnown = player.transform.position; }

            if (definition.kind == CreatureKind.Stalker && mode != Mode.Retreat && InFlashlight())
            {
                mode = Mode.Retreat;
                retreatTimer = definition.lightRetreatSeconds;
            }

            switch (mode)
            {
                case Mode.Retreat:
                    retreatTimer -= dt;
                    Go(transform.position + (transform.position - player.transform.position).normalized * 6f, definition.chaseSpeed);
                    if (retreatTimer <= 0) mode = Mode.Hunt;
                    break;
                case Mode.Hunt:
                    Go(lastKnown, definition.chaseSpeed);
                    Attack(dt);
                    if (!sees && (transform.position - lastKnown).sqrMagnitude < 1.5f) mode = Mode.Lurk;
                    break;
                default:
                    wanderTimer -= dt;
                    if (wanderTimer <= 0)
                    {
                        wanderTimer = 4 + random.Value() * 4;
                        Go(home + new Vector3(random.Value() * 6 - 3, 0, random.Value() * 6 - 3), definition.wanderSpeed);
                    }
                    break;
            }
            Animate(dt);
        }

        bool InFlashlight()
        {
            if (!player.flashlight.enabled) return false;
            Vector3 to = AimPoint - player.eye.position;
            if (to.magnitude > definition.flashlightRange || Vector3.Angle(player.eye.forward, to) > definition.flashlightCone) return false;
            return !Physics.Raycast(player.eye.position, to.normalized, out var hit, to.magnitude, ~(1 << player.gameObject.layer),
                QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(transform);
        }

        void Attack(float dt)
        {
            attackTimer -= dt;
            if (attackTimer > 0 || (transform.position - player.transform.position).magnitude > definition.meleeRange) return;
            attackTimer = definition.meleeInterval;
            GameAudio.At("creature_attack", AimPoint, 1, 15);
            if (definition.kind == CreatureKind.Crawler)
            {
                // Grabs a leg: lower-leg damage, a chance to fracture, and the player is pulled into a crouch.
                var leg = random.Value() < .5f ? BodyRegion.LeftLeg : BodyRegion.RightLeg;
                float damage = random.Value() < definition.fractureChance ? Mathf.Max(definition.meleeDamage, player.balance.fractureDamage) : definition.meleeDamage;
                player.ReceiveHit(leg, damage, 0);
                player.ForceCrouch(definition.forceCrouchSeconds);
            }
            else
            {
                BodyRegion[] upper = { BodyRegion.Torso, BodyRegion.LeftArm, BodyRegion.RightArm, BodyRegion.LeftForearm, BodyRegion.RightForearm };
                player.ReceiveHit(upper[(int)(random.Value() * upper.Length) % upper.Length], definition.meleeDamage, 0);
            }
        }

        void Go(Vector3 goal, float speed)
        {
            if (!agent.isOnNavMesh) return;
            agent.speed = speed;
            if (NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas) && (agent.destination - hit.position).sqrMagnitude > .3f)
                agent.SetDestination(hit.position);
        }

        void Animate(float dt)
        {
            if (!body) return;
            float speed = agent.isOnNavMesh ? agent.velocity.magnitude : 0;
            bob += speed * dt * 9f;
            body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(bob)) * (definition.kind == CreatureKind.Crawler ? .04f : .07f);
        }
    }
}
