using UnityEngine;

namespace LowSignal.Core
{
    [CreateAssetMenu(menuName = "LOW SIGNAL/Prototype Hospital Guard")]
    public sealed class HospitalGuardDef : ScriptableObject
    {
        [Header("Archetype")]
        public string displayName = "Guard";
        public Color uniformColor = new(.23f, .28f, .32f);
        [Tooltip("Lab technicians run from the player instead of fighting.")] public bool flees;

        [Header("Gear (item ids)")]
        public string lootTable = "enemy.guard";
        public string weaponId = "wpn.varn_p9";
        public string helmetId = "";
        public string vestId = "armor.vest.soft";
        [Min(0f)] public float penetration = 15f;
        [Min(0f)] public float flashStunSeconds = 4f;

        [Header("Perception")]
        [Min(.1f)] public float sightRange = 35f;
        [Range(0f, 360f)] public float fieldOfView = 110f;
        [Min(.1f)] public float noticeSeconds = 1.15f;
        [Min(0f)] public float detectionDecay = .55f;
        [Min(0f)] public float distanceExposureFloor = .23f;
        [Min(0f)] public float crouchExposure = .65f;
        [Min(0f)] public float proneExposure = .4f;
        [Min(0f)] public float sprintExposure = 1.45f;
        [Min(0f)] public float flashlightExposure = 1.7f;
        [Tooltip("Exposure multiplier when the target stands in complete darkness (light level 0).")]
        [Range(0f, 1f)] public float darkExposure = .35f;
        [Min(0f)] public float shotHearingRadius = 32f;
        [Min(0f)] public float sprintHearingRadius = 15f;
        [Min(0f)] public float walkHearingRadius = 6f;
        [Min(0f)] public float crouchHearingRadius = 3f;
        [Min(0f)] public float proneHearingRadius = 1f;
        [Min(0f)] public float hearingHeight = 2.4f;
        [Min(.1f)] public float footstepSeconds = .48f;
        [Min(0f)] public float footstepMinSpeed = .15f;

        [Header("Patrol and search")]
        [Min(0f)] public float patrolSpeed = 1.5f;
        [Min(0f)] public float searchSpeed = 2.35f;
        [Min(.1f)] public float investigateSeconds = 6f;
        [Min(.1f)] public float searchSeconds = 7.5f;
        [Min(.1f)] public float routeUpdateSeconds = .25f;
        [Min(.1f)] public float sampleRadius = 1.2f;
        [Min(.01f)] public float stoppingDistance = .45f;
        [Min(0f)] public float searchTurnSpeed = 90f;
        [Min(0f)] public float aimTurnSpeed = 400f;

        [Header("Combat")]
        [Min(1f)] public float durability = 65f;
        [Min(.1f)] public float attackRange = 24f;
        [Min(.1f)] public float warningSeconds = 1.05f;
        [Min(.1f)] public float attackInterval = 1.6f;
        [Min(0f)] public float damage = 17f;
        [Range(0f, 1f)] public float closeAccuracy = .8f;
        [Range(0f, 1f)] public float farAccuracy = .32f;
        [Range(0f, 1f)] public float crouchAccuracy = .8f;
        [Range(0f, 1f)] public float proneAccuracy = .65f;
        [Range(0f, 1f)] public float sprintAccuracy = .65f;
        [Min(.01f)] public float flashSeconds = .07f;
        [Min(.01f)] public float flinchSeconds = .23f;
    }
}
