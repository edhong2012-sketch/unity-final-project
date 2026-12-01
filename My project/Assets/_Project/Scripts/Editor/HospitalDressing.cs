using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LowSignal.Editor
{
    internal sealed partial class HospitalGeometry
    {
        Material asphalt, concrete, lino, ceiling, plaster, wainscot, frame, amber, red, linen, hospitalGlow;
        Material labFloor, labWall, labTrim, labGlow, nightGlass, darkGlass;
        static readonly Color SodiumLight = new Color(1f, .56f, .25f);
        static readonly Color HospitalLight = new Color(.69f, .86f, .75f);
        static readonly Color LabLight = new Color(.59f, .87f, .93f);

        void CreatePalette()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("Hospital requires the URP Lit shader.");
            asphalt = Palette(shader, "Asphalt", new Color32(47, 51, 55, 255), .42f);
            concrete = Palette(shader, "Concrete", new Color32(106, 109, 101, 255));
            lino = Palette(shader, "Lino", new Color32(113, 121, 109, 255), .34f);
            ceiling = Palette(shader, "Ceiling", new Color32(133, 138, 127, 255));
            plaster = Palette(shader, "Plaster", new Color32(167, 172, 151, 255));
            wainscot = Palette(shader, "Wainscot", new Color32(52, 88, 78, 255), .28f);
            frame = Palette(shader, "Frame", new Color32(44, 53, 54, 255), .25f);
            amber = Palette(shader, "Amber", new Color32(223, 155, 67, 255), .22f, .65f);
            red = Palette(shader, "Safety Red", new Color32(147, 63, 54, 255), .3f);
            linen = Palette(shader, "Linen", new Color32(193, 194, 167, 255));
            hospitalGlow = Palette(shader, "Fluorescent", new Color32(181, 213, 189, 255), .18f, 1.5f);
            labFloor = Palette(shader, "Lab Floor", new Color32(110, 134, 137, 255), .35f);
            labWall = Palette(shader, "Lab Panels", new Color32(197, 218, 216, 255), .26f);
            labTrim = Palette(shader, "Lab Trim", new Color32(48, 98, 106, 255), .32f);
            labGlow = Palette(shader, "Lab Glow", new Color32(119, 219, 216, 255), .2f, 1.2f);
            nightGlass = Palette(shader, "Window Blue", new Color32(44, 79, 101, 255), .71f, .24f);
            darkGlass = Palette(shader, "Dark Glass", new Color32(28, 43, 50, 255), .76f);
        }

        static Material Palette(Shader shader, string name, Color color, float smoothness = .12f, float emission = 0f)
        {
            string path = Materials + "Hospital " + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(shader) { color = color };
            material.SetFloat("_Smoothness", smoothness);
            if (emission > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", color * emission);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        void DressParking()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.30f, .34f, .36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.045f, .064f, .079f);
            RenderSettings.fogDensity = .013f;

            var light = Node("Moonlight", root).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(.65f, .73f, .86f);
            light.intensity = .38f;
            light.shadows = LightShadows.None;
            light.transform.localRotation = Quaternion.Euler(39, -48, 0);

            for (int x = 9; x <= 91; x += 4)
            {
                if (x >= 45 && x <= 49) continue;
                Box("Faded parking stripe", new Vector3(x, .004f, 12), new Vector3(.085f, .008f, 5), concrete);
                Box("Concrete wheel stop", new Vector3(x + 1.5f, .085f, 8.8f), new Vector3(2.2f, .17f, .3f), concrete);
            }

            for (int i = 0; i < 8; i++)
                Box("Entry pedestrian crossing", new Vector3(47, .006f, 15.2f + i * .68f), new Vector3(3.1f, .013f, .28f), concrete);
            foreach (int x in new[] { 41, 44, 50, 53 })
                Box("Hospital facade mullion", new Vector3(x, 2.1f, 19.4f), new Vector3(.12f, 4.2f, .2f), frame);
            Box("Main entrance canopy", new Vector3(47, 3.15f, 18.55f), new Vector3(13, .28f, 3.35f), frame);
            Box("Canopy fluorescent", new Vector3(47, 2.98f, 18.05f), new Vector3(5, .07f, .19f), hospitalGlow);
            Lamp("Main entry lamp", new Vector3(47, 2.75f, 18), HospitalLight, 3.4f, 7f);
        }

        void Sign(string text, Vector3 position, float yaw, bool facade)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            var front = rotation * Vector3.back;
            float height = facade ? 2.68f : 2.49f;
            var origin = position + Vector3.up * height + front * .512f;
            float width = Mathf.Clamp(.102f * text.Length + .42f, 1.3f, 6.5f);
            Box("Enamel sign backing", origin, new Vector3(width, .36f, .075f), frame, false, rotation);
            Box("Sign stripe", origin + rotation * new Vector3(-width / 2 + .11f, 0, -.042f),
                new Vector3(.07f, .28f, .02f), facade ? amber : labGlow, false, rotation);

            Transform node = Node(text, root);
            node.SetLocalPositionAndRotation(origin + front * .051f, rotation);
            var label = node.gameObject.AddComponent<TextMeshPro>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Art/Fonts/Prototype.asset");
            if (font) label.font = font;
            label.text = text;
            label.fontSize = 1.8f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(width - .2f, .36f);
            label.color = new Color(.81f, .89f, .82f);
        }

        void Fixture(Vector3 p, bool lab, float strength)
        {
            Box("Fluorescent housing", p + Vector3.up * 2.96f, new Vector3(1.58f, .095f, .48f), frame);
            Box("Fluorescent diffuser", p + Vector3.up * 2.899f, new Vector3(1.37f, .043f, .28f),
                lab ? labGlow : hospitalGlow);
            Box("Ceiling seam", p + Vector3.up * 2.987f, new Vector3(2.85f, .026f, .035f), frame);
            var lamp = Lamp(lab ? "Lab luminaire" : "Fluorescent fill", p + Vector3.up * 2.68f,
                lab ? LabLight : HospitalLight, .6f + strength * 8, 4.4f + strength * 9);
            // Dim rooms get a failing tube; one fixture per room keeps it to at most two flickers.
            if (strength < .12f) lamp.gameObject.AddComponent<FlickerLight>();
        }

        Light Lamp(string name, Vector3 p, Color color, float intensity, float range)
        {
            var node = Node(name, root);
            node.localPosition = p;
            var light = node.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        void Dress(string kind, Vector3 p, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            void Piece(string name, Vector3 offset, Vector3 size, Material material, bool solid = false) =>
                Box(name, p + rotation * offset, size, material, solid, rotation);

            switch (kind)
            {
                case "car":
                case "ambulance":
                    bool ambulance = kind == "ambulance";
                    float width = ambulance ? 2.05f : 1.7f;
                    float roof = ambulance ? 1.62f : 1.08f;
                    Material body = ambulance ? linen : (yaw == 0 ? wainscot : red);
                    Piece("Vehicle body", new Vector3(0, .58f, 0), new Vector3(width, .66f, 4.5f), body, true);
                    Piece("Vehicle cabin", new Vector3(0, roof, -.25f), new Vector3(width * .88f, ambulance ? 1.56f : .58f, 2.38f), body, true);
                    Piece("Windshield", new Vector3(0, roof + .08f, .952f), new Vector3(width * .79f, .43f, .05f), darkGlass);
                    Piece("Rear glass", new Vector3(0, roof + .08f, -1.455f), new Vector3(width * .79f, .39f, .05f), darkGlass);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Piece("Door window", new Vector3(side * width * .448f, roof + .077f, -.12f),
                            new Vector3(.05f, .36f, 1.71f), darkGlass);
                        Piece("Front lamp", new Vector3(side * width * .37f, .62f, 2.255f), new Vector3(.28f, .14f, .035f), linen);
                        Piece("Tail lamp", new Vector3(side * width * .37f, .62f, -2.255f), new Vector3(.28f, .14f, .035f), red);
                        Piece("Bumper", new Vector3(0, .39f, side * 2.27f), new Vector3(width * .95f, .16f, .13f), frame);
                        foreach (int axle in new[] { -1, 1 })
                            Tube("Rubber tire", p + rotation * new Vector3(side * width * .46f, .36f, axle * 1.45f),
                                new Vector3(.68f, .24f, .68f), frame, rotation * Quaternion.Euler(0, 0, 90));
                    }
                    if (ambulance)
                        Piece("Ambulance beacon", new Vector3(0, 2.43f, .65f), new Vector3(1.15f, .15f, .25f), red);
                    break;

                case "lamp":
                    bool interior = p.y < -1;
                    float height = interior ? 2.45f : 3.9f;
                    Piece("Lamp post", new Vector3(0, height * .5f, 0), new Vector3(.14f, height, .14f), frame);
                    Piece("Lamp shade", new Vector3(0, height, .32f), new Vector3(.34f, .18f, .8f), amber);
                    Lamp("Sodium work light", p + new Vector3(0, height - .28f, .32f),
                        SodiumLight, interior ? 3.5f : 8.7f, interior ? 5.4f : 10);
                    break;

                case "counter":
                case "director":
                    Piece("Cabinet carcass", new Vector3(0, .49f, 0), new Vector3(2.48f, .98f, .8f), wainscot, true);
                    Piece("Countertop", new Vector3(0, 1, 0), new Vector3(2.62f, .09f, .89f), lino);
                    for (int door = -1; door <= 1; door++)
                    {
                        Piece("Cabinet door", new Vector3(door * .8f, .55f, -.413f), new Vector3(.75f, .65f, .04f), plaster);
                        Piece("Drawer pull", new Vector3(door * .8f, .72f, -.448f), new Vector3(.22f, .035f, .058f), frame);
                    }
                    Piece("Manila records", new Vector3(.42f, 1.054f, .22f), new Vector3(.36f, .024f, .28f), linen);
                    if (kind == "director")
                        Piece("Desk lamp", new Vector3(-.78f, 1.29f, .05f), new Vector3(.34f, .47f, .33f), amber);
                    break;

                case "bench":
                    Piece("Bench seat", new Vector3(0, .51f, 0), new Vector3(2.4f, .15f, .55f), wainscot, true);
                    Piece("Bench back", new Vector3(0, .8f, .23f), new Vector3(2.4f, .44f, .10f), wainscot);
                    foreach (int side in new[] { -1, 1 })
                        Piece("Bench foot", new Vector3(side * .89f, .23f, 0), new Vector3(.08f, .48f, .51f), frame);
                    break;

                case "column":
                    Piece("Reception pillar", new Vector3(0, 1.5f, 0), new Vector3(.84f, 3, .84f), plaster, true);
                    Piece("Pillar wainscot", new Vector3(0, .55f, 0), new Vector3(.861f, 1.1f, .861f), wainscot);
                    Piece("Skirting trim", new Vector3(0, .075f, 0), new Vector3(.899f, .15f, .899f), frame);
                    break;

                case "bed":
                case "gurney":
                case "bay":
                    bool machine = kind == "bay";
                    float bedHeight = kind == "gurney" ? .93f : .72f;
                    Piece("Bed or scanner deck", new Vector3(0, bedHeight, 0),
                        new Vector3(.89f, .24f, 2.13f), machine ? labTrim : linen, true);
                    Piece("Frame base", new Vector3(0, bedHeight - .17f, 0), new Vector3(.98f, .12f, 2.2f), frame);
                    Piece("Pillow", new Vector3(0, bedHeight + .14f, .71f), new Vector3(.72f, .10f, .39f), machine ? labWall : plaster);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Piece("Bed rail", new Vector3(side * .47f, bedHeight + .22f, 0), new Vector3(.045f, .09f, 1.52f), frame);
                        foreach (int end in new[] { -1, 1 })
                            Piece("Bed leg", new Vector3(side * .41f, bedHeight * .41f, end * .84f),
                                new Vector3(.09f, bedHeight * .82f, .09f), frame);
                    }
                    if (machine)
                    {
                        Piece("Imaging booth", new Vector3(0, 1.24f, .87f), new Vector3(1.65f, 2.48f, .48f), labWall, true);
                        Piece("Imaging aperture", new Vector3(0, 1.36f, .601f), new Vector3(1.18f, 1.41f, .065f), darkGlass);
                        Piece("Imaging panel", new Vector3(.58f, 1.95f, .551f), new Vector3(.14f, .27f, .045f), labGlow);
                    }
                    break;

                case "shelves":
                    foreach (int edge in new[] { -1, 1 })
                        Piece("Shelf upright", new Vector3(edge * .76f, .97f, 0), new Vector3(.11f, 1.94f, .62f), frame);
                    Piece("Shelf collision", new Vector3(0, .95f, 0), new Vector3(1.56f, 1.9f, .61f), null, true);
                    for (int shelf = 0; shelf < 4; shelf++)
                    {
                        float y = .22f + shelf * .45f;
                        Piece("Shelf deck", new Vector3(0, y, 0), new Vector3(1.58f, .065f, .62f), wainscot);
                        Piece("Supply carton", new Vector3((shelf % 2 == 0 ? -.4f : .43f), y + .13f, .02f),
                            new Vector3(.45f, .21f, .43f), shelf % 2 == 0 ? linen : concrete);
                    }
                    break;

                case "trolley":
                case "console":
                    bool console = kind == "console";
                    Piece("Metal equipment", new Vector3(0, .49f, 0), new Vector3(.85f, .98f, .71f), frame, true);
                    Piece("Equipment top", new Vector3(0, 1.02f, 0), new Vector3(.91f, .10f, .78f), console ? labWall : linen);
                    if (console)
                    {
                        Piece("Screen casing", new Vector3(0, 1.29f, .14f), new Vector3(.65f, .45f, .13f), frame);
                        Piece("CRT display", new Vector3(0, 1.29f, .064f), new Vector3(.53f, .32f, .04f), nightGlass);
                    }
                    else
                    {
                        Piece("Equipment handle", new Vector3(0, 1.12f, .38f), new Vector3(.57f, .08f, .085f), frame);
                    }
                    break;

                case "tank":
                case "cryo":
                    bool cryo = kind == "cryo";
                    float tankHeight = cryo ? 1.15f : 2.18f;
                    Piece("Vessel collision", new Vector3(0, tankHeight * .5f, 0), new Vector3(1.15f, tankHeight, 1.15f), null, true);
                    Tube("Specimen vessel core", p + Vector3.up * (tankHeight * .5f),
                        new Vector3(1.12f, tankHeight, 1.12f), cryo ? labWall : nightGlass, rotation);
                    foreach (float heightOffset in new[] { .18f, tankHeight - .17f })
                        Tube("Vessel ring", p + Vector3.up * heightOffset, new Vector3(1.29f, .23f, 1.29f), frame, rotation);
                    Piece("Vessel panel", new Vector3(0, tankHeight * .52f, -.57f), new Vector3(.23f, .34f, .14f), labGlow);
                    break;

                case "barricade":
                case "crates":
                    Piece("Roadblock or crate", new Vector3(0, .43f, 0), new Vector3(1.7f, .86f, .67f), concrete, true);
                    Piece("Roadblock top", new Vector3(0, .88f, 0), new Vector3(1.36f, .18f, .47f), frame);
                    foreach (int i in new[] { -1, 0, 1 })
                        Piece("Hazard marking", new Vector3(i * .47f, .59f, -.345f), new Vector3(.31f, .21f, .025f), amber);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown hospital prop '{kind}'.");
            }
        }

        void Tube(string name, Vector3 p, Vector3 size, Material material, Quaternion rotation)
        {
            size.y *= .5f;
            Shape(name, cylinder, p, size, material, false, rotation);
        }
    }
}
