using System;
using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LowSignal
{
    internal sealed class RaidHud
    {
        static readonly Rect[] BodyShapes =
        {
            new(1201, 30, 21, 20), new(1196, 34, 4, 10), new(1223, 34, 4, 10),
            new(1206, 51, 11, 5), new(1198, 57, 27, 22), new(1198, 80, 27, 12),
            new(1198, 93, 27, 6), new(1186, 58, 10, 18), new(1227, 58, 10, 18),
            new(1184, 77, 10, 18), new(1229, 77, 10, 18),
            new(1198, 100, 13, 18), new(1212, 100, 13, 18),
            new(1198, 119, 12, 18), new(1213, 119, 12, 18)
        };
        readonly DeskUi ui;
        readonly RectTransform canvas, hud;
        readonly RectTransform arms, legs;
        readonly Image[] regions = new Image[15];
        readonly TMP_Text pain, bleeding, lungs, shock;
        RectTransform inventory;
        MedicalDef treatment;
        TMP_Text radio, wheelTarget;
        RectTransform wheel;
        Button[] wheelOptions;
        Image whiteout;
        string feedback;

        public bool IsOpen => inventory && inventory.gameObject.activeSelf;

        public RaidHud(FpsPrototype player, bool hasBody)
        {
            ui = new DeskUi(player.rec.font);
            canvas = ui.Canvas(player.transform, "Raid UI", 2);
            hud = ui.Box(canvas, "Raid status", new Rect(0, 0, 1280, 720));
            ui.Panel(hud, "Stamina backing", new Rect(34, 602, 245, 79), new Color(.06f, .07f, .075f, .9f));
            legs = Stamina("LEGS", 617);
            arms = Stamina("ARMS", 649);
            if (!hasBody) return;
            ui.Panel(hud, "Body backing", new Rect(1040, 20, 214, 129), new Color(.06f, .07f, .075f, .9f));
            for (int i = 0; i < regions.Length; i++)
                regions[i] = ui.Panel(hud, ((BodyRegion)i).ToString(), BodyShapes[i], DeskUi.Accent).GetComponent<Image>();
            pain = Badge("!  Pain", 29);
            bleeding = Badge("+  Bleed", 56);
            lungs = Badge("~  Lungs", 83);
            shock = Badge("*  Shock", 110);
            whiteout = ui.Panel(canvas, "Flash whiteout", new Rect(0, 0, 1280, 720), new Color(1, 1, 1, 0)).GetComponent<Image>();
            radio = ui.Text(hud, "", new Rect(300, 560, 680, 30), 19, DeskUi.Accent, alignment: TextAlignmentOptions.Center);
            wheel = ui.Box(canvas, "Command wheel", new Rect(0, 0, 1280, 720));
            wheelTarget = ui.Text(wheel, "", new Rect(540, 345, 200, 30), 18, DeskUi.Foreground, FontStyles.Bold, TextAlignmentOptions.Center);
            wheelOptions = new Button[SquadController.Orders.Length];
            for (int i = 0; i < wheelOptions.Length; i++)
            {
                float angle = i * 72f * Mathf.Deg2Rad;
                var center = new Vector2(640 + Mathf.Sin(angle) * 170, 360 - Mathf.Cos(angle) * 150);
                wheelOptions[i] = ui.Button(wheel, SquadController.Label(SquadController.Orders[i]),
                    new Rect(center.x - 95, center.y - 22, 190, 44), () => { }, titleSize: 18);
                wheelOptions[i].interactable = false;
            }
            wheel.gameObject.SetActive(false);
            ui.Button(player.pausePanel.transform, "Inventory  [Tab]", new Rect(916, 620, 314, 48), player.ToggleInventory);
        }

        RectTransform Stamina(string label, int y)
        {
            ui.Text(hud, label, new Rect(48, y - 4, 60, 24), 15);
            var track = ui.Panel(hud, label + " track", new Rect(115, y + 3, 145, 9), DeskUi.PanelTint);
            return ui.Panel(track, label + " fill", new Rect(0, 0, 1280, 720), DeskUi.Accent);
        }

        TMP_Text Badge(string label, int y) => ui.Text(hud, label,
            new Rect(1050, y, 128, 23), 17, new Color(1f, .65f, .46f), FontStyles.Bold);

        public void Squad(SquadController squad, string line)
        {
            if (radio) radio.text = line ?? "";
            if (!wheel || squad == null) return;
            wheel.gameObject.SetActive(squad.WheelOpen);
            if (!squad.WheelOpen) return;
            wheelTarget.text = "Order  /  " + squad.Target;
            for (int i = 0; i < wheelOptions.Length; i++)
                wheelOptions[i].targetGraphic.color = i == squad.Selected ? new Color(.46f, .51f, .46f) : new Color(.14f, .15f, .16f, .92f);
        }

        public void Flash(float amount)
        {
            if (whiteout) whiteout.color = new Color(1, 1, 1, Mathf.Clamp01(amount));
        }

        public void Update(float armValue, float legValue, BodyCondition body, bool visible)
        {
            hud.gameObject.SetActive(visible);
            arms.anchorMax = new Vector2(armValue, 1);
            legs.anchorMax = new Vector2(legValue, 1);
            if (body == null) return;
            for (int i = 0; i < regions.Length; i++)
            {
                var region = (BodyRegion)i;
                float fraction = body.Fraction(region);
                regions[i].color = fraction == 0 ? new Color(.21f, .22f, .22f)
                    : body.Fractured(region) ? new Color(.96f, .43f, .32f)
                    : Color.Lerp(new Color(.89f, .32f, .28f), DeskUi.Accent, fraction);
            }
            pain.gameObject.SetActive(body.Pain);
            bleeding.gameObject.SetActive(body.Bleeding);
            lungs.gameObject.SetActive(body.LungDamage);
            shock.gameObject.SetActive(body.Shock);
        }

        public void Close()
        {
            if (inventory) inventory.gameObject.SetActive(false);
            treatment = null;
            feedback = null;
        }

        // Two panels: what you carry, and either a container or body you are looting, or the
        // treatment list. Treating a chosen region needs the Diagnostic Scanner (GDD 5.6).
        public void Show(FpsPrototype player, RaidSupplies.Source source, Action close, Func<MedicalDef, BodyRegion, bool> treat)
        {
            if (inventory)
            {
                inventory.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(inventory.gameObject);
            }
            var items = player.Items;
            var carried = player.Carried;
            var body = player.Condition;
            int capacity = InventoryRules.Capacity(player.Loadout, items, player.balance);
            float weight = InventoryRules.Weight(player.Loadout, items);
            inventory = ui.Panel(canvas, "Inventory", new Rect(0, 0, 1280, 720), new Color(.055f, .065f, .07f, .97f));
            ui.Text(inventory, "Inventory", new Rect(50, 30, 700, 60), 44, style: FontStyles.Bold);
            ui.Button(inventory, "Close  [Tab]", new Rect(1002, 40, 228, 46), close);
            var loadout = player.Loadout;
            ui.Text(inventory, $"{Name(items, loadout.primary)}  /  {Name(items, loadout.sidearm)}  /  helmet {Name(items, loadout.helmet)}  /  vest {Name(items, loadout.vest)}",
                new Rect(50, 92, 1180, 26), 16, DeskUi.Muted);
            ui.Text(inventory, $"Carried   {carried.Count} / {capacity}   {weight:0.0} kg", new Rect(50, 132, 560, 40), 24,
                weight > player.balance.unpenalizedWeightKg ? new Color(1f, .65f, .46f) : DeskUi.Foreground);
            ui.Text(inventory, source?.Name ?? "Treatment", new Rect(650, 132, 580, 40), 24);
            ui.Text(inventory, feedback ?? (source == null
                    ? player.HasScanner ? "Select a medical item, then the region to treat." : "No Diagnostic Scanner. Use H for quick heal."
                    : "Select items to move them."),
                new Rect(50, 646, 1180, 36), 19, DeskUi.Muted);

            void Refresh() => Show(player, source, close, treat);
            int row = 0;
            foreach (var (key, count) in InventoryRules.Group(carried).Take(11))
            {
                Action click = null;
                var med = items.Get<MedicalDef>(key);
                if (source != null) click = () => { InventoryRules.Move(carried, source.Items, key, int.MaxValue); Refresh(); };
                else if (med && player.HasScanner)
                    click = () => { treatment = med; feedback = "Select a region for " + med.displayName + "."; Refresh(); };
                ui.Button(inventory, $"{ItemKey.Label(items, key)}   x{count}", new Rect(50, 180 + row++ * 41, 560, 37), click,
                    treatment && treatment.id == key, 17);
            }
            if (row == 0) ui.Text(inventory, "Empty", new Rect(50, 180, 560, 37), 19, DeskUi.Muted);

            row = 0;
            if (source != null)
            {
                foreach (var (key, count) in InventoryRules.Group(source.Items).Take(11))
                    ui.Button(inventory, $"{ItemKey.Label(items, key)}   x{count}", new Rect(650, 180 + row++ * 41, 580, 37),
                        carried.Count >= capacity ? null : () => { InventoryRules.Move(source.Items, carried, key, capacity); Refresh(); }, titleSize: 17);
                if (row == 0) ui.Text(inventory, "Empty", new Rect(650, 180, 580, 37), 19, DeskUi.Muted);
                return;
            }
            if (!treatment || !player.HasScanner) return;
            var selected = treatment;
            foreach (BodyRegion region in Enum.GetValues(typeof(BodyRegion)))
            {
                if (!body.CanTreat(selected.kind, region)) continue;
                string label = BodyCondition.BodyWide(selected.kind) ? "Whole body" : RegionLabel(region);
                ui.Button(inventory, label, new Rect(650 + row / 9 * 290, 180 + row % 9 * 46, 280, 40),
                    () => { if (treat(selected, region)) close(); }, titleSize: 17);
                row++;
            }
            if (row == 0) ui.Text(inventory, "No applicable injury", new Rect(650, 180, 580, 40), 19, DeskUi.Muted);
        }

        static string Name(ItemDatabase items, string key) => string.IsNullOrEmpty(key) ? "-" : ItemKey.Label(items, key);

        static string RegionLabel(BodyRegion region) => System.Text.RegularExpressions.Regex.Replace(region.ToString(), "(?<!^)[A-Z]", " $0");
    }
}
