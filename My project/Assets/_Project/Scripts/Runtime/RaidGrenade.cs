using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    public sealed class RaidGrenade : MonoBehaviour
    {
        FpsPrototype owner;
        float fuse;

        public static void Throw(FpsPrototype player)
        {
            var direction = player.eye.forward;
            var grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            grenade.name = "Blast grenade";
            grenade.transform.position = player.eye.position + direction * .4f;
            grenade.transform.localScale = Vector3.one * .13f;
            var material = HospitalEncounter.SceneMaterial(player.gun);
            if (material) grenade.GetComponent<Renderer>().sharedMaterial = material;
            Physics.IgnoreCollision(grenade.GetComponent<Collider>(), player.GetComponent<CharacterController>());
            var rigidbody = grenade.AddComponent<Rigidbody>();
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rigidbody.linearVelocity = (direction + Vector3.up * .22f) * player.balance.grenadeThrowSpeed;
            var charge = grenade.AddComponent<RaidGrenade>();
            charge.owner = player;
            charge.fuse = player.balance.grenadeFuse;
        }

        void Update()
        {
            fuse -= Time.deltaTime;
            if (fuse > 0) return;
            GetComponent<Collider>().enabled = false;
            Vector3 source = transform.position + Vector3.up * .1f;
            if (Exposure(source, owner.eye.position, out float exposure))
                owner.ReceiveGrenadeShock(owner.balance.grenadeDamage * exposure);
            foreach (var guard in owner.HospitalGuards)
                if (!guard.IsDown && Exposure(source, guard.transform.position + Vector3.up, out exposure, guard.transform))
                    guard.ReceiveBlast(owner.balance.grenadeDamage * exposure);
            Destroy(gameObject);
        }

        bool Exposure(Vector3 center, Vector3 point, out float fraction, Transform target = null)
        {
            Vector3 offset = point - center;
            float distance = offset.magnitude;
            fraction = 1 - distance / owner.balance.grenadeRadius;
            return fraction > 0 && (!Physics.Raycast(center, offset.normalized, out var hit, distance,
                ~(1 << owner.gameObject.layer), QueryTriggerInteraction.Ignore) ||
                (target && hit.transform.IsChildOf(target)));
        }
    }
}
