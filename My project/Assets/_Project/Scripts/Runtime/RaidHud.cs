using System;
using System.Collections.Generic;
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
        RaidItem? treatment;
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

        public void Show(List<string> carried, RaidSupplies.Source source, BodyCondition body, int capacity,
            Action close, Func<RaidItem, BodyRegion, bool> treat)
        {
            if (inventory)
            {
                inventory.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(inventory.gameObject);
            }
            inventory = ui.Panel(canvas, "Inventory", new Rect(0, 0, 1280, 720), new Color(.055f, .065f, .07f, .97f));
            ui.Text(inventory, "Inventory", new Rect(50, 36, 770, 65), 46, style: FontStyles.Bold);
            ui.Button(inventory, "Close  [Tab]", new Rect(1002, 46, 228, 48), close);
            ui.Text(inventory, $"Carried   {carried.Count} / {capacity}", new Rect(50, 142, 550, 44), 26);
            ui.Text(inventory, source?.Name ?? "Treatment", new Rect(650, 142, 550, 44), 26);
            ui.Text(inventory, feedback ?? (source == null ? "Select a medical item, then choose the injured region." : "Select items to transfer them."),
                new Rect(50, 638, 1180, 38), 21, DeskUi.Muted);

            void Refresh() => Show(carried, source, body, capacity, close, treat);
            int row = 0;
            foreach (var item in RaidInventory.Items)
            {
                int count = RaidInventory.Count(carried, item);
                if (count <= 0) continue;
                Action click = null;
                if (source != null && (item != RaidItem.Carbine || count > 1))
                    click = () => { RaidInventory.Transfer(carried, source.Items, item, int.MaxValue); Refresh(); };
                else if (source == null && (item == RaidItem.Bandage || item == RaidItem.Medkit || item == RaidItem.SurgicalKit))
                    click = () => { treatment = item; feedback = "Select a region for " + RaidInventory.Label(item) + "."; Refresh(); };
                ui.Button(inventory, $"{RaidInventory.Label(item)}   ×{count}",
                    new Rect(50, 196 + row++ * 52, 550, 44), click, treatment == item);
            }

            row = 0;
            if (source != null)
            {
                foreach (var item in RaidInventory.Items)
                {
                    int count = RaidInventory.Count(source.Items, item);
                    if (count <= 0) continue;
                    ui.Button(inventory, $"{RaidInventory.Label(item)}   ×{count}",
                        new Rect(650, 196 + row++ * 52, 550, 44), carried.Count >= capacity ? null : () =>
                        { RaidInventory.Transfer(source.Items, carried, item, capacity); Refresh(); });
                }
                if (row == 0) ui.Text(inventory, "Empty", new Rect(650, 196, 550, 44), 21, DeskUi.Muted);
                return;
            }
            if (!treatment.HasValue) return;
            var selected = treatment.Value;
            foreach (BodyRegion region in Enum.GetValues(typeof(BodyRegion)))
            {
                if (!body.CanTreat(selected, region)) continue;
                ui.Button(inventory, RegionLabel(region), new Rect(650 + row / 8 * 275, 196 + row % 8 * 49, 260, 42),
                    () => { if (treat(selected, region)) close(); }, titleSize: 18);
                row++;
            }
            if (row == 0) ui.Text(inventory, "No applicable injury", new Rect(650, 196, 550, 44), 21, DeskUi.Muted);
        }

        static string RegionLabel(BodyRegion region) => System.Text.RegularExpressions.Regex.Replace(region.ToString(), "(?<!^)[A-Z]", " $0");
    }
}
