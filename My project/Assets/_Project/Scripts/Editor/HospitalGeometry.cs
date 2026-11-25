using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LowSignal.Editor
{
    internal sealed partial class HospitalGeometry
    {
        const string Root = "Assets/_Project/";
        const string Materials = Root + "Art/Materials/";
        const string MeshPath = Root + "Data/Levels/HospitalGeometry.asset";
        const float Ceiling = 3f;
        const float Basement = -4.8f;
        const int Sector = 12;

        internal sealed class Layout
        {
            public Vector3 Spawn, Entry, Keycard, Lab, Sample, Extraction, LockedDoor;
            public float LockedDoorYaw => 0f;
            public Vector3 LockedDoorSize => new Vector3(2.9f, 2.2f, .2f);
            public IReadOnlyList<Vector3> RoomAnchors;
            public IReadOnlyList<Vector3> Entrances;
            public IReadOnlyList<(Vector3 Start, Vector3 End)> Patrols;
        }

        sealed class FloorPlan
        {
            public readonly string Name;
            public readonly float Height;
            readonly string[] rows;
            public int Width { get; }
            public int Depth => rows.Length;
            public readonly Dictionary<string, Vector3> Points = new Dictionary<string, Vector3>();
            public readonly Dictionary<char, (string Name, Vector3 Anchor, float Ambient)> Rooms =
                new Dictionary<char, (string Name, Vector3 Anchor, float Ambient)>();
            public readonly List<Vector3> Entrances = new List<Vector3>();
            public readonly List<(Vector3, Vector3)> Patrols = new List<(Vector3, Vector3)>();
            public readonly List<(string Kind, Vector3 Position, float Yaw)> Props =
                new List<(string Kind, Vector3 Position, float Yaw)>();
            public readonly List<(string Text, Vector3 Position, float Yaw)> Signs =
                new List<(string Text, Vector3 Position, float Yaw)>();
            public Vector3 Position(int x, int z) => new Vector3(x, Height, z);

            public FloorPlan(string name, float height)
            {
                Name = name;
                Height = height;
                var lines = File.ReadAllLines(Root + "Data/Levels/" + name + ".txt");
                rows = lines.Where(line => !line.StartsWith("!", StringComparison.Ordinal)).ToArray();
                Width = rows.Max(row => row.Length);
                foreach (var line in lines.Where(line => line.StartsWith("!", StringComparison.Ordinal)))
                    Parse(line);
                for (int z = 0; z < Depth; z++)
                for (int x = 0; x < Width; x++)
                {
                    char tile = At(x, z);
                    if (tile == 'P') Points.Add("Spawn", Position(x, z));
                    if (tile == 'X' && !Points.ContainsKey("Extraction")) Points.Add("Extraction", Position(x, z));
                    if (tile >= 'a' && tile <= 'z' && tile != 'd' && !Rooms.ContainsKey(tile))
                        throw new InvalidDataException($"{name} has no legend for '{tile}' at ({x}, {z}).");
                }
                foreach (var room in Rooms)
                {
                    var anchor = room.Value.Anchor;
                    if (At((int)anchor.x, (int)anchor.z) != room.Key)
                        throw new InvalidDataException($"{name} room '{room.Value.Name}' has an anchor outside its floor.");
                }
            }

            public char At(int x, int z) =>
                z >= 0 && z < rows.Length && x >= 0 && x < rows[z].Length ? rows[z][x] : ' ';

            void Parse(string line)
            {
                string[] fields = line.Split('|');
                string[] head = Words(fields[0]);
                switch (head[0])
                {
                    case "!room":
                        Rooms.Add(head[1][0], (fields[1].Trim(), Point(Words(fields[2]), 0), Number(fields[3])));
                        break;
                    case "!point": Points.Add(head[1], Point(head, 2)); break;
                    case "!entrance": Entrances.Add(Point(head, 1)); break;
                    case "!patrol": Patrols.Add((Point(head, 1), Point(head, 3))); break;
                    case "!prop": Props.Add((head[1], Point(head, 2), Number(head[4]))); break;
                    case "!sign": Signs.Add((fields[1].Trim(), Point(head, 1), Number(head[3]))); break;
                    default: throw new InvalidDataException($"Unexpected hospital layout directive: {line}");
                }
            }

            Vector3 Point(string[] words, int index) => new Vector3(Number(words[index]), Height, Number(words[index + 1]));
            static string[] Words(string value) => value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
        }

        readonly Transform root;
        Transform collisionRoot;
        readonly Mesh cube;
        readonly Mesh cylinder;
        readonly Dictionary<Vector3Int, Dictionary<Material, List<CombineInstance>>> chunks =
            new Dictionary<Vector3Int, Dictionary<Material, List<CombineInstance>>>();

        HospitalGeometry(Transform root)
        {
            this.root = root;
            collisionRoot = Node("Structure and cover collision", root);
            cube = PrimitiveMesh(PrimitiveType.Cube);
            cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            CreatePalette();
        }

        internal static Layout Build(Transform generated)
        {
            var ground = new FloorPlan("hospital_L0", 0);
            var lab = new FloorPlan("hospital_B1", Basement);
            var builder = new HospitalGeometry(generated);
            builder.BuildFloor(ground, false);
            builder.BuildFloor(lab, true);
            builder.BuildStairs(ground, lab);
            builder.FlushMeshes();

            return new Layout
            {
                Spawn = ground.Points["Spawn"],
                Entry = ground.Points["Entry"],
                Keycard = ground.Points["Keycard"],
                LockedDoor = ground.Points["LockedDoor"],
                Lab = lab.Points["Lab"],
                Sample = lab.Points["Sample"],
                Extraction = lab.Points["Extraction"],
                RoomAnchors = ground.Rooms.Values.Concat(lab.Rooms.Values).Select(room => room.Anchor).ToArray(),
                Entrances = ground.Entrances,
                Patrols = ground.Patrols.Concat(lab.Patrols).ToArray()
            };
        }

        void BuildFloor(FloorPlan plan, bool lab)
        {
            Material floor = lab ? labFloor : lino;
            Material upper = lab ? labWall : plaster;
            Material lower = lab ? labTrim : wainscot;
            float y = plan.Height;
            collisionRoot = Node(plan.Name, collisionRoot.parent);
            for (int z = 0; z < plan.Depth; z++)
            {
                BuildRuns(plan, z, tile => tile == ',' || tile == 'P' || tile == 'F', (p, width) =>
                    Box("Asphalt", p + Vector3.down * .13f, new Vector3(width, .26f, 1), asphalt, true));
                BuildRuns(plan, z, tile => IsInterior(tile) && tile != 'S', (p, width) =>
                    Box("Floor slab", p + Vector3.down * .13f, new Vector3(width, .26f, 1), floor, true));
                BuildRuns(plan, z, IsInterior, (p, width) =>
                    Box("Ceiling panel", p + Vector3.up * (Ceiling + .08f), new Vector3(width, .16f, 1), ceiling, true));
                BuildRuns(plan, z, tile => tile == '#', (p, width) => Wall(p, width, upper, lower));
                BuildRuns(plan, z, IsDoor, (p, width) =>
                    Box("Door lintel", p + Vector3.up * 2.6f, new Vector3(width, .8f, 1), frame, true));
                BuildRuns(plan, z, tile => tile == 'F', (p, width) =>
                {
                    Box("Concrete lot barrier", p + Vector3.up * .85f, new Vector3(width, 1.7f, 1), asphalt, true);
                    Box("Barrier cap", p + Vector3.up * 1.73f, new Vector3(width, .08f, 1), concrete);
                });

                for (int x = 0; x < plan.Width; x++)
                {
                    char tile = plan.At(x, z);
                    var p = plan.Position(x, z);
                    if (tile == 'W') BarredWindow(p, upper, lower);
                    if (tile == '.' && (lab ? z == 65 && x % 8 == 0 : z == 40 && x % 8 == 0))
                        Fixture(p, lab, lab ? .32f : .27f);
                    if (tile == '.' && IsHallCenter(x, z, lab))
                    {
                        bool horizontal = lab || z == 40;
                        var edge = horizontal ? new Vector3(0, .006f, -.85f) : new Vector3(-.85f, .006f, 0);
                        var stripe = horizontal ? new Vector3(1, .012f, .08f) : new Vector3(.08f, .012f, 1);
                        Box("Inlaid corridor direction stripe", p + edge, stripe, lower);
                    }
                    if (tile == '#' && !lab && IsInterior(plan.At(x, z - 1)) && (x * 7 + z * 5) % 17 == 0)
                        Box("Paint damage", p + new Vector3(0, .81f, -.506f), new Vector3(.37f, .22f, .012f), concrete);
                }
            }

            foreach (var room in plan.Rooms.Values)
                Fixture(room.Anchor, lab, room.Ambient);
            foreach (var prop in plan.Props)
                Dress(prop.Kind, prop.Position, prop.Yaw);
            foreach (var sign in plan.Signs)
                Sign(sign.Text, sign.Position, sign.Yaw, sign.Position.z == 20 && !lab);
            if (!lab) DressParking();
        }

        static bool IsInterior(char tile) => tile != ' ' && tile != ',' && tile != 'F' && tile != 'P';
        static bool IsDoor(char tile) => tile == 'D' || tile == 'd' || tile == '=';
        static bool IsHallCenter(int x, int z, bool lab) => lab ? z == 65 : z == 40 || x == 79;

        static void BuildRuns(FloorPlan plan, int z, Func<char, bool> includes, Action<Vector3, int> build)
        {
            int x = 0;
            while (x < plan.Width)
            {
                if (!includes(plan.At(x, z)))
                {
                    x++;
                    continue;
                }

                int start = x++;
                while (x < plan.Width && x % Sector != 0 && includes(plan.At(x, z)))
                    x++;
                build(new Vector3((start + x - 1) / 2f, plan.Height, z), x - start);
            }
        }

        void Wall(Vector3 p, float width, Material upper, Material lower)
        {
            Box("Wall collision", p + Vector3.up * 1.5f, new Vector3(width, 3, 1), null, true);
            Box("Lower wall", p + Vector3.up * .55f, new Vector3(width, 1.1f, 1), lower);
            Box("Upper wall", p + Vector3.up * 2.05f, new Vector3(width, 1.9f, 1), upper);
            Box("Wall trim", p + Vector3.up * 1.1f, new Vector3(width + .004f, .055f, 1.023f), frame);
            Box("Baseboard", p + Vector3.up * .065f, new Vector3(width + .004f, .13f, 1.023f), frame);
        }

        void BarredWindow(Vector3 p, Material upper, Material lower)
        {
            Box("Window wall base", p + Vector3.up * .57f, new Vector3(1, 1.14f, 1), lower, true);
            Box("Window wall head", p + Vector3.up * 2.78f, new Vector3(1, .44f, 1), upper, true);
            Box("Window sill", p + Vector3.up * 1.17f, new Vector3(1.04f, .09f, 1.09f), concrete);
            Box("Frosted window", p + Vector3.up * 1.84f, new Vector3(1, 1.38f, .08f), nightGlass, true);
            foreach (float x in new[] { -.39f, -.195f, 0, .195f, .39f })
            foreach (float z in new[] { -.44f, .44f })
                Box("Iron window bar", p + new Vector3(x, 1.84f, z), new Vector3(.045f, 1.35f, .045f), frame);
        }

        void BuildStairs(FloorPlan upper, FloorPlan lower)
        {
            var stairTiles = new List<Vector3>();
            for (int z = 0; z < upper.Depth; z++)
            for (int x = 0; x < upper.Width; x++)
                if (upper.At(x, z) == 'S') stairTiles.Add(upper.Position(x, z));
            if (stairTiles.Count == 0) throw new InvalidDataException("Hospital ground plan is missing the stair run.");

            int start = (int)stairTiles.Min(p => p.z);
            int end = (int)stairTiles.Max(p => p.z);
            int left = (int)stairTiles.Min(p => p.x);
            int right = (int)stairTiles.Max(p => p.x);
            if (stairTiles.Count != (end - start + 1) * (right - left + 1) ||
                lower.At(left, end) != '.' || lower.At(right, end) != '.')
                throw new InvalidDataException("Hospital stairs need a rectangular run and a basement landing.");
            collisionRoot = Node("Stairwell", root);
            float width = right - left + 1;
            float length = end - start + 1;
            Vector3 top = new Vector3((left + right) / 2f, upper.Height, start - .5f);
            Vector3 bottom = new Vector3(top.x, lower.Height, end + .5f);
            Quaternion slant = Quaternion.LookRotation(bottom - top);
            Box("Stair movement ramp", (top + bottom) / 2 + slant * Vector3.down * .09f,
                new Vector3(width, .18f, Vector3.Distance(top, bottom) + .02f), null, true, slant);

            int steps = Mathf.CeilToInt((upper.Height - lower.Height) / .16f);
            float rise = (upper.Height - lower.Height) / steps;
            for (int step = 0; step < steps; step++)
            {
                Vector3 p = Vector3.Lerp(top, bottom, (step + .5f) / steps);
                Box("Stair tread", p + Vector3.down * (rise / 2), new Vector3(width, rise, length / steps), concrete);
                Box("Tread edge", p + new Vector3(0, .009f, length / steps / 2 - .04f),
                    new Vector3(width - .14f, .022f, .08f), step % 5 == 0 ? amber : frame);
            }

            foreach (int side in new[] { -1, 1 })
            {
                float x = top.x + side * (width / 2 + .12f);
                var wallCenter = new Vector3(x, lower.Height / 2, (top.z + bottom.z) / 2);
                Box("Below grade stairwell wall", wallCenter, new Vector3(.24f, -lower.Height, length), plaster, true);
                var railCenter = new Vector3(x - side * .24f, wallCenter.y + 1.03f, wallCenter.z);
                Box("Stair handrail", railCenter, new Vector3(.06f, .08f, Vector3.Distance(top, bottom)), frame, false, slant);
            }

            for (int i = 1; i <= 3; i++)
            {
                Vector3 landing = Vector3.Lerp(top, bottom, i / 4f);
                Vector3 p = new Vector3(top.x - 1.35f, landing.y + 1.65f, landing.z);
                Box("Amber maintenance sconce", p, new Vector3(.14f, .22f, .24f), amber);
                Lamp("Maintenance sconce", p + Vector3.right * .16f, SodiumLight, .9f, 4.2f);
            }
        }

        void Box(string name, Vector3 position, Vector3 size, Material material, bool collide = false,
            Quaternion? rotation = null) => Shape(name, cube, position, size, material, collide, rotation ?? Quaternion.identity);

        void Shape(string name, Mesh source, Vector3 position, Vector3 size, Material material, bool collide, Quaternion rotation)
        {
            if (collide)
            {
                var node = Node(name, collisionRoot);
                node.SetLocalPositionAndRotation(position, rotation);
                node.gameObject.AddComponent<BoxCollider>().size = size;
            }

            if (material == null) return;
            var key = new Vector3Int(Mathf.FloorToInt(position.x / Sector), position.y < -1 ? -1 : 0,
                Mathf.FloorToInt(position.z / Sector));
            if (!chunks.TryGetValue(key, out var submeshes))
            {
                submeshes = new Dictionary<Material, List<CombineInstance>>();
                chunks.Add(key, submeshes);
            }

            if (!submeshes.TryGetValue(material, out var instances))
            {
                instances = new List<CombineInstance>();
                submeshes.Add(material, instances);
            }

            instances.Add(new CombineInstance { mesh = source, transform = Matrix4x4.TRS(position, rotation, size) });
        }

        void FlushMeshes()
        {
            Mesh catalog = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!catalog)
            {
                catalog = new Mesh { name = "Hospital Sector Meshes" };
                AssetDatabase.CreateAsset(catalog, MeshPath);
            }

            var oldMeshes = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>()
                .Where(mesh => mesh != catalog).ToDictionary(mesh => mesh.name);
            Transform renderRoot = Node("Sector meshes", root);
            foreach (var chunk in chunks)
            {
                var materials = chunk.Value.Keys.OrderBy(material => material.name, StringComparer.Ordinal).ToArray();
                string name = $"Sector {chunk.Key.x} {chunk.Key.y} {chunk.Key.z}";
                bool reuse = oldMeshes.Remove(name, out var mesh);
                if (reuse) mesh.Clear();
                else mesh = new Mesh { name = name };
                mesh.indexFormat = IndexFormat.UInt32;

                var combined = new CombineInstance[materials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    var temporary = new Mesh { indexFormat = IndexFormat.UInt32 };
                    temporary.CombineMeshes(chunk.Value[materials[i]].ToArray());
                    combined[i].mesh = temporary;
                }

                mesh.CombineMeshes(combined, false, false);
                foreach (var part in combined) Object.DestroyImmediate(part.mesh);

                if (reuse) EditorUtility.SetDirty(mesh);
                else AssetDatabase.AddObjectToAsset(mesh, catalog);

                var node = Node(name, renderRoot);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }

            foreach (var orphan in oldMeshes.Values)
                Object.DestroyImmediate(orphan, true);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var proxy = GameObject.CreatePrimitive(type);
            Mesh mesh = proxy.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(proxy);
            return mesh;
        }

        static Transform Node(string name, Transform parent)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }
    }
}
