using LowSignal.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LowSignal.Editor
{
    // Graybox Stalker and Crawler bodies (A03 replaces them) and their definition assets.
    public static class CreatureBuilder
    {
        const string Root = "Assets/_Project/";

        public static CreatureDef Stalker() => Load("Stalker", def =>
        {
            def.displayName = "Stalker";
            def.kind = CreatureKind.Stalker;
            def.skin = new Color(.66f, .61f, .55f);
        });

        public static CreatureDef Crawler() => Load("Crawler", def =>
        {
            def.displayName = "Crawler";
            def.kind = CreatureKind.Crawler;
            def.hpScale = 1f;
            def.wanderSpeed = .8f;
            def.chaseSpeed = 2.6f;
            def.sightRange = 14f;
            def.meleeRange = 1.3f;
            def.meleeDamage = 12f;
            def.meleeInterval = 1.4f;
            def.lightRetreatSeconds = 0f;
            def.skin = new Color(.48f, .45f, .42f);
        });

        static CreatureDef Load(string name, System.Action<CreatureDef> create)
        {
            string path = Root + "Data/Archetypes/" + name + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<CreatureDef>(path);
            if (def) return def;
            def = ScriptableObject.CreateInstance<CreatureDef>();
            create(def);
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        public static Creature Build(Transform parent, Vector3 position, FpsPrototype player, CreatureDef def, string name)
        {
            var go = new GameObject(name, typeof(Creature));
            go.transform.SetParent(parent);
            go.transform.position = position;
            var agent = go.GetComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = .3f;
            agent.height = def.kind == CreatureKind.Crawler ? .7f : 1.9f;
            agent.angularSpeed = 540f;
            agent.acceleration = 14f;
            var collider = go.GetComponent<CapsuleCollider>();
            var skin = Material("Creature" + def.displayName, def.skin);
            var growth = Material("CreatureGrowth", new Color(.32f, .12f, .14f));
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            if (def.kind == CreatureKind.Crawler)
            {
                collider.direction = 2;
                collider.height = 1.6f;
                collider.radius = .3f;
                collider.center = new Vector3(0, .35f, 0);
                Part(body, PrimitiveType.Capsule, new Vector3(0, .35f, 0), new Vector3(.5f, .75f, .45f), skin, 90, 0);
                Part(body, PrimitiveType.Sphere, new Vector3(0, .42f, .78f), Vector3.one * .3f, skin);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(body, PrimitiveType.Cube, new Vector3(.32f * side, .22f, .45f), new Vector3(.09f, .09f, .75f), skin, 25 * side);
                    Part(body, PrimitiveType.Cube, new Vector3(.3f * side, .2f, -.55f), new Vector3(.1f, .1f, .8f), skin, -20 * side);
                }
                Part(body, PrimitiveType.Sphere, new Vector3(.1f, .55f, .1f), Vector3.one * .18f, growth);
            }
            else
            {
                collider.height = 1.9f;
                collider.radius = .26f;
                collider.center = new Vector3(0, .95f, 0);
                Part(body, PrimitiveType.Capsule, new Vector3(0, 1.15f, 0), new Vector3(.34f, .45f, .26f), skin);
                Part(body, PrimitiveType.Sphere, new Vector3(0, 1.75f, .05f), new Vector3(.22f, .27f, .24f), skin);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(body, PrimitiveType.Cube, new Vector3(.27f * side, 1.05f, .12f), new Vector3(.07f, .95f, .07f), skin, -25, 6 * side);
                    Part(body, PrimitiveType.Cube, new Vector3(.11f * side, .42f, 0), new Vector3(.09f, .85f, .09f), skin);
                }
                Part(body, PrimitiveType.Sphere, new Vector3(-.12f, 1.38f, .1f), Vector3.one * .16f, growth);
                Part(body, PrimitiveType.Sphere, new Vector3(.09f, 1.62f, -.08f), Vector3.one * .12f, growth);
            }
            var creature = go.GetComponent<Creature>();
            creature.Configure(player, def, body);
            return creature;
        }

        static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, float pitch = 0, float roll = 0)
        {
            var part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(pitch, 0, roll);
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Material Material(string name, Color color)
        {
            string path = Root + "Art/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .45f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
