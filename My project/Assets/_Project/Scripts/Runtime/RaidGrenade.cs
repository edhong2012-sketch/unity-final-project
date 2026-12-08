using System.Linq;
using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // Blast, shrapnel and flash grenades (GDD 7). LMB throws overhand, RMB rolls underhand.
    public sealed class RaidGrenade : MonoBehaviour
    {
        FpsPrototype owner;
        GrenadeDef def;
        float fuse;

        public static void Throw(FpsPrototype player, GrenadeDef type, bool roll)
        {
            var direction = player.eye.forward;
            var grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            grenade.name = type.displayName;
            grenade.transform.position = roll ? player.transform.position + Vector3.up * .3f + player.transform.forward * .4f
                : player.eye.position + direction * .4f;
            grenade.transform.localScale = Vector3.one * .13f;
            grenade.GetComponent<Renderer>().allowOcclusionWhenDynamic = false;
            var material = HospitalEncounter.SceneMaterial(player.gun);
            if (material) grenade.GetComponent<Renderer>().sharedMaterial = material;
            Physics.IgnoreCollision(grenade.GetComponent<Collider>(), player.GetComponent<CharacterController>());
            var body = grenade.AddComponent<Rigidbody>();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = roll ? Vector3.ProjectOnPlane(player.transform.forward, Vector3.up) * player.balance.grenadeThrowSpeed * .45f
                : (direction + Vector3.up * .22f) * player.balance.grenadeThrowSpeed;
            var charge = grenade.AddComponent<RaidGrenade>();
            charge.owner = player;
            charge.def = type;
            charge.fuse = type.fuse;
        }

        void Update()
        {
            fuse -= Time.deltaTime;
            if (fuse > 0) return;
            GetComponent<Collider>().enabled = false;
            Vector3 source = transform.position + Vector3.up * .1f;
            switch (def.kind)
            {
                case GrenadeKind.Blast: Blast(source); break;
                case GrenadeKind.Shrapnel: Shrapnel(source); break;
                default: Flash(source); break;
            }
            owner.Hospital?.HearNoise(source, owner.balance.grenadeHearingRadius);
            GameAudio.At(def.kind == GrenadeKind.Flash ? "flashbang" : "blast", source, 1, owner.balance.grenadeHearingRadius * 2, .03f);
            Destroy(gameObject);
        }

        // Equal damage to every region whatever the stance; walls block it (line of sight to body centre).
        void Blast(Vector3 source)
        {
            if (Exposure(source, owner.transform.position + Vector3.up * .9f, out float exposure, owner.transform))
                owner.ReceiveGrenadeShock(def.damage * exposure);
            foreach (var enemy in RaidEnemy.All.ToArray())
                if (!enemy.IsDown && Exposure(source, enemy.AimPoint, out exposure, enemy.transform))
                    enemy.ReceiveBlast(def.damage * exposure);
        }

        // Each fragment ray damages the region it actually hits; bodies and walls stop fragments.
        void Shrapnel(Vector3 source)
        {
            bool playerHit = false;
            foreach (var direction in ShrapnelPattern.Directions(def.fragments))
            {
                if (!Physics.Raycast(source, direction, out var hit, def.radius, ~0, QueryTriggerInteraction.Ignore)) continue;
                float damage = def.damage * (1 - hit.distance / def.radius);
                var enemy = hit.collider.GetComponentInParent<RaidEnemy>();
                if (enemy && !enemy.IsDown) enemy.ReceiveHit(damage, hit.point, direction, 5);
                else if (hit.collider.GetComponentInParent<FpsPrototype>() == owner)
                {
                    owner.ReceiveFragment(hit.point, direction, damage);
                    playerHit = true;
                }
            }
            if (playerHit) owner.ReceiveGrenadeShock(0);
        }

        // Blinds by distance and facing; guards in range and in sight are stunned.
        void Flash(Vector3 source)
        {
            Vector3 toFlash = source - owner.eye.position;
            if (toFlash.magnitude < def.radius && Clear(owner.eye.position, source, owner.transform))
            {
                float facing = Vector3.Dot(owner.eye.forward, toFlash.normalized) > .2f ? 1f : .35f;
                owner.ReceiveFlash((1 - toFlash.magnitude / def.radius) * facing, owner.balance.flashBlindSeconds);
            }
            foreach (var enemy in RaidEnemy.All.ToArray())
            {
                Vector3 eye = enemy.AimPoint;
                if (!enemy.IsDown && (eye - source).magnitude < def.radius && Clear(eye, source, enemy.transform))
                    enemy.Stun(owner.balance.flashStunSeconds);
            }
        }

        bool Clear(Vector3 from, Vector3 to, Transform ignore) =>
            !Physics.Linecast(from, to, out var hit, ~(1 << owner.gameObject.layer), QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(ignore);

        bool Exposure(Vector3 center, Vector3 point, out float fraction, Transform target)
        {
            Vector3 offset = point - center;
            float distance = offset.magnitude;
            fraction = 1 - distance / def.radius;
            return fraction > 0 && (!Physics.Raycast(center, offset.normalized, out var hit, distance,
                ~(1 << owner.gameObject.layer), QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(target));
        }
    }
}
