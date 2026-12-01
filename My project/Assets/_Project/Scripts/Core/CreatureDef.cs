using UnityEngine;

namespace LowSignal.Core
{
    public enum CreatureKind { Stalker, Crawler }

    // Lab mutants (GDD 8.3). Values are starting points for tuning.
    [CreateAssetMenu(menuName = "LOW SIGNAL/Creature")]
    public sealed class CreatureDef : ScriptableObject
    {
        public string displayName = "Stalker";
        public CreatureKind kind;
        [Min(.1f)] public float hpScale = .7f;
        [Min(0f)] public float wanderSpeed = 1.2f, chaseSpeed = 4.6f;
        [Min(1f)] public float sightRange = 22f;
        [Min(.1f)] public float noticeSeconds = .7f;
        [Tooltip("Multiplies the radius of every noise the creature hears.")]
        [Min(0f)] public float hearing = 1.4f;
        [Min(.5f)] public float meleeRange = 1.6f;
        [Min(0f)] public float meleeDamage = 14f, meleeInterval = 1.1f;
        [Range(0f, 1f)] public float fractureChance = .5f;
        [Min(0f)] public float forceCrouchSeconds = 1f;
        [Tooltip("Stalkers back off this long when a flashlight beam hits them.")]
        [Min(0f)] public float lightRetreatSeconds = 2.2f;
        [Min(0f)] public float flashlightRange = 16f, flashlightCone = 16f;
        public string lootTable = "enemy.creature";
        public Color skin = new(.62f, .58f, .52f);
    }
}
