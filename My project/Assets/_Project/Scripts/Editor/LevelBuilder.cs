using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace LowSignal.Editor
{
    public static class LevelBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Hospital.unity";
        const string NavMeshPath = "Assets/_Project/Data/Levels/HospitalNavMesh.asset";

        [MenuItem("Tools/Level/Build Hospital")]
        public static void BuildHospital()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play mode before building the hospital.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var hospital = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Hospital")
                ?? new GameObject("Hospital");
            var previous = hospital.transform.Find("Generated");
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            if (!hospital.transform.Find("Authored")) Child("Authored", Vector3.zero, hospital.transform);
            var generated = Child("Generated", Vector3.zero, hospital.transform);
            var navigation = Child("Geometry and navigation", Vector3.zero, generated);
            PrototypeBuilder.LoadSharedAssets(out var balance, out var weapon, out var controls);
            var layout = HospitalGeometry.Build(navigation);

            var surface = navigation.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            SaveNavigation(surface);

            var authoredRun = Child("Clean Room encounter", Vector3.zero, generated);
            Vector3 heading = Vector3.ProjectOnPlane(layout.Entry - layout.Spawn, Vector3.up);
            var player = PrototypeBuilder.BuildPlayer(layout.Spawn + Vector3.up * .05f,
                Quaternion.LookRotation(heading), balance, weapon, controls);
            player.transform.SetParent(authoredRun, true);
            player.flashlight.enabled = false;

            var markers = Child("Route markers", Vector3.zero, generated);
            var rooms = Child("Room navigation anchors", Vector3.zero, markers);
            foreach (var anchor in layout.RoomAnchors)
                Child(anchor.Name, anchor.Position, rooms);
            BuildRoomZones(layout, Child("Room zones", Vector3.zero, generated));
            var entrances = layout.Entrances.Select((point, index) =>
                Child($"Entrance {index + 1}", point, markers)).ToArray();
            var lab = Child("Lab arrival", layout.Lab, markers);
            var extraction = Child("Extraction", layout.Extraction, markers);
            var gate = BuildGate(layout.LockedDoor, layout.LockedDoorYaw, authoredRun);
            var keycard = BuildKeycard(layout.Keycard, authoredRun);
            var sample = BuildSample(layout.Sample, authoredRun);

            var guardRoot = Child("Halvorsen Security", Vector3.zero, authoredRun);
            // Ground patrols: guard, officer, guard. Lab patrols: officer, technician.
            var archetypes = HospitalGuardBuilder.LoadArchetypes();
            int[] roster = { 0, 1, 0, 1, 2 };
            var guards = layout.Patrols.Select((patrol, index) =>
            {
                var def = archetypes[roster[index % roster.Length]];
                return HospitalGuardBuilder.Build(guardRoot, patrol.Start, patrol.End, player, def,
                    $"{def.displayName} {index + 1:00}");
            }).ToArray();

            // Creatures lurk in the dark lab rooms (GDD 8.3): two Stalkers and a Crawler.
            var creatureRoot = Child("Lab creatures", Vector3.zero, authoredRun);
            var stalker = CreatureBuilder.Stalker();
            var crawler = CreatureBuilder.Crawler();
            foreach (var (room, def) in new[] { ("Specimen Lab", stalker), ("Operating Theatre", stalker), ("Observation", crawler) })
            {
                var anchor = layout.RoomAnchors.FirstOrDefault(item => item.Name == room);
                if (anchor.Name != null)
                    CreatureBuilder.Build(creatureRoot, anchor.Position + new Vector3(1f, 0, 1f), player, def, $"{def.displayName} ({room})");
            }

            var squadRoot = Child("Squad", Vector3.zero, authoredRun);
            var mates = HospitalGuardBuilder.LoadTeammates();
            for (int i = 0; i < mates.Length; i++)
                HospitalGuardBuilder.BuildTeammate(squadRoot, layout.Spawn + new Vector3(i == 0 ? -1.2f : 1.2f, 0, -1.5f), player, mates[i], i);

            var encounter = authoredRun.gameObject.AddComponent<HospitalEncounter>();
            encounter.Configure(player, entrances, keycard, gate, lab, sample, extraction, guards);
            player.AttachHospital(encounter);
            PrototypeBuilder.BuildUI(player, encounter, authoredRun);

            BakeOcclusion(generated);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            OperationsMenuBuilder.RegisterScenes();
            Selection.activeGameObject = hospital;
            ValidateHospital();
        }

        // Walls hide most of the building from any one room. Baked occlusion culling skips what they
        // hide, which keeps Web draw calls near the TECH 8 budget (T26). Only generated geometry is
        // static; guards, teammates, loot and the shutter stay dynamic.
        static void BakeOcclusion(Transform generated)
        {
            // Sign text meshes have no normals, which the bake cannot read; they stay dynamic.
            foreach (var renderer in generated.GetComponentsInChildren<MeshRenderer>(true))
                if (!renderer.GetComponent<TMPro.TMP_Text>())
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                        StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            StaticOcclusionCulling.smallestOccluder = 1.5f;
            StaticOcclusionCulling.smallestHole = .25f;
            StaticOcclusionCulling.backfaceThreshold = 100;
            StaticOcclusionCulling.Compute();
        }

        [MenuItem("Tools/Level/Validate Hospital")]
        public static void ValidateHospital()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Open Hospital.unity first.");
            var root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Hospital");
            if (!root) throw new InvalidOperationException("Build Hospital to generate its route.");
            var rooms = root.transform.Find("Generated/Route markers/Room navigation anchors");
            var extraction = root.transform.Find("Generated/Route markers/Extraction");
            var player = root.GetComponentInChildren<FpsPrototype>();
            var surface = root.GetComponentInChildren<NavMeshSurface>();
            if (!rooms || rooms.childCount == 0 || !extraction || !player || !surface || !surface.navMeshData)
                throw new InvalidOperationException("Missing hospital route, room anchors, player, or baked navigation.");

            var path = new NavMeshPath();
            var unreachable = rooms.Cast<Transform>().Append(extraction)
                .Where(point => !HasPath(player.transform.position, point.position, path))
                .Select(point => $"{point.name} at {point.position}").ToArray();
            if (unreachable.Length > 0)
                throw new InvalidOperationException("Hospital navigation is unreachable at " + string.Join(", ", unreachable));

            var guards = root.GetComponentsInChildren<HospitalGuard>();
            if (guards.Length == 0 || guards.Any(guard =>
                !HasPath(guard.transform.position, guard.PatrolEnd, path, .8f)))
                throw new InvalidOperationException("Hospital guard routes are missing or disconnected.");

            var zones = root.GetComponentsInChildren<RoomZone>();
            if (zones.Length != rooms.childCount || zones.Any(zone => zone.CheckPoints.Length == 0))
                throw new InvalidOperationException($"Expected {rooms.childCount} room zones with check points, found {zones.Length}.");

            Debug.Log($"Hospital validated with {rooms.childCount} reachable rooms, a route to extraction, and {guards.Length} guard patrols.");
        }

        static bool HasPath(Vector3 from, Vector3 to, NavMeshPath path, float sampleRadius = 2f)
        {
            return NavMesh.SamplePosition(from, out var start, sampleRadius, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out var target, sampleRadius, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, target.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        static void SaveNavigation(NavMeshSurface surface)
        {
            var baked = surface.navMeshData;
            if (!baked) throw new InvalidOperationException("Hospital NavMesh bake did not produce any data.");
            baked.name = Path.GetFileNameWithoutExtension(NavMeshPath);
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            if (!existing)
            {
                AssetDatabase.CreateAsset(baked, NavMeshPath);
                return;
            }

            surface.RemoveData();
            EditorUtility.CopySerialized(baked, existing);
            EditorUtility.SetDirty(existing);
            surface.navMeshData = existing;
            surface.AddData();
            UnityEngine.Object.DestroyImmediate(baked);
        }

        static void BuildRoomZones(HospitalGeometry.Layout layout, Transform parent)
        {
            int ignore = LayerMask.NameToLayer("Ignore Raycast");
            foreach (var room in layout.RoomZones)
            {
                var zone = Child(room.Name, room.Bounds.center, parent);
                zone.gameObject.layer = ignore;
                var trigger = zone.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = room.Bounds.size;
                // Check points: the anchor plus the four inset corners that sit on the NavMesh.
                var points = new[] { room.Anchor, new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) }
                    .Select((offset, index) => index == 0 ? offset : new Vector3(
                        room.Bounds.center.x + offset.x * Mathf.Max(0, room.Bounds.extents.x - 1.2f),
                        room.Anchor.y,
                        room.Bounds.center.z + offset.z * Mathf.Max(0, room.Bounds.extents.z - 1.2f)))
                    .Where(point => NavMesh.SamplePosition(point, out _, .8f, NavMesh.AllAreas))
                    .Select(point => Child("Check point", point, zone)).ToArray();
                zone.gameObject.AddComponent<RoomZone>().Configure(room.Name, room.Ambient, points);
            }
        }

        static Transform BuildGate(Vector3 position, float yaw, Transform parent)
        {
            var gate = Child("Locked maintenance access", position + Vector3.up * 1.1f, parent);
            gate.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 size = new Vector3(2.9f, 2.2f, .2f);
            Box("Reinforced shutter", gate, Vector3.zero, size, PrototypeBuilder.Gunmetal);
            var obstacle = gate.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carving = true;
            // Validate the underlying route in Edit mode. The encounter enables carving at deployment.
            obstacle.enabled = false;
            for (int i = 0; i < 5; i++)
                Box("Shutter rib", gate, new Vector3(0, -.85f + i * .4f, -.11f),
                    new Vector3(2.86f, .05f, .06f), PrototypeBuilder.TargetMaterial, false);
            Box("Access reader", gate, new Vector3(.97f, 0, -.16f),
                new Vector3(.16f, .25f, .08f), PrototypeBuilder.Fluorescent, false);
            return gate;
        }

        static Transform BuildKeycard(Vector3 position, Transform parent)
        {
            var key = Child("Lab access keycard", position + Vector3.up * .9f, parent);
            Box("Reader card", key, Vector3.zero,
                new Vector3(.26f, .035f, .17f), PrototypeBuilder.Fluorescent, false);
            Box("Magnetic stripe", key, new Vector3(0, .022f, .037f),
                new Vector3(.24f, .008f, .035f), PrototypeBuilder.Gunmetal, false);
            AddPedestal(position, parent);
            return key;
        }

        static Transform BuildSample(Vector3 position, Transform parent)
        {
            var sample = Child("Biological sample case", position + Vector3.up * 1.02f, parent);
            Box("Case shell", sample, Vector3.zero,
                new Vector3(.64f, .25f, .4f), PrototypeBuilder.TargetMaterial, false);
            Box("Lid", sample, new Vector3(0, .105f, 0),
                new Vector3(.66f, .07f, .42f), PrototypeBuilder.Gunmetal, false);
            Box("Latch", sample, new Vector3(0, .024f, -.21f),
                new Vector3(.13f, .1f, .035f), PrototypeBuilder.Fluorescent, false);
            AddPedestal(position, parent);
            return sample;
        }

        static void AddPedestal(Vector3 position, Transform parent)
        {
            var stand = Child("Equipment stand", position, parent);
            Box("Stand base", stand, new Vector3(0, .41f, 0),
                new Vector3(.48f, .82f, .4f), PrototypeBuilder.Gunmetal);
            Box("Stand top", stand, new Vector3(0, .84f, 0),
                new Vector3(.75f, .06f, .56f), PrototypeBuilder.Gunmetal);
        }

        static Transform Box(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, bool collidable = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collidable) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            return box.transform;
        }

        static Transform Child(string name, Vector3 position, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.position = position;
            return child;
        }
    }
}
