using System.Collections.Generic;
using UnityEngine;

namespace LowSignal
{
    // Anything the player, teammates and grenades can fight: human guards and creatures.
    public abstract class RaidEnemy : MonoBehaviour
    {
        static readonly List<RaidEnemy> all = new();
        public static IReadOnlyList<RaidEnemy> All => all;

        protected virtual void OnEnable() => all.Add(this);
        protected virtual void OnDisable() => all.Remove(this);

        public abstract bool IsDown { get; }
        public abstract string LootTable { get; }
        public virtual string WeaponId => null;
        public virtual Vector3 AimPoint => transform.position + Vector3.up * 1.3f;
        public abstract void ReceiveHit(float damage, Vector3 point, Vector3 direction, float penetration = 15f);
        public abstract void ReceiveBlast(float damage);
        public virtual void Stun(float seconds) { }
        public virtual void HearNoise(Vector3 source, float radius) { }
    }
}
