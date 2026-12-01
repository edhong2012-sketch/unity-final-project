using LowSignal.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LowSignal
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public sealed class HospitalGuard : RaidEnemy
    {
        [SerializeField] FpsPrototype player;
        [SerializeField] HospitalGuardDef definition;
        [SerializeField] Vector3 patrolStart, patrolEnd;
        [SerializeField] Transform body, upperBody, arms, leftLeg, rightLeg;
        [SerializeField] GameObject flash;

        NavMeshAgent agent;
        CapsuleCollider hitCollider;
        HospitalGuardRules rules;
        BodyCondition condition;
        int wave;
        Vector3 lastKnownPosition, lastFootstepPosition;
        float fieldOfViewDot, routeTimer, footstepTimer, flinchTimer, flashTimer, stride;
        bool headingToEnd, hasDestination;

        public HospitalGuardState State => rules?.State ?? HospitalGuardState.Patrol;
        public Vector3 PatrolEnd => patrolEnd;
        public override bool IsDown => State == HospitalGuardState.Down;
        public override string LootTable => definition ? definition.lootTable : "enemy.guard";
        public override string WeaponId => definition ? definition.weaponId : null;
        ArmorPiece helmet, vest;
        IRandom armorRandom;
        float stunTimer;

        public void Configure(FpsPrototype target, HospitalGuardDef tuning, Vector3 start, Vector3 end,
            Transform visual, Transform torso, Transform weaponArms, Transform left, Transform right, GameObject muzzleFlash)
        {
            player = target;
            definition = tuning;
            patrolStart = start;
            patrolEnd = end;
            body = visual;
            upperBody = torso;
            arms = weaponArms;
            leftLeg = left;
            rightLeg = right;
            flash = muzzleFlash;
        }

        void Awake()
        {
            if (!GetComponent<Footsteps>()) gameObject.AddComponent<Footsteps>();
            agent = GetComponent<NavMeshAgent>();
            hitCollider = GetComponent<CapsuleCollider>();
            if (!definition || !player)
            {
                enabled = false;
                return;
            }

            ResetCondition();
            fieldOfViewDot = Mathf.Cos(definition.fieldOfView * .5f * Mathf.Deg2Rad);
            lastFootstepPosition = player.transform.position;
            agent.stoppingDistance = definition.stoppingDistance;
            headingToEnd = true;
        }

        void ResetCondition()
        {
            condition = new BodyCondition(player.balance);
            int seed = Mathf.RoundToInt(patrolStart.x * 397f + patrolStart.z * 101f + patrolStart.y * 347f);
            rules = new HospitalGuardRules(definition, new SeededRandom(seed + wave));
            armorRandom = new SeededRandom(seed * 7 + wave);
            var items = ItemDatabase.Instance;
            helmet = items ? items.Get<ArmorDef>(definition.helmetId)?.CreatePiece() : null;
            vest = items ? items.Get<ArmorDef>(definition.vestId)?.CreatePiece() : null;
        }

        void Start()
        {
            // Scene surfaces register their baked data in OnEnable, before the first Start.
            if (!NavMesh.SamplePosition(patrolStart, out var start, definition.sampleRadius, agent.areaMask))
            {
                Debug.LogError($"{name} could not start its patrol on the hospital NavMesh.", this);
                enabled = false;
                return;
            }

            transform.position = start.position;
            agent.enabled = true;
        }

        public void HearShot(Vector3 source) => Hear(source, definition ? definition.shotHearingRadius : 0f);

        public override void HearNoise(Vector3 source, float radius) => Hear(source, radius);

        // Survival copies: patrol from the spawn point toward where the player was.
        public void PrepareSpawn(Vector3 start, Vector3 toward)
        {
            patrolStart = start;
            patrolEnd = toward;
            wave++;
        }

        // Flashbang: the guard loses its target and stands still for a few seconds (GDD 7).
        public override void Stun(float seconds)
        {
            if (IsDown) return;
            stunTimer = Mathf.Max(stunTimer, seconds);
        }

        public void ResetForWave()
        {
            if (!IsDown) return;
            wave++;
            ResetCondition();
            hasDestination = false;
            routeTimer = flinchTimer = flashTimer = footstepTimer = 0;
            lastFootstepPosition = player.transform.position;
            headingToEnd = true;
            body.localRotation = Quaternion.identity;
            body.localPosition = Vector3.zero;
            hitCollider.enabled = true;
            Start();
        }

        public void ReceiveHit(float damage) => ReceiveHit(damage, transform.position + Vector3.up, transform.forward);

        public override void ReceiveHit(float damage, Vector3 point, Vector3 direction, float penetration = 15f)
        {
            if (rules == null || IsDown || damage <= 0f) return;
            var local = transform.InverseTransformPoint(point);
            float height = local.y / hitCollider.height;
            bool left = local.x < 0;
            BodyRegion region;
            if (height > .89f) region = BodyRegion.Face;
            else if (height > .81f) region = BodyRegion.Neck;
            else if (height > .44f && Mathf.Abs(local.x) > .19f)
                region = height > .62f ? (left ? BodyRegion.LeftArm : BodyRegion.RightArm)
                    : (left ? BodyRegion.LeftForearm : BodyRegion.RightForearm);
            else if (height > .58f) region = BodyRegion.Torso;
            else if (height > .42f) region = Vector3.Dot(transform.forward, direction) > 0
                ? BodyRegion.LowerBack : BodyRegion.Abdomen;
            else if (height > .23f) region = left ? BodyRegion.LeftThigh : BodyRegion.RightThigh;
            else region = left ? BodyRegion.LeftLeg : BodyRegion.RightLeg;
            bool headTop = height > .94f;
            var armor = helmet != null && helmet.Covers(region, headTop) ? helmet : vest != null && vest.Covers(region, headTop) ? vest : null;
            bool bleed = true;
            if (armor != null)
            {
                var result = ArmorResolver.Resolve(damage, penetration, armor, armorRandom, player.balance);
                damage = result.Damage;
                bleed = !result.Blunt;
            }
            condition.Hit(region, damage, bleed);
            AfterDamage();
        }

        public override void ReceiveBlast(float damage)
        {
            if (rules == null || IsDown) return;
            condition.Blast(damage);
            AfterDamage();
        }

        void AfterDamage()
        {
            if (condition.Dead) rules.TakeHit(definition.durability);
            flinchTimer = definition.flinchSeconds;
            if (!IsDown)
            {
                Hear(player.transform.position, definition.shotHearingRadius);
                return;
            }

            // Leave a visible body without keeping a dead agent or blocker in the corridor.
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
            hitCollider.enabled = false;
            flash.SetActive(false);
        }

        void Hear(Vector3 source, float radius)
        {
            Vector3 offset = source - transform.position;
            float height = offset.y;
            offset.y = 0f;
            var previousState = State;
            if (rules == null || !rules.Hear(offset.magnitude, height, radius)) return;
            if (previousState != State ||
                (source - lastKnownPosition).sqrMagnitude > definition.stoppingDistance * definition.stoppingDistance)
            {
                routeTimer = 0f;
                hasDestination = false;
            }
            lastKnownPosition = source;
        }

        void Update()
        {
            if (!player || player.Paused || Time.deltaTime <= 0f) return;
            float deltaTime = Time.deltaTime;
            if (!IsDown)
            {
                condition.Tick(deltaTime, false);
                if (condition.Dead)
                {
                    AfterDamage();
                    return;
                }
                if (stunTimer > 0f)
                {
                    stunTimer -= deltaTime;
                    if (agent.isOnNavMesh) agent.isStopped = true;
                    Animate(deltaTime);
                    return;
                }
                Vector3 target = player.transform.position;
                ListenForFootsteps(target, deltaTime);
                Vector3 eye = transform.position + Vector3.up * (hitCollider.height * .88f);
                Vector3 sightLine = player.worldCamera.transform.position - eye;
                float distance = sightLine.magnitude;
                bool visible = CanSee(eye, sightLine, distance);
                // A closer visible teammate becomes the target instead of the player.
                Teammate mate = null;
                foreach (var candidate in Teammate.Active)
                {
                    if (candidate.Down || candidate.Gone) continue;
                    Vector3 line = candidate.Eye - eye;
                    if ((visible && line.magnitude >= distance) || !CanSee(eye, line, line.magnitude, candidate.transform)) continue;
                    mate = candidate;
                    sightLine = line;
                    distance = line.magnitude;
                    target = candidate.transform.position;
                    visible = true;
                }
                var previousState = State;
                bool shoot = rules.Tick(deltaTime, visible, distance, mate ? Stance.Stand : player.CurrentStance,
                    !mate && player.Sprinting, !mate && player.flashlight.enabled, LightAt(target));
                if (State == HospitalGuardState.Combat && visible) lastKnownPosition = target;
                if (previousState != State)
                {
                    routeTimer = 0f;
                    hasDestination = false;
                }

                Move(deltaTime, State == HospitalGuardState.Combat && distance <= definition.attackRange && !definition.flees);
                if (shoot)
                {
                    flashTimer = definition.flashSeconds;
                    var gun = ItemDatabase.Instance ? ItemDatabase.Instance.Get<FirearmDef>(definition.weaponId) : null;
                    GameAudio.Shot(gun ? gun.weaponClass : WeaponClass.Smg, gun ? gun.stats.loudness : 45f,
                        transform.position + Vector3.up * 1.4f, player.worldCamera.transform.position);
                    if (mate)
                    {
                        if (rules.AttackHits(distance, Stance.Stand, false)) mate.ReceiveHit(definition.damage, definition.penetration);
                    }
                    else if (rules.AttackHits(distance, player.CurrentStance, player.Sprinting))
                        player.ReceiveHospitalHit(definition.damage, definition.penetration);
                }
            }

            Animate(deltaTime);
        }

        void ListenForFootsteps(Vector3 target, float deltaTime)
        {
            footstepTimer += deltaTime;
            if (footstepTimer < definition.footstepSeconds) return;
            Vector3 offset = target - lastFootstepPosition;
            offset.y = 0f;
            if (offset.magnitude >= definition.footstepMinSpeed * footstepTimer)
            {
                float radius = definition.walkHearingRadius;
                if (player.Sprinting) radius = definition.sprintHearingRadius;
                else if (player.CurrentStance == Stance.Crouch) radius = definition.crouchHearingRadius;
                else if (player.CurrentStance == Stance.Prone) radius = definition.proneHearingRadius;
                Hear(target, radius);
            }
            lastFootstepPosition = target;
            footstepTimer = 0f;
        }

        // Light at the target: the room's ambient level, or open-air light outside any room.
        float LightAt(Vector3 target)
        {
            var room = RoomZone.At(target + Vector3.up);
            return room ? DetectionModel.LightFromAmbient(room.Ambient, player.balance.litAmbient) : player.balance.outdoorLight;
        }

        public float Detection => rules?.Detection ?? 0f;
        public string Archetype => definition ? definition.displayName : "Guard";

        bool CanSee(Vector3 eye, Vector3 sightLine, float distance, Transform targetRoot = null)
        {
            if (distance <= Mathf.Epsilon || distance > definition.sightRange) return false;
            Vector3 direction = sightLine / distance;
            if (State != HospitalGuardState.Combat && Vector3.Dot(transform.forward, direction) < fieldOfViewDot)
                return false;

            // The ray ends at the player eye. Lean and stance therefore affect what a guard can see.
            if (targetRoot)
                return !Physics.Raycast(eye, direction, out var hit, distance, ~(1 << player.gameObject.layer),
                    QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(targetRoot);
            return !Physics.Raycast(eye, direction, distance, ~(1 << player.gameObject.layer),
                QueryTriggerInteraction.Ignore);
        }

        void Move(float deltaTime, bool holdingPosition)
        {
            if (holdingPosition)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.updateRotation = false;
                }
                Vector3 heading = lastKnownPosition - transform.position;
                heading.y = 0f;
                if (heading.sqrMagnitude > .001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(heading), definition.aimTurnSpeed * deltaTime);
                routeTimer = 0f;
                hasDestination = false;
                return;
            }

            if (!agent.isOnNavMesh) return;
            agent.isStopped = false;
            bool onPatrol = State == HospitalGuardState.Patrol;
            bool arrived = hasDestination && !agent.pathPending &&
                agent.remainingDistance <= definition.stoppingDistance;
            if (onPatrol && arrived)
            {
                headingToEnd = !headingToEnd;
                arrived = false;
                hasDestination = false;
                routeTimer = 0f;
            }

            agent.updateRotation = !arrived;
            if (arrived) transform.Rotate(0f, definition.searchTurnSpeed * deltaTime, 0f);

            routeTimer -= deltaTime;
            if (routeTimer > 0f || arrived || (onPatrol && hasDestination && agent.pathStatus == NavMeshPathStatus.PathComplete))
                return;

            routeTimer = definition.routeUpdateSeconds;
            agent.speed = onPatrol ? definition.patrolSpeed : definition.searchSpeed;
            Vector3 goal = onPatrol ? (headingToEnd ? patrolEnd : patrolStart) : lastKnownPosition;
            if (definition.flees && State == HospitalGuardState.Combat)
            {
                // Technicians run directly away from the last place they saw the player.
                Vector3 away = transform.position - lastKnownPosition;
                away.y = 0f;
                goal = transform.position + away.normalized * 8f;
            }
            hasDestination = NavMesh.SamplePosition(goal, out var hit, definition.sampleRadius, agent.areaMask) &&
                agent.SetDestination(hit.position);
        }

        void Animate(float deltaTime)
        {
            if (IsDown)
            {
                body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.Euler(-90f, 0f, 0f),
                    370f * deltaTime);
                body.localPosition = Vector3.MoveTowards(body.localPosition, Vector3.up * .25f, deltaTime);
                return;
            }

            flinchTimer = Mathf.Max(0f, flinchTimer - deltaTime);
            flash.SetActive(flashTimer > 0f);
            float speed = agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            stride += speed * deltaTime * 7f;
            float swing = Mathf.Sin(stride) * Mathf.Min(26f, speed * 15f);
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            float flinch = flinchTimer / definition.flinchSeconds;
            upperBody.localRotation = Quaternion.Euler(-13f * flinch, 0f, 8f * flinch);
            float pose = State == HospitalGuardState.Combat ? 0f : 32f;
            arms.localRotation = Quaternion.RotateTowards(arms.localRotation,
                Quaternion.Euler(pose - (flashTimer > 0f ? 8f : 0f), 0f, 0f), 260f * deltaTime);
            flashTimer = Mathf.Max(0f, flashTimer - deltaTime);
        }
    }
}
