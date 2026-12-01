using System;
using System.Collections.Generic;
using LowSignal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LowSignal
{
    public enum OperationMode { Mission, Survival }

    public sealed class OperationsMenu : MonoBehaviour
    {
        public const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        public const string HospitalScene = "Assets/_Project/Scenes/Hospital.unity";
        internal static OperationMode Mode { get; private set; }
        internal static List<string> ActiveKit { get; private set; }
        internal static bool DeploymentPending { get; private set; }

        [SerializeField] GameBalance balance;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Texture backdrop;

        const string SaveKey = "low-signal-operations-v1";
        [Serializable]
        sealed class StorageData
        {
            public int credits;
            public int completed;
            public List<string> stash;
        }

        StorageData profile;
        List<string> kit = new();
        DeskUi ui;
        RectTransform canvas, content;
        int map = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            ActiveKit = null;
            DeploymentPending = false;
            Mode = OperationMode.Mission;
        }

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
            profile = Read(balance);
            ui = new DeskUi(font);
            canvas = ui.Canvas(transform, "Operations Canvas", 0);
            ShowTitle();
        }

        static StorageData Read(GameBalance balance)
        {
            var data = PlayerPrefs.HasKey(SaveKey)
                ? JsonUtility.FromJson<StorageData>(PlayerPrefs.GetString(SaveKey))
                : null;
            return data?.stash != null ? data : new StorageData
            {
                credits = balance.startingCredits,
                stash = RaidInventory.Kit()
            };
        }

        static void Save(StorageData data)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        internal static bool ConsumeDeployment()
        {
            bool pending = DeploymentPending;
            DeploymentPending = false;
            return pending;
        }

        internal static void Complete(GameBalance balance, HospitalResult result, int waves)
        {
            if (ActiveKit == null) return;
            if (result == HospitalResult.Extracted || result == HospitalResult.MissingSample)
            {
                var data = Read(balance);
                data.stash.AddRange(ActiveKit);
                if (result == HospitalResult.Extracted)
                {
                    data.credits += Mode == OperationMode.Survival ? waves * balance.survivalWaveCredits
                        : data.completed++ == 0 ? balance.missionFirstCredits : balance.missionReplayCredits;
                }
                Save(data);
            }
            ActiveKit = null;
        }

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
                ui.Panel(content, "Backdrop shade", new Rect(0, 0, 1280, 720), new Color(.025f, .035f, .04f, back == null ? .4f : .85f));
            }
            ui.Text(content, back == null ? "ST. ALDRIC REGIONAL HOSPITAL" : "LOW SIGNAL  /  " + section.ToUpperInvariant(),
                new Rect(50, 40, 800, 24), 16, DeskUi.Muted);
            ui.Panel(content, "Header line", new Rect(50, 78, 1180, 1), DeskUi.Edge);
            if (back != null)
            {
                ui.Text(content, section, new Rect(50, 94, 1160, 66), 46);
                ui.Button(content, "Back", new Rect(50, 636, 160, 48), back);
            }
        }

        public void ShowTitle()
        {
            Screen("Title");
            ui.Text(content, "LOW", new Rect(44, 120, 700, 130), 98, style: FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            ui.Text(content, "SIGNAL", new Rect(44, 222, 700, 130), 98, style: FontStyles.Bold).overflowMode = TextOverflowModes.Overflow;
            ui.Button(content, "Storage", new Rect(50, 400, 292, 55), ShowStorage);
            ui.Button(content, "Gear Shop", new Rect(50, 465, 292, 55), ShowShop);
            ui.Button(content, "Customization", new Rect(50, 530, 292, 55), null);
            ui.Button(content, "Operations  >", new Rect(902, 620, 328, 64), ShowModes, true);
        }

        public void ShowModes()
        {
            Screen("Operations", ShowTitle);
            ModeCard("Survival", "Hold out against waves of security.\nExtract at the loading dock.", 50, OperationMode.Survival);
            ModeCard("Mission", "Clean Room\nRecover the sample and extract.", 650, OperationMode.Mission);
            ui.Button(content, "Online  /  Unavailable", new Rect(912, 636, 318, 48), null, titleSize: 19);
        }

        void ModeCard(string label, string description, int x, OperationMode mode)
        {
            var card = ui.Button(content, label, new Rect(x, 178, 580, 412), () =>
            {
                Mode = mode;
                map = -1;
                ShowMaps();
            }, titleSize: 48);
            var title = card.GetComponentInChildren<TMP_Text>();
            title.margin = new Vector4(36, 0, 24, 80);
            ui.Text(card.transform, description, new Rect(36, 222, 505, 90), 24, DeskUi.Muted,
                reference: new Vector2(580, 412));
        }

        public void ShowMaps()
        {
            Screen("Select Map", ShowModes);
            ui.Text(content, Mode == OperationMode.Mission ? "MISSION  /  CLEAN ROOM" : "SURVIVAL", new Rect(50, 170, 800, 25), 17, DeskUi.Muted);
            ui.Button(content, "St. Aldric Regional Hospital", new Rect(50, 215, 702, 78), () =>
            {
                map = 0;
                ShowMaps();
            }, map == 0);
            ui.Button(content, "Confirm", new Rect(990, 626, 240, 58), map < 0 ? null : SelectLoadout, true);
        }

        void SelectLoadout()
        {
            if (kit.Count == 0)
            {
                var defaults = RaidInventory.Kit();
                foreach (var item in RaidInventory.Items)
                {
                    int quantity = Mathf.Min(RaidInventory.Count(profile.stash, item),
                        RaidInventory.Count(defaults, item));
                    for (int i = 0; i < quantity && kit.Count < balance.raidSlots; i++) kit.Add(item.ToString());
                }
            }
            ShowLoadout();
        }

        public void ShowLoadout()
        {
            Screen("Game Start", ShowMaps);
            ui.Text(content, $"ST. ALDRIC  /  {(Mode == OperationMode.Mission ? "CLEAN ROOM" : "SURVIVAL")}",
                new Rect(50, 158, 1000, 30), 17, DeskUi.Muted);
            ui.Text(content, "Storage", new Rect(66, 204, 550, 36), 25);
            ui.Text(content, $"Loadout   {kit.Count} / {balance.raidSlots}", new Rect(664, 204, 550, 36), 25);
            ItemRows(66, item => RaidInventory.Count(profile.stash, item) - RaidInventory.Count(kit, item),
                item => kit.Add(item.ToString()), ShowLoadout, "Pack", kit.Count < balance.raidSlots);
            ItemRows(664, item => RaidInventory.Count(kit, item), item => kit.Remove(item.ToString()), ShowLoadout, "Remove");
            bool armed = kit.Contains(nameof(RaidItem.Carbine));
            ui.Text(content, armed ? "Your deployed gear is at risk." : "Pack a Halden K7 to begin.",
                new Rect(234, 635, 710, 48), 19, DeskUi.Muted);
            ui.Button(content, "Begin", new Rect(990, 626, 240, 58), armed ? Begin : null, true);
        }

        void Begin()
        {
            if (DeploymentPending || map < 0 || !kit.Contains(nameof(RaidItem.Carbine))) return;
            foreach (var item in RaidInventory.Items)
                if (RaidInventory.Count(kit, item) > RaidInventory.Count(profile.stash, item)) return;
            ActiveKit = new List<string>(kit);
            foreach (string id in kit) profile.stash.Remove(id);
            Save(profile);
            DeploymentPending = true;
            SceneManager.LoadScene(HospitalScene);
        }

        public void ShowStorage()
        {
            Screen("Storage", ShowTitle);
            ui.Text(content, "Stored gear", new Rect(66, 204, 550, 36), 25);
            ItemRows(66, item => RaidInventory.Count(profile.stash, item), item =>
            {
                profile.stash.Remove(item.ToString());
                kit.Clear();
                profile.credits += balance.itemPrices[(int)item] / 2;
                Save(profile);
            }, ShowStorage, "Sell", canUse: item => item != RaidItem.Carbine || RaidInventory.Count(profile.stash, item) > 1);
            if (!profile.stash.Contains(nameof(RaidItem.Carbine)))
                ui.Button(content, "Claim basic kit", new Rect(926, 626, 304, 58), () =>
                {
                    profile.stash.AddRange(RaidInventory.Kit());
                    Save(profile);
                    ShowStorage();
                }, true);
            Credits();
        }

        public void ShowShop()
        {
            Screen("Gear Shop", ShowTitle);
            Credits();
            int row = 0;
            foreach (var item in RaidInventory.Items)
            {
                int price = balance.itemPrices[(int)item];
                ui.Button(content, $"{RaidInventory.Label(item)}    /    {price:N0} cr",
                    new Rect(66, 210 + row++ * 54, 675, 46), profile.credits < price ? null : () =>
                    {
                        profile.credits -= price;
                        profile.stash.Add(item.ToString());
                        Save(profile);
                        ShowShop();
                    });
            }
        }

        void Credits() => ui.Text(content, $"{profile.credits:N0} cr", new Rect(970, 97, 260, 58), 29,
            DeskUi.Accent, alignment: TextAlignmentOptions.Right);

        void ItemRows(int x, Func<RaidItem, int> quantity, Action<RaidItem> apply, Action refresh, string action, bool available = true, Func<RaidItem, bool> canUse = null)
        {
            int row = 0;
            foreach (var item in RaidInventory.Items)
            {
                int count = quantity(item);
                if (count <= 0) continue;
                bool enabled = available && (canUse?.Invoke(item) ?? true);
                string label = $"{RaidInventory.Label(item)}  ×{count}";
                ui.Button(content, enabled ? $"{label}   /   {action}" : label,
                    new Rect(x, 250 + row++ * 46, 550, 40), enabled ? () => { apply(item); refresh(); } : null);
            }
            if (row == 0) ui.Text(content, "Empty", new Rect(x, 250, 550, 40), 20, DeskUi.Muted);
        }
    }
}
