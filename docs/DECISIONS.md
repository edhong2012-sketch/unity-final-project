# Decision Log

Source: `Edwin Unity Final Project.pdf` (design text plus 5 mood images), followed by a design interview with Julian and Edwin on **2026-11-02**. Agents: don't reverse anything here without a human saying so. Add new decisions at the bottom with a date.

## Decided by the humans (2026-11-02)

| # | Topic | Decision |
|---|---|---|
| D1 | Who builds | **AI agents (Codex / Claude Code) write the code and make the assets.** Julian and Edwin direct and playtest. |
| D2 | Timeline | **5 weeks** (Nov 2 → about Dec 6, 2026). |
| D3 | Scope | **Vertical slice + Survival:** 1 map, 1 story mission, Survival on the same map, the full combat model, squad, menu hub with Storage/Loadout/Game Start. Apartment and extra maps are stretch goals. |
| D4 | Engine | **Unity 6000.6.7f1 + URP** (the version `My project/` uses). Changed from the planned 6000.0.81f1 by Edwin on 2026-12-01. |
| D5 | Art | **AI-made assets through Blender MCP.** Rigs and animations through Mixamo, with a CC0 base humanoid. |
| D6 | Audio | Free CC0 / royalty-free packs + freesound + generated UI sounds. |
| D7 | Platforms | **Mac + Web.** Web is **required** (every milestone must run in a browser), hosted on itch.io. |
| D8 | Multiplayer | **None.** Single-player only. |
| D9 | Map | **Hospital with a hidden basement bio-lab. You start outside in a parking area.** Extraction is at the far end. |
| D10 | Enemies | **Humans + mutated creatures in the lab.** Creatures: **Stalker** and **Crawler**, both humanoid (shared rig and limb system). The proposed armored "Brute" was rejected in favour of the Crawler. |
| D11 | Squad | **2 teammates** (Alpha, Bravo). Orders: Follow, Hold, Move Here, **Check Room**, and **Split Up** to check individual areas. Downed + revive. Fixed kits. Back next mission if they die. |
| D12 | Limb damage | 15 regions, **left and right tracked separately**. Destroyed-limb effects, wounds (bleed/fracture) and medical items as proposed. The same model for the player, teammates, enemies and creatures. 25% one-hop spread (from the PDF). |
| D13 | Weapons | **Deep customization** (6 part slots + ammo types). **Only SMGs, pistols and shotguns.** |
| D14 | Economy | Owned stash. Buy with credits. **Lose what you carried on death. Free basic kit. No per-mission budget cap** (this overrides the PDF's "limited budget per mission"). |
| D15 | Market | **Buy/Sell tabs inside Storage.** Apartment shown **locked** in the menu. |
| D16 | Inventory | **Slots + weight**, not a grid. Two-panel loot transfer. |
| D17 | Survival | Waves. **Exfil opens after 5 minutes at the other end of the map.** Money scales with waves. Furniture and rare items at milestones. Teammates included. Creatures in later waves. |
| D18 | HUD | Hardcore. **No ammo counter** (hold R mag check). **Health only through an in-game item used by hand** (Diagnostic Scanner). Compass + objective line + REC overlay. |
| D19 | Agent editor access | **Unity's official agent plugin + `unity` CLI** (installed for Codex) driving the editor through `com.unity.pipeline`, plus editor builder scripts and batch tests. |
| D20 | VHS | Always on. **REC ● timestamp overlay.** Intensity slider (minimum about 30%). |
| D21 | Title / premise | **Placeholder: "LOW SIGNAL"**, St. Aldric Regional Hospital, Halvorsen Biotechnica. Edwin picks the final title later (ROADMAP H08). |

## Assumed by Claude (the humans ended the interview, so these are defaults — change any of them)

| # | Assumption | Where |
|---|---|---|
| A1 | No jump or vault at all (the PDF lists only crouch / prone / peek / sprint / dive). | GDD §3.1 |
| A2 | Every number (speeds, HP, prices, waves) is a **starting value for tuning**, kept in `GameBalance` / defs. | GDD (tune) |
| A3 | The 3rd grenade type is a **Flashbang**. | GDD §7 |
| A4 | Ears are two regions (L/R). Hands count as forearm and feet as lower leg. The head splits into HeadTop (helmet) and HeadFront collider zones, both = Face. | GDD §5.1 |
| A5 | Damage to an already-destroyed region passes 0.5× to the torso-side neighbour. A body-wide **blood pool** drives bleed deaths. | GDD §5.2–5.3 |
| A6 | Armor class / durability / penetration formula. | GDD §5.4 |
| A7 | Loadout = 1 primary (any class) + 1 sidearm (pistol). | GDD §6.1 |
| A8 | Hitscan ballistics (Web performance). | GDD §6.4 |
| A9 | Starting ₡12,000, sell price 50%, mission reward ₡10k first time / ₡4k on replays. | GDD §11 |
| A10 | Extracting without the sample case = mission failed: keep loot, no reward. | GDD §9.2 |
| A11 | Alpha = SMG (Halden K7), Bravo = shotgun (Mercer 12P). | GDD §8.4 |
| A12 | Survival: Stalkers from wave 3, Crawlers from wave 4, 20 s break between waves, at most 8 active AI, milestones at 5/10/15. | GDD §12 |
| A13 | Key bindings (no Ctrl/F-keys because of the browser). | GDD §3.4 |
| A14 | Night-time setting. | GDD §9.1 |
| A15 | uGUI + TMP, ASCII level layouts + generated graybox, Newtonsoft JSON, PlayerPrefs save. | TECH |
| A16 | Teammate "Split Up" picks the nearest unchecked rooms within 25 m. | GDD §8.4 |
| A17 | A **click-to-start** Boot screen (browsers need it for audio and pointer lock). | TECH §4 |

## Later decisions

<!-- YYYY-MM-DD — decision — who decided — why -->

### 2026-11-30 — Operations and injury feedback

Edwin requested a grey title menu with Storage, Gear Shop and Customization on the left, plus Operations at the bottom right. The local Mission and Survival choices each go through map selection and a pre-deployment loadout. Customization and Online are placeholders.

The gameplay HUD now includes arm and leg stamina, a color-coded body silhouette, and adjacent active debuff indicators. The silhouette is a condition display. The no-health-bars rule remains in force. See [the request checklist](OPERATIONS-UPDATE.md) and [GDD §15](GDD.md#15-operations-and-injury-update).

### 2026-12-01 — Editor version and pace

Edwin chose to stay on Unity 6000.6.7f1, the editor the project already uses, including for Web builds. The 6000.0.81f1 migration is dropped. Edwin also asked agents to work through the whole roadmap at a basic level without stopping between tasks, and approved the P03 Operations update after testing it.
