using System;
using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LowSignal
{
    public enum OperationMode { Mission, Survival }

    // The menu hub (GDD 11.1 with Edwin's 15 layout): Storage, Gear Shop, Customization (weapon bench),
    // Settings and Operations -> mode -> map -> Game Start loadout -> deploy.
    public sealed class OperationsMenu : MonoBehaviour
    {
        public const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        public const string HospitalScene = "Assets/_Project/Scenes/Hospital.unity";
        const int PageRows = 9;

        [SerializeField] GameBalance balance;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Texture backdrop;

        enum Filter { All, Weapons, Gear, Ammo, Medical, Loot }

        ProfileData profile;
        ItemDatabase items;
        DeskUi ui;
        RectTransform canvas, content;
        RaidMode mode;
        int map = -1, page;
        Filter filter;
        bool sortByValue;
        string benchWeapon;
        EquipSlot? benchSlot;

        public void Configure(GameBalance tuning, TMP_FontAsset typeface, Texture background)
        {
            balance = tuning;
            font = typeface;
            backdrop = background;
        }

        void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            items = ItemDatabase.Instance;
            profile = ProfileService.Load(balance);
            VhsController.Intensity = profile.settings.vhs;
            ui = new DeskUi(font);
            canvas = ui.Canvas(transform, "Operations Canvas", 0);
            ShowTitle();
        }

        void Save() => ProfileService.Save();

        void Screen(string section, Action back = null)
        {
            if (content)
            {
                content.gameObject.SetActive(false);
                Destroy(content.gameObject);
            }
            content = ui.Panel(canvas, "Screen", new Rect(0, 0, 1280, 720), DeskUi.Background);
            if (backdrop)
            {
                var photo = ui.Box(content, "Hospital backdrop", new Rect(0, 0, 1280, 720)).gameObject.AddComponent<RawImage>();
                photo.texture = backdrop;
                photo.color = new Color(.54f, .58f, .58f);
                photo.raycastTarget = false;
                ui.Panel(content, "Backdrop shade", new Rect(0, 0, 1280, 720), new Color(.025f, .035f, .04f, back == null ? .4f : .88f));
            }
            ui.Text(content, back == null ? "ST. ALDRIC REGIONAL HOSPITAL" : GameInfo.Title + "  /  " + section.ToUpperInvariant(),
                new Rect(50, 40, 800, 24), 16, DeskUi.Muted);
            ui.Panel(content, "Header line", new Rect(50, 78, 1180, 1), DeskUi.Edge);
            if (back != null)
            {
                ui.Text(content, section, new Rect(50, 94, 900, 66), 46);
                ui.Button(content, "Back", new Rect(50, 636, 160, 48), back);
            }
        }

        void Credits() => ui.Text(content, $"{profile.credits:N0} cr", new Rect(930, 97, 300, 58), 29,
            DeskUi.Accent, alignment: TextAlignmentOptions.Right);

        // ---------------------------------------------------------------- title

        public void ShowTitle()
        {
            Screen("Title");
            // The logotype stacks the words of the title (H08 renames GameInfo.Title).
            var words = GameInfo.Title.Split(' ');
            for (int i = 0; i < Mathf.Min(words.Length, 2); i++)
                ui.Text(content, i == 1 ? string.Join(" ", words.Skip(1)) : words[0], new Rect(44, 112 + i * 102, 700, 130), 98,
                    style: FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            ui.Button(content, "Storage", new Rect(50, 372, 292, 50), () => { page = 0; ShowStorage(); });
            ui.Button(content, "Gear Shop", new Rect(50, 430, 292, 50), () => { page = 0; ShowShop(); });
            ui.Button(content, "Customization", new Rect(50, 488, 292, 50), () => { benchWeapon = null; ShowBench(); });
            ui.Button(content, "Apartment  /  Locked", new Rect(50, 546, 292, 50), null, titleSize: 19);
            ui.Button(content, "Settings", new Rect(50, 620, 200, 44), ShowSettings, titleSize: 19);
            ui.Button(content, "Credits", new Rect(262, 620, 160, 44), ShowCredits, titleSize: 19);
            ui.Button(content, "Operations  >", new Rect(902, 620, 328, 64), ShowModes, true);
            if (!string.IsNullOrEmpty(RaidSession.LastResult))
            {
                ui.Panel(content, "Result backing", new Rect(560, 372, 670, 96), new Color(.06f, .07f, .075f, .92f));
                ui.Text(content, "LAST OPERATION", new Rect(580, 382, 600, 24), 15, DeskUi.Muted);
                ui.Text(content, RaidSession.LastResult, new Rect(580, 410, 640, 44), 20, DeskUi.Accent);
            }
        }

        // ---------------------------------------------------------------- operations

        public void ShowModes()
        {
            Screen("Operations", ShowTitle);
            ModeCard("Survival", "Hold out against waves of security.\nExtract at the dock after 5:00.", 50, RaidMode.Survival);
            ModeCard("Mission", "Clean Room\nRecover the sample and extract.", 650, RaidMode.Mission);
            ui.Button(content, "Online  /  Unavailable", new Rect(912, 636, 318, 48), null, titleSize: 19);
        }

        void ModeCard(string label, string description, int x, RaidMode target)
        {
            var card = ui.Button(content, label, new Rect(x, 178, 580, 412), () =>
            {
                mode = target;
                map = -1;
                ShowMaps();
            }, titleSize: 48);
            card.GetComponentInChildren<TMP_Text>().margin = new Vector4(36, 0, 24, 80);
            ui.Text(card.transform, description, new Rect(36, 222, 505, 90), 24, DeskUi.Muted, reference: new Vector2(580, 412));
        }

        public void ShowMaps()
        {
            Screen("Select Map", ShowModes);
            ui.Text(content, mode == RaidMode.Mission ? "MISSION  /  CLEAN ROOM" : "SURVIVAL", new Rect(50, 170, 800, 25), 17, DeskUi.Muted);
            ui.Button(content, "St. Aldric Regional Hospital", new Rect(50, 215, 702, 78), () => { map = 0; ShowMaps(); }, map == 0);
            ui.Button(content, "Confirm", new Rect(990, 626, 240, 58), map < 0 ? null : () => { page = 0; ShowLoadout(); }, true);
        }

        public void ShowLoadout()
        {
            Screen("Game Start", ShowMaps);
            var loadout = profile.loadout;
            int capacity = InventoryRules.Capacity(loadout, items, balance);
            float weight = InventoryRules.Weight(loadout, items);
            ui.Text(content, $"ST. ALDRIC  /  {(mode == RaidMode.Mission ? "CLEAN ROOM" : "SURVIVAL")}", new Rect(50, 158, 600, 30), 17, DeskUi.Muted);
            ui.Text(content, $"{weight:0.0} kg{(weight > balance.unpenalizedWeightKg ? "  /  heavy" : "")}", new Rect(930, 158, 300, 30), 17,
                weight > balance.unpenalizedWeightKg ? new Color(1f, .65f, .46f) : DeskUi.Muted, alignment: TextAlignmentOptions.Right);

            ui.Text(content, "Storage", new Rect(50, 196, 560, 34), 23);
            var stash = Grouped(profile.stash, null);
            Rows(stash, 50, 236, 560, (key, count) =>
            {
                var def = ItemKey.Def(items, key);
                var slot = InventoryRules.SlotFor(def, loadout);
                bool canPack = !slot.HasValue && loadout.items.Count < capacity;
                string verb = slot.HasValue ? "Equip" : canPack ? "Pack" : null;
                return (verb == null ? null : (Action)(() =>
                {
                    if (slot.HasValue) InventoryRules.Equip(loadout, profile.stash, key, slot.Value, items);
                    else InventoryRules.Pack(loadout, profile.stash, key, items, balance);
                    Save();
                    ShowLoadout();
                }), verb);
            }, ShowLoadout, 8);

            ui.Text(content, $"Loadout   {loadout.items.Count} / {capacity}", new Rect(660, 196, 570, 34), 23);
            int row = 0;
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
            {
                string key = loadout.Get(slot);
                string text = $"{slot,-9} {(string.IsNullOrEmpty(key) ? "-" : ItemKey.Label(items, key))}";
                ui.Button(content, text, new Rect(660, 236 + row * 30, 570, 27),
                    string.IsNullOrEmpty(key) ? null : () => { InventoryRules.Unequip(loadout, profile.stash, slot); Save(); ShowLoadout(); }, titleSize: 15);
                row++;
            }
            int y = 236 + row * 30 + 8;
            foreach (var (key, count) in InventoryRules.Group(loadout.items).Take(5))
            {
                ui.Button(content, $"{ItemKey.Label(items, key)}  x{count}   /   Unpack", new Rect(660, y, 570, 30), () =>
                {
                    loadout.items.Remove(key);
                    profile.stash.Add(key);
                    Save();
                    ShowLoadout();
                }, titleSize: 15);
                y += 33;
            }
            if (InventoryRules.Group(loadout.items).Count() > 5)
                ui.Text(content, "...", new Rect(660, y, 200, 24), 15, DeskUi.Muted);

            bool armed = !string.IsNullOrEmpty(loadout.primary) || !string.IsNullOrEmpty(loadout.sidearm);
            ui.Button(content, "Claim basic kit", new Rect(230, 636, 230, 48), () =>
            {
                foreach (string key in profile.loadout.All()) profile.stash.Add(key);
                profile.loadout = InventoryRules.BasicKit();
                Save();
                ShowLoadout();
            }, titleSize: 18);
            ui.Text(content, armed ? "Everything you carry is at risk." : "Equip a weapon to begin.",
                new Rect(480, 636, 480, 48), 18, DeskUi.Muted);
            ui.Button(content, "Begin", new Rect(990, 626, 240, 58), armed ? Begin : null, true);
        }

        void Begin()
        {
            if (RaidSession.DeploymentPending || map < 0) return;
            RaidSession.LastResult = null;
            RaidSession.Deploy(profile, mode);
            SceneManager.LoadScene(HospitalScene);
        }

        // ---------------------------------------------------------------- storage and shop

        public void ShowStorage()
        {
            Screen("Storage", ShowTitle);
            Credits();
            FilterTabs(ShowStorage);
            ui.Button(content, sortByValue ? "Sort  /  value" : "Sort  /  name", new Rect(1020, 170, 210, 36),
                () => { sortByValue = !sortByValue; ShowStorage(); }, titleSize: 16);
            var rows = Grouped(profile.stash, Matches);
            Rows(rows, 50, 220, 1180, (key, count) =>
            {
                int price = RaidSettlement.SellPrice(items, key, balance);
                return (() =>
                {
                    profile.stash.Remove(key);
                    profile.credits += price;
                    Save();
                    ShowStorage();
                }, $"Sell  {price:N0} cr");
            }, ShowStorage, 8);
        }

        public void ShowShop()
        {
            Screen("Gear Shop", ShowTitle);
            Credits();
            FilterTabs(ShowShop);
            var stock = items.items.Where(def => def && Buyable(def) && Matches(def)).OrderBy(def => def.category)
                .ThenBy(def => def.baseValue).Select(def => (def.id, 1)).ToList();
            Rows(stock, 50, 220, 1180, (key, _) =>
            {
                var def = items.Get(key);
                int price = def.baseValue;
                return (profile.credits < price ? null : (Action)(() =>
                {
                    profile.credits -= price;
                    profile.stash.Add(key);
                    Save();
                    ShowShop();
                }), $"Buy  {price:N0} cr");
            }, ShowShop, 8, showCount: false);
        }

        static bool Buyable(ItemDef def) => def.category is not (ItemCategory.Key or ItemCategory.Mission or ItemCategory.Valuable or ItemCategory.Furniture);

        void FilterTabs(Action refresh)
        {
            int x = 50;
            foreach (Filter option in Enum.GetValues(typeof(Filter)))
            {
                ui.Button(content, option.ToString(), new Rect(x, 170, 150, 36), () => { filter = option; page = 0; refresh(); }, filter == option, 16);
                x += 158;
            }
        }

        bool Matches(string key) => Matches(ItemKey.Def(items, key));

        bool Matches(ItemDef def) => def && filter switch
        {
            Filter.Weapons => def.category is ItemCategory.Weapon or ItemCategory.Part,
            Filter.Gear => def.category is ItemCategory.Armor or ItemCategory.Container or ItemCategory.Scanner,
            Filter.Ammo => def.category is ItemCategory.Magazine or ItemCategory.Grenade,
            Filter.Medical => def.category == ItemCategory.Medical,
            Filter.Loot => def.category is ItemCategory.Valuable or ItemCategory.Furniture or ItemCategory.Key or ItemCategory.Mission,
            _ => true
        };

        List<(string Key, int Count)> Grouped(IEnumerable<string> keys, Func<string, bool> include)
        {
            var groups = InventoryRules.Group(keys.Where(key => include == null || include(key)));
            return (sortByValue
                ? groups.OrderByDescending(group => ItemKey.Value(items, group.Key))
                : groups.OrderBy(group => ItemKey.Label(items, group.Key))).ToList();
        }

        // A paged list of rows. Each row shows the item and an optional action button.
        void Rows(List<(string Key, int Count)> rows, int x, int y, int width,
            Func<string, int, (Action Action, string Verb)> action, Action refresh, int perPage = PageRows, bool showCount = true)
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(rows.Count / (float)perPage));
            page = Mathf.Clamp(page, 0, pages - 1);
            int row = 0;
            foreach (var (key, count) in rows.Skip(page * perPage).Take(perPage))
            {
                var (click, verb) = action(key, count);
                var def = ItemKey.Def(items, key);
                string label = ItemKey.Label(items, key) + (showCount ? $"  x{count}" : "");
                string detail = def ? $"{def.category}  /  {ItemKey.Weight(items, key):0.0} kg" : "";
                ui.Button(content, verb == null ? label : $"{label}   /   {verb}", new Rect(x, y + row * 44, width, 38), click, titleSize: 17);
                if (width > 700) ui.Text(content, detail, new Rect(x + width - 330, y + row * 44, 310, 38), 15, DeskUi.Muted, alignment: TextAlignmentOptions.MidlineRight);
                row++;
            }
            if (rows.Count == 0) ui.Text(content, "Empty", new Rect(x, y, width, 38), 19, DeskUi.Muted);
            if (pages > 1)
            {
                // Pager sits at the right end of the list's last row so it never covers Back.
                int bottom = y + perPage * 44 + 4;
                int right = x + width - 220;
                ui.Button(content, "<", new Rect(right, bottom, 60, 30), page > 0 ? () => { page--; refresh(); } : null, titleSize: 16);
                ui.Text(content, $"{page + 1} / {pages}", new Rect(right + 70, bottom, 80, 30), 16, DeskUi.Muted, alignment: TextAlignmentOptions.Center);
                ui.Button(content, ">", new Rect(right + 160, bottom, 60, 30), page < pages - 1 ? () => { page++; refresh(); } : null, titleSize: 16);
            }
        }

        // ---------------------------------------------------------------- weapon bench

        public void ShowBench()
        {
            Screen("Customization", ShowTitle);
            var weapons = profile.stash.Concat(new[] { profile.loadout.primary, profile.loadout.sidearm })
                .Where(key => ItemKey.Def(items, key) is FirearmDef).Distinct().ToList();
            if (benchWeapon == null || !weapons.Contains(benchWeapon)) benchWeapon = weapons.FirstOrDefault();
            if (benchWeapon == null)
            {
                ui.Text(content, "No weapons in storage. Buy one in the Gear Shop.", new Rect(50, 200, 900, 40), 22, DeskUi.Muted);
                return;
            }

            int row = 0;
            foreach (string key in weapons.Take(8))
            {
                string where = key == profile.loadout.primary ? "  (primary)" : key == profile.loadout.sidearm ? "  (sidearm)" : "";
                ui.Button(content, ItemKey.Label(items, key) + where, new Rect(50, 180 + row++ * 46, 420, 40),
                    () => { benchWeapon = key; ShowBench(); }, key == benchWeapon, 16);
            }

            var gun = (FirearmDef)ItemKey.Def(items, benchWeapon);
            var installed = ItemKey.Parts(benchWeapon).Select(id => items.Get<PartDef>(id)).Where(part => part).ToList();
            row = 0;
            foreach (PartSlot slot in Enum.GetValues(typeof(PartSlot)))
            {
                var current = installed.FirstOrDefault(part => part.slot == slot);
                var options = profile.stash.Distinct().Select(id => items.Get<PartDef>(id))
                    .Where(part => part && part.slot == slot && part.Fits(gun)).ToList();
                string text = $"{slot,-11} {(current ? current.displayName : "Standard")}" + (options.Count > 0 ? $"   ({options.Count} owned)" : "");
                ui.Button(content, text, new Rect(500, 180 + row++ * 46, 420, 40), current || options.Count > 0 ? () =>
                {
                    // Cycle: standard -> each owned part -> standard. Removed parts return to storage.
                    int index = current ? options.IndexOf(current) : -1;
                    var next = index + 1 < options.Count ? options[index + 1] : null;
                    if (current) profile.stash.Add(current.id);
                    if (next) profile.stash.Remove(next.id);
                    var parts = installed.Where(part => part != current).Select(part => part.id).ToList();
                    if (next) parts.Add(next.id);
                    ReplaceWeapon(benchWeapon, ItemKey.Build(gun.id, parts));
                    Save();
                    ShowBench();
                } : null, titleSize: 16);
            }

            var stats = WeaponStatsCalculator.Compose(gun, installed);
            var baseStats = gun.stats;
            string Stat(string name, float value, float original, string format) =>
                $"{name,-12}{value.ToString(format)}" + (Mathf.Approximately(value, original) ? "" : $"  ({original.ToString(format)})");
            ui.Text(content, string.Join("\n", new[]
            {
                Stat("Damage", stats.damage, baseStats.damage, "0") + (stats.pellets > 1 ? $" x{stats.pellets}" : ""),
                Stat("Fire rate", stats.rpm, baseStats.rpm, "0") + (stats.automatic ? " auto" : ""),
                Stat("Capacity", stats.capacity, baseStats.capacity, "0"),
                Stat("Reload", stats.reload, baseStats.reload, "0.00"),
                Stat("ADS time", stats.adsTime, baseStats.adsTime, "0.00"),
                Stat("Hip spread", stats.hipSpread, baseStats.hipSpread, "0.0"),
                Stat("Recoil", stats.recoil, baseStats.recoil, "0.00"),
                Stat("Sway", stats.sway, baseStats.sway, "0.00"),
                Stat("Range", stats.range, baseStats.range, "0"),
                Stat("Loudness", stats.loudness, baseStats.loudness, "0") + " m",
                Stat("Weight", stats.weightKg, baseStats.weightKg, "0.0") + " kg",
                $"Value       {WeaponStatsCalculator.Value(gun, installed):N0} cr"
            }), new Rect(950, 180, 290, 420), 16, DeskUi.Foreground, alignment: TextAlignmentOptions.TopLeft).textWrappingMode = TextWrappingModes.Normal;
        }

        void ReplaceWeapon(string oldKey, string newKey)
        {
            if (profile.loadout.primary == oldKey) profile.loadout.primary = newKey;
            else if (profile.loadout.sidearm == oldKey) profile.loadout.sidearm = newKey;
            else if (profile.stash.Remove(oldKey)) profile.stash.Add(newKey);
            benchWeapon = newKey;
        }

        // ---------------------------------------------------------------- credits

        public void ShowCredits()
        {
            Screen("Credits", ShowTitle);
            var credits = Resources.Load<TextAsset>("Credits");
            var label = ui.Text(content, credits ? credits.text : GameInfo.Title, new Rect(50, 180, 1180, 440), 17, DeskUi.Muted,
                alignment: TextAlignmentOptions.TopLeft);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
        }

        // ---------------------------------------------------------------- settings

        public void ShowSettings()
        {
            Screen("Settings", ShowTitle);
            var s = profile.settings;
            int row = 0;
            void Setting(string label, string value, Action change)
            {
                ui.Button(content, $"{label,-18}{value}", new Rect(50, 180 + row++ * 50, 620, 42), () => { change(); Save(); ShowSettings(); }, titleSize: 18);
            }
            Setting("Mouse sensitivity", $"{s.sensitivity:0.00}", () => s.sensitivity = Step(s.sensitivity, .5f, 2f, .25f));
            Setting("Invert Y", s.invertY ? "On" : "Off", () => s.invertY = !s.invertY);
            Setting("Field of view", $"{s.fov:0}", () => s.fov = Step(s.fov, 60, 90, 5));
            Setting("VHS intensity", $"{s.vhs * 100:0}%", () => { s.vhs = Step(s.vhs, .3f, 1f, .1f); VhsController.Intensity = s.vhs; });
            Setting("Head bob", s.headBob ? "On" : "Off", () => s.headBob = !s.headBob);
            Setting("Master volume", $"{s.master * 100:0}%", () => s.master = Step(s.master, 0, 1, .1f));
            Setting("Graphics", s.quality < 0 ? "Default" : QualitySettings.names[s.quality], () =>
            {
                s.quality = s.quality + 1 >= QualitySettings.names.Length ? -1 : s.quality + 1;
                if (s.quality >= 0) QualitySettings.SetQualityLevel(s.quality, true);
            });
            ui.Button(content, "Reset profile", new Rect(990, 636, 240, 48), () =>
            {
                ProfileService.Delete();
                profile = ProfileService.Load(balance);
                Save();
                ShowSettings();
            }, titleSize: 18);
        }

        static float Step(float value, float min, float max, float step)
        {
            float next = Mathf.Round((value + step) / step) * step;
            return next > max + step * .01f ? min : next;
        }
    }
}
