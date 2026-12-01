using System.Collections.Generic;
using LowSignal.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LowSignal.Editor
{
    public static class HospitalGuardBuilder
    {
        const string AssetRoot = "Assets/_Project/";
        const string DefinitionPath = AssetRoot + "Data/Archetypes/HalvorsenGuard.asset";

        public static HospitalGuardDef LoadDefinition() => LoadDefinition(DefinitionPath, null);

        // Archetypes (GDD 8.2). The guard asset keeps its tuned values; the others are created once
        // from it and then edited as data.
        public static HospitalGuardDef[] LoadArchetypes()
        {
            var guard = LoadDefinition();
            var officer = LoadDefinition(AssetRoot + "Data/Archetypes/SecurityOfficer.asset", def =>
            {
                EditorUtility.CopySerialized(guard, def);
                def.displayName = "Security Officer";
                def.uniformColor = new Color(.16f, .17f, .2f);
                def.weaponId = "wpn.halden_k7";
                def.helmetId = "armor.helmet.patrol";
                def.vestId = "armor.vest.plate";
                def.lootTable = "enemy.officer";
                def.durability = 90f;
                def.damage = 20f;
                def.attackInterval = 1.1f;
                def.penetration = 20f;
            });
            var technician = LoadDefinition(AssetRoot + "Data/Archetypes/LabTechnician.asset", def =>
            {
                EditorUtility.CopySerialized(guard, def);
                def.displayName = "Lab Technician";
                def.uniformColor = new Color(.72f, .76f, .74f);
                def.weaponId = "";
                def.helmetId = "";
                def.vestId = "";
                def.lootTable = "enemy.technician";
                def.flees = true;
                def.damage = 0f;
                def.durability = 45f;
                def.searchSpeed = 3.2f;
            });
            if (guard.displayName != "Guard") { guard.displayName = "Guard"; EditorUtility.SetDirty(guard); }
            return new[] { guard, officer, technician };
        }

        // Alpha (K7) and Bravo (Mercer 12P), GDD 8.4: fixed kits, vest and helmet.
        public static HospitalGuardDef[] LoadTeammates()
        {
            var guard = LoadDefinition();
            HospitalGuardDef Mate(string name, Color color, float damage, float interval, float range) =>
                LoadDefinition(AssetRoot + $"Data/Archetypes/Teammate{name}.asset", def =>
                {
                    EditorUtility.CopySerialized(guard, def);
                    def.displayName = name;
                    def.uniformColor = color;
                    def.damage = damage;
                    def.attackInterval = interval;
                    def.attackRange = range;
                    def.closeAccuracy = .75f;
                    def.farAccuracy = .35f;
                    def.helmetId = "armor.helmet.patrol";
                    def.vestId = "armor.vest.plate";
                    def.weaponId = name == "Alpha" ? "wpn.halden_k7" : "wpn.mercer_12p";
                });
            return new[] { Mate("Alpha", new Color(.24f, .3f, .22f), 22f, .7f, 24f), Mate("Bravo", new Color(.3f, .27f, .2f), 45f, 1.4f, 14f) };
        }

        // Builds a guard-shaped body, then swaps the guard brain for a teammate brain.
        public static Teammate BuildTeammate(Transform parent, Vector3 position, FpsPrototype player, HospitalGuardDef definition, int slot)
        {
            var guard = Build(parent, position, position + Vector3.forward, player, definition, definition.displayName);
            var serialized = new SerializedObject(guard);
            Transform Field(string name) => serialized.FindProperty(name).objectReferenceValue as Transform;
            var body = Field("body");
            var torso = Field("upperBody");
            var arms = Field("arms");
            var left = Field("leftLeg");
            var right = Field("rightLeg");
            var flash = serialized.FindProperty("flash").objectReferenceValue as GameObject;
            var go = guard.gameObject;
            Object.DestroyImmediate(guard);
            var mate = go.AddComponent<Teammate>();
            mate.Configure(player, definition, definition.displayName, slot, body, torso, arms, left, right, flash);
            return mate;
        }

        static HospitalGuardDef LoadDefinition(string path, System.Action<HospitalGuardDef> create)
        {
            var definition = AssetDatabase.LoadAssetAtPath<HospitalGuardDef>(path);
            if (definition) return definition;
            definition = ScriptableObject.CreateInstance<HospitalGuardDef>();
            create?.Invoke(definition);
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        public static HospitalGuard Build(Transform parent, Vector3 patrolStart, Vector3 patrolEnd,
            FpsPrototype player, HospitalGuardDef definition, string name)
        {
            var guard = new GameObject(name, typeof(HospitalGuard)).GetComponent<HospitalGuard>();
            guard.transform.SetParent(parent);
            guard.transform.position = patrolStart;
            Vector3 heading = patrolEnd - patrolStart;
            heading.y = 0f;
            if (heading.sqrMagnitude > .001f) guard.transform.rotation = Quaternion.LookRotation(heading);

            var agent = guard.GetComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.height = 1.8f;
            agent.radius = .29f;
            agent.autoBraking = true;
            agent.autoRepath = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var collider = guard.GetComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = .28f;
            collider.center = Vector3.up * .9f;

            Material cloth = Material(definition.displayName.Replace(" ", "") + "Uniform", definition.uniformColor);
            Material plating = Material("GuardPlating", new Color(.10f, .12f, .14f));
            Material marker = Material("GuardReflector", new Color(.79f, .46f, .20f));
            Material visor = Material("GuardVisor", new Color(.34f, .42f, .45f));
            Material glow = Material("GuardFlash", new Color(1f, .56f, .17f), true);
            var body = Pivot(guard.transform, "Uniform", Vector3.zero);
            var torso = Pivot(body, "Torso", new Vector3(0f, .76f, 0f));
            var arms = Pivot(torso, "Weapon pose", new Vector3(0f, .61f, .12f));
            arms.localRotation = Quaternion.Euler(32f, 0f, 0f);
            var left = Pivot(body, "Left hip", new Vector3(-.115f, .79f, 0f));
            var right = Pivot(body, "Right hip", new Vector3(.115f, .79f, 0f));
            var flash = Pivot(arms, "Muzzle flash", new Vector3(.08f, -.15f, .64f));

            var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = source.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(source);
            Render(torso, "GuardTorso", cube,
                new[] { cloth, plating, marker, visor },
                Box(0, 0f, .31f, 0f, .46f, .65f, .29f),
                Box(0, 0f, .72f, 0f, .19f, .21f, .20f),
                Box(1, 0f, .41f, .04f, .40f, .44f, .32f),
                Box(1, 0f, .12f, 0f, .47f, .105f, .33f),
                Box(1, 0f, .875f, 0f, .325f, .27f, .325f),
                Box(1, 0f, .99f, -.01f, .265f, .09f, .27f),
                Box(1, 0f, .34f, -.15f, .31f, .35f, .16f),
                Box(2, -.125f, .55f, .207f, .095f, .028f, .012f),
                Box(2, .125f, .55f, .207f, .095f, .028f, .012f),
                Box(2, 0f, .52f, -.235f, .21f, .03f, .014f),
                Box(3, 0f, .86f, .165f, .25f, .105f, .022f));
            Render(arms, "GuardArms", cube,
                new[] { cloth, plating, marker },
                Box(0, -.273f, -.15f, -.015f, .145f, .29f, .17f, -23f, 0f, -12f),
                Box(0, .273f, -.15f, -.015f, .145f, .29f, .17f, -23f, 0f, 12f),
                Box(0, -.17f, -.165f, .202f, .13f, .14f, .30f, 0f, 32f),
                Box(0, .17f, -.165f, .182f, .13f, .14f, .24f, 0f, -20f),
                Box(1, .08f, -.155f, .36f, .10f, .14f, .37f),
                Box(1, .08f, -.145f, .56f, .043f, .043f, .16f),
                Box(1, .08f, -.245f, .38f, .06f, .11f, .09f),
                Box(1, -.14f, -.16f, .325f, .11f, .11f, .14f),
                Box(2, -.268f, -.06f, .076f, .105f, .04f, .02f),
                Box(2, .268f, -.06f, .076f, .105f, .04f, .02f));
            var legParts = new[]
            {
                Box(0, 0f, -.17f, 0f, .19f, .37f, .23f),
                Box(0, 0f, -.48f, .01f, .165f, .29f, .20f),
                Box(1, 0f, -.34f, .115f, .16f, .14f, .07f),
                Box(1, 0f, -.66f, .015f, .175f, .23f, .22f),
                Box(1, 0f, -.74f, .062f, .18f, .094f, .31f)
            };
            Mesh legMesh = FindOrCreateMesh("GuardBoot", cube, 2, legParts);
            Render(left, legMesh, new[] { cloth, plating });
            Render(right, legMesh, new[] { cloth, plating });
            Render(flash, "GuardMuzzleFlash", cube, new[] { glow },
                Box(0, 0f, 0f, 0f, .09f, .09f, .18f, 0f, 0f, 45f),
                Box(0, 0f, 0f, .09f, .045f, .045f, .15f, 0f, 0f, 45f));
            flash.gameObject.SetActive(false);
            guard.Configure(player, definition, patrolStart, patrolEnd, body, torso, arms, left, right, flash.gameObject);
            return guard;
        }

        static Transform Pivot(Transform parent, string name, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        static Material Material(string name, Color color, bool emissive = false)
        {
            string path = AssetRoot + "Art/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .12f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", color * 3f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static (int slot, Matrix4x4 transform) Box(int slot, float x, float y, float z, float width, float height,
            float depth, float pitch = 0f, float yaw = 0f, float roll = 0f)
        {
            return (slot, Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll),
                new Vector3(width, height, depth)));
        }

        static void Render(Transform target, string meshName, Mesh cube, Material[] materials,
            params (int slot, Matrix4x4 transform)[] boxes) =>
            Render(target, FindOrCreateMesh(meshName, cube, materials.Length, boxes), materials);

        static void Render(Transform target, Mesh mesh, Material[] materials)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = target.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Mesh FindOrCreateMesh(string name, Mesh cube, int materialCount,
            (int slot, Matrix4x4 transform)[] boxes)
        {
            string path = AssetRoot + "Art/Models/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            var submeshes = new CombineInstance[materialCount];
            for (int slot = 0; slot < materialCount; slot++)
            {
                var parts = new List<CombineInstance>();
                foreach (var box in boxes)
                {
                    if (box.slot == slot)
                        parts.Add(new CombineInstance { mesh = cube, transform = box.transform });
                }
                var group = new Mesh();
                group.CombineMeshes(parts.ToArray(), true);
                submeshes[slot] = new CombineInstance { mesh = group, transform = Matrix4x4.identity };
            }

            var mesh = existing ? existing : new Mesh { name = name };
            if (existing) mesh.Clear();
            mesh.CombineMeshes(submeshes, false);
            foreach (var submesh in submeshes) Object.DestroyImmediate(submesh.mesh);
            if (!existing) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            return mesh;
        }
    }
}
