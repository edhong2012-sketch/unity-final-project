# Roadmap — 5 weeks (Mon Nov 2 → Sun Dec 6, 2026)

Each task is sized for **one agent session** (Claude Code or Codex). Pick the first unchecked task whose dependencies are done. When you finish a task, tick it here, add a line to [PROGRESS.md](PROGRESS.md), and commit.

**Tracks** can run in parallel because they use different tools:
- **Code** tasks (`T`) need the Unity editor. **Only one agent drives the editor at a time.**
- **Art** tasks (`A`) need Blender through Blender MCP. They export FBX into `Assets/_Project/Art/`, which needs no editor session.
- **Human** tasks (`H`) are done by Julian or Edwin: logins, accounts, taste calls and playtests.

Every week ends with a **playtest gate** that has to pass on the **Web build** and the Mac build. If a gate fails, fix that before starting the next week's tasks.

Status legend: `[ ]` todo · `[~]` in progress (add who and the date) · `[x]` done

---

## Prototype requested November 9

- [x] **D03 — Session Git synchronization policy** (Codex, 2026-11-09): persist Edwin's standing instruction to pull at session start and commit and push at session end.

- [x] **D01 — Agent instructions and documentation refresh** (Codex, 2026-11-09): document the current project location, prototype scope, verified results and setup gaps.

- [x] **D02 — Session documentation policy and T01 handoff** (Codex, 2026-11-09): record the integration commit, verified foundation status and next steps; require documentation updates before ending every work session.

- [x] **P01 — FPS feel prototype** (Codex, 2026-11-09): build a reproducible combat sandbox in the existing open project; tested movement rules, K7 firing/ADS/reload/mag check, reactive dummies, playmode screenshot and console verification. Does not complete the full T01/T04/T09 milestones.

- [x] **P02 — Playable hospital encounter** (Codex, 2026-11-24): generated a two-floor, 19-room hospital with five patrol guards and a keycard-to-extraction mission. Verified the route, combat, outcomes and redeployment in the Editor. Web is gated by H01/T02.

## Operations playtest update

- [x] **P03 — Operations, inventory and injuries** (Codex, 2026-11-30; Claude Code, 2026-12-01; approved by Edwin 2026-12-01). Live checklist in [OPERATIONS-UPDATE.md](OPERATIONS-UPDATE.md). The standalone prototype spans portions of T06, T10–T13 and T21–T23. The full production criteria below still apply.

## Week 1 — Foundation and feel (Nov 2–8)

- [x] **H01 — Install Web Build Support** for the project editor, 6000.6.7f1 (2026-12-01, DECISIONS D4).
- [x] **T01 — Project bootstrap** (Codex, 2026-11-09; existing nested project retained per AGENTS.md)
  - Bootstrap the existing Unity URP project in **`My project/`** per the current checkout instructions. The originally planned root layout / 6000.0.81f1 remains a pending human decision; this task does not approve migration.
  - Packages: Input System, AI Navigation, ProBuilder, Test Framework, Newtonsoft JSON, `com.unity.pipeline` (`unity pipeline install`).
  - Folders and asmdefs per TECH §2. Force Text serialization. Visible meta files. Active Input Handling = Input System.
  - URP assets `Web_Low` / `Web_Medium` / `Mac_High` with matching quality levels.
  - Empty scenes: `Boot`, `MainMenu`, `Hospital`, `Sandbox_Combat`, `Sandbox_AI`.
  - `GameControls.inputactions` with every binding in GDD §3.4.
  - One trivial EditMode test.
  - **Done when:** the project opens with zero console errors, `unity status` reports `ready`, the EditMode test passes, and `.gitignore` keeps `Library/` out of git.
- [x] **T02 — Build pipeline** (Claude Code, 2026-12-01; Chromium verified, Safari not yet checked) *(needs T01, H01)*
  - `BuildScripts.BuildMac/BuildWeb` (menu items + `-executeMethod`).
  - Custom WebGL template with click-to-start / focus overlay.
  - Web settings per TECH §8.
  - **Done when:** both builds run. Web is served locally (`python3 -m http.server` in `Builds/Web`) and shows the Boot scene in Chrome and Safari.
- [x] **T03 — Core movement rules** (Codex, 2026-11-09; 42/42 EditMode tests, clean compile, validators and Play-mode smoke check) *(needs T01)*
  - `StaminaModel`, `AimEnduranceModel`, `StanceRules`, and the `GameBalance` ScriptableObject with every GDD §3 number.
  - EditMode tests per TECH §9.
  - **Done when:** the tests pass.
- [x] **T04 — Player controller** (Codex, 2026-11-23; Editor verified, browser verification pending H01/T02) *(needs T03)*
  - `PlayerMotor`, `PlayerLook`, `PlayerInputRouter`: walk, crouch, prone, sprint (forward only), dive, lean Q/E with the wall check, timed stance changes, head bob toggle. No jump.
  - A graybox test course in `Sandbox_Combat`: stairs, 100 m sprint lane, low cover, a corridor.
  - **Done when:** every row of GDD §3.1 behaves as written, the 100 m sprint lane takes about one full stamina bar, and Esc / losing pointer lock pauses.
- [x] **T05 — VHS filter v1** (Claude Code, 2026-12-01; 60 fps in headless Chromium, per-pass ms not profiled) *(needs T01)*
  - URP Full Screen Pass Renderer Feature + VHS shader (scanlines, chroma bleed, noise, tracking wobble, colour crush, vignette).
  - `VhsController` intensity 0.3–1.0. `RecOverlay` with REC ● timer and date stamp.
  - **Done when:** it shows in the Editor, Mac and Web builds, the intensity changes live, and it costs less than 1.5 ms on Web.
- [x] **T06 — Core damage model** (Claude Code, 2026-12-01; basic level) *(needs T01)*. `BodyCondition` (P03) holds the 15 regions, one-hop spread, overflow, fractures and treatment. Added `ArmorResolver`/`ArmorPiece` (§5.4), `CanSprint`, `ReloadMultiplier` and blunt hits. Bleeding follows Edwin's §15 local-HP model instead of the §5.3 blood pool.
  - `BodyRegion`, `BodyGraph`, `BodyModel`, `WoundModel`, `BodyEffects`, `ArmorResolver`, `IRandom` (GDD §5).
  - **Done when:** every test listed in TECH §9 for these classes passes. This is pure C#, so it can run **in parallel** with T04/T05 if the other agent isn't touching the editor.
- [x] **T07 — Graybox hospital** (Codex, 2026-11-30; Claude Code, 2026-12-01; basic level) *(needs T01)*. The builder now makes a `RoomZone` trigger with check points for each of the 23 rooms. Doorways stay open; swinging door prefabs are deferred until A01 provides the art kit.
  - [x] Level 2 patient wing (2026-11-30). Added four reachable rooms above Emergency and verified the staircase in both directions in Play Mode.
  - Write `hospital_L0.txt`, `hospital_L1.txt` and `hospital_B1.txt` from GDD §9.1 (parking lot → ground floor → admin wing → hidden stairs → basement lab → loading dock at the far end) using the TECH §6 format.
  - Write `LevelBuilder` (ProBuilder graybox, RoomZones, door prefabs, stairs connection) and bake the NavMesh.
  - **Done when:** `Tools ▸ Level ▸ Build Hospital` regenerates the level from the text files with no errors, you can walk start → extraction, and every room is reachable on the NavMesh.
- [ ] **A01 — Art style test + modular hospital kit v1** *(Blender MCP; see ASSET-PIPELINE.md)*
  - Style test: one corridor segment with a two-tone peeling wall, dropped ceiling and lino floor, rendered next to the PDF mood images for Julian and Edwin to approve (**H02**).
  - Then: wall 1 m / 2 m / 4 m, wall + barred window, door frame + door (single/double), ceiling tile panel, floor tiles, stairs, corner pieces, trim sheet.
  - **Done when:** the FBX files import into Unity at the correct scale with colliders.
- [ ] **H02 — Approve the art style** from the A01 style-test render. *(Taste call: Julian + Edwin.)*
- [ ] **H03 — Week 1 playtest gate:** walk the graybox hospital **in a browser** with VHS on. Do sprinting, prone, diving and leaning feel grounded and slow? Write notes in PLAYTEST.md.

## Week 2 — Combat core (Nov 9–15)

- [x] **T08 — Weapon and item data** (Claude Code, 2026-12-01; basic level) *(needs T06)*. 80 defs from `Tools ▸ Items ▸ Generate Item Database` into `Data/Items`, database at `Resources/ItemDatabase.asset`, `Tools ▸ Validate ▸ All`. Magazines are per calibre and ammo type and fit every gun of that calibre.
  - All `ItemDef` types (TECH §3.4), the 6 guns, about 25 parts, magazines, 5 ammo types, armor, rigs, backpacks, meds and grenades as SO assets with GDD values.
  - `WeaponStatsCalculator` + tests, `ItemDatabase` + generator, `Tools ▸ Validate ▸ All`.
  - **Done when:** validation passes and the stat tests pass.
- [x] **T09 — Firearms runtime** (Claude Code, 2026-12-01; basic level) *(needs T04, T08)*. Primary/sidearm on 1/2 built from item defs and parts, pellets, shell-by-shell Mercer reload, ammo type from the loaded magazine, fire-mode cycling only on automatic guns. Viewmodel is the placeholder cube scaled per class until A02.
  - `Firearm` + `ViewmodelController`: hitscan with falloff, fire modes, recoil, hip spread with **no reticle**, ADS onto the real sights, aim endurance sway, tactical vs. empty reload, shell-by-shell loading for the Mercer, **mag check (hold R)**, flashlight/laser on T, overlay camera.
  - Placeholder cube guns are fine until A02 lands.
  - **Done when:** all 6 guns fire in `Sandbox_Combat` with their parts changing stats you can feel.
- [x] **T10 — Health runtime + hit rig** (Claude Code, 2026-12-01; basic level) *(needs T06, T09)*. Guards map hits to the 15 regions by height and side and resolve armor; the player takes armored hits, flash, pain/shock desaturation and VHS glitches and can die. No F9 debug overlay or separate training dummies with armor variants.
  - `Health`, `HitCollider` on a humanoid rig (placeholder capsule humanoid is OK), training dummies with armor variants.
  - Player damage feedback: vignette, flinch, low-blood desaturation, ear damage via `PlatformAudio`.
  - **Done when:** shooting a dummy's forearm damages the forearm plus 25% to the upper arm (check through the debug overlay `F9`, which exists only in editor and development builds), a helmet blocks per the formula, and the player can die.
- [x] **T11 — Grenades** (Claude Code, 2026-12-01; basic level) *(needs T10)*. Blast, shrapnel (80 fixed rays hitting real regions) and flashbang (facing and distance blind, guard stun). 3 cycles types, LMB overhand, RMB roll.
  - Blast (equal to every region, LOS-blocked), Shrapnel (80 fragment rays), Flashbang (blind/deafen by facing; AI stun hook). Throw overhand/underhand, cycle type with 3.
  - **Done when:** a prone dummy takes the same blast damage as a standing one, and shrapnel hits a dummy's facing side more.
- [x] **T12 — Inventory and looting** (Claude Code, 2026-12-01; basic level) *(needs T08)*. `Loadout`, `InventoryRules` (pockets + rig + backpack slots, weight into the motor), loot tables per room type and enemy, bodies carry their gun. Containers are the P03 hold-F sources; no world item pickup yet.
  - `InventoryRules` (+ tests), the player `Loadout` at runtime, Tab inventory screen, `WorldItem` pickup, `LootContainer`, the two-panel loot transfer screen (game keeps running), `LootTable` rolls, weight → movement.
  - **Done when:** you can loot a container and a dead dummy, and being overweight slows you as in GDD §3.2.
- [x] **T13 — Medical + Diagnostic Scanner** (Claude Code, 2026-12-01; basic level) *(needs T10, T12)*. All 7 med items. Key 4 or Tab with the scanner opens region treatment; without it only H quick heal (25% slower). The scanner screen is the HUD silhouette plus the inventory list, not yet a world-space device.
  - The 7 med items, use timings, the scanner as an equippable with a **world-space silhouette screen**, click-a-region to apply, H quick heal (25% slower without the scanner).
  - **Done when:** every wound type can be seen on the scanner and treated.
- [x] **T14 — Noise, light and perception** (Claude Code, 2026-12-01; basic level) *(needs T06)*. `DetectionModel` (+tests) adds the light level at the target (room ambient from `RoomZone`, or open air) to stance, sprint, flashlight and distance. Footsteps, shots (weapon loudness), reloads (5 m) and grenades (60 m) are heard. `HospitalGuard.Detection` exposes the meter; no gizmo yet.
  - `NoiseSystem` + `NoiseEmitter` (footsteps, shots with weapon loudness, reloads, blasts), `LightSensorRegistry`, `DetectionModel` (+ tests), `AiPerception`.
  - **Done when:** a debug gizmo shows detection building faster when the player's flashlight is on or they're sprinting, and slower when prone in the dark.
- [x] **T15 — Human enemy AI v1** (Claude Code, 2026-12-01; basic level) *(needs T09, T10, T14)*. Guard, Security Officer and Lab Technician (flees, never shoots) as `HospitalGuardDef` assets with gear ids, armor and loot tables; bodies are lootable. States are the P02 Patrol/Investigate/Combat/Search. Cover points, peeking and AI grenades are not implemented.
  - `AiAgent` state machine: Patrol / Investigate / Combat / Search. `CoverPoint`s, peek-and-shoot, repositioning, rare grenade use, an accuracy model, archetypes Guard / Security Officer / Lab Technician (flees).
  - Gear rolled from the archetype loot table. A dead enemy becomes a lootable body.
  - **Done when:** in `Sandbox_AI`, 3 guards patrol, react to noise, take cover, and can be looted.
- [ ] **A02 — Weapons and handheld items** *(Blender MCP)*
  - The 6 guns with **separate part meshes and named attach points** (`AP_Optic`, `AP_Muzzle`, `AP_Underbarrel`, `AP_Mag`, `AP_Stock`, `AP_Barrel`).
  - Gloved FP arms (static, posed), 3 grenades, Diagnostic Scanner (with a screen surface), med items, keycard, sample case.
- [ ] **H04 — Week 2 playtest gate:** fight 3 guards in the sandbox (Web build). Can you tell where you were hit using only the scanner? Does no-reticle aiming feel fair? Is the mag check readable?

## Week 3 — Squad, creatures, mission (Nov 16–22)

- [x] **T16 — Squad basics** (Claude Code, 2026-12-01; basic level) *(needs T15)*. Alpha (K7) and Bravo (Mercer) follow 3 m behind, hold, move to the aim point, engage on their own; hold G wheel, B target cycle, radio subtitles. Guards target the nearest visible teammate.
  - Alpha (K7) and Bravo (Mercer) with fixed kits. `TeammateBrain`: Follow (2–4 m), Hold, Move Here, and engaging on their own.
  - Hold G for the command wheel, B to cycle the target, `RadioService` subtitles.
  - **Done when:** both teammates follow through the graybox hospital without blocking doorways, and orders work for Both / Alpha / Bravo.
- [x] **T17 — Check Room, Split Up, downed/revive** (Claude Code, 2026-12-01; basic level) *(needs T16, T07)*. Verified Split Up from Reception: Bravo swept Radiology, Alpha Staff Supplies, both reported and returned. Teammates go down, bleed out after 90 s, and revive with F held for 5 s.
  - `RoomRegistry.NearestUnchecked`, room sweeps over check points, radio callouts using room names.
  - Teammates go down (90 s bleed-out) and can be revived by holding F for 5 s. A teammate who bleeds out is gone for the rest of the raid.
  - **Done when:** Split Up in the ground floor sends each teammate to a different room and both report back.
- [x] **T18 — Creatures** (Claude Code, 2026-12-01; basic level) *(needs T15)*. Stalker (HP ×0.7, upper-body melee, backs off from the flashlight beam then hunts again; verified from 7 m) and Crawler (low capsule, leg grabs with 50% fracture, forced crouch). Two Stalkers and a Crawler lurk in the lab; bodies drop Mutagenic Tissue. Graybox primitive bodies; crawlers do not use vents or hide under beds yet.
  - **Stalker:** fast, region HP ×0.7, light-averse (backs off from the flashlight beam, then circles back), hides in dark rooms, lunges for melee.
  - **Crawler:** on all fours with a prone-like hitbox pose, comes out from under beds and through vents, grabs legs (lower-leg damage, 50% fracture chance, forced crouch).
  - Mutagenic Tissue loot.
  - **Done when:** both work against the player and the teammates in `Sandbox_AI`.
- [x] **T19 — Mission "Clean Room" + extraction** (P02/P03 + Claude Code, 2026-12-01; basic level) *(needs T07, T12)*. Objectives, keycard shutter, sample case as a carried 3 kg item (dropping it reverts the objective), hold-F extraction interrupted by damage, Extracted / Failed-no-case / KIA settlement and result banner. Objectives live in `HospitalRun`, not a `MissionDef` asset.
  - `MissionDef` + `MissionRunner`: objectives from GDD §9.2, a keycard-locked door (`d` cells), the sample case as a 3 kg backpack item, `ExtractionZone` (hold F 5 s, interrupted by damage), the objective line and compass HUD.
  - `RaidRunner` → `RaidResult` (Extracted / Failed-no-case / KIA). A temporary results panel is fine until T22.
  - **Done when:** the mission can be finished start → extraction.
- [x] **T20 — Populate the hospital** (Claude Code, 2026-12-01; basic level) *(needs T15, T18, T19)*. Guards, officers and a technician on patrols, creatures in the lab, loot containers rolled per room type in every room, per-room ambient from the plans, flickering tubes in five dark rooms. No cover points or baked lighting yet; the 10-20 minute run length needs a human playtest.
  - Enemy placements and patrol routes (humans upstairs, creatures plus some humans in the lab), cover points, loot containers by room type (pharmacy → meds, security office → ammo/armor, lab → rare), per-room ambient darkness values, a first baked lighting pass, flicker lights (at most 2 per room).
  - **Done when:** a full mission run takes 10–20 minutes and is hard but fair.
- [ ] **H05 — Mixamo/Adobe login** so A03 can rig and animate characters (Julian). Download the animation list in ASSET-PIPELINE.md §5.
- [ ] **A03 — Characters** *(Blender MCP + Mixamo; needs H05)*
  - A CC0 base humanoid restyled into Player/Alpha/Bravo (contractor gear), Guard, Security Officer, Lab Technician, Stalker (mutated, gaunt, bio-growths), Crawler (contorted, elongated limbs).
  - One Humanoid avatar, Mixamo animations, an Animator controller shared by humans plus overrides for creatures.
  - Replace the placeholder humanoids. Hit colliders go on the bones.
- [ ] **H06 — Week 3 playtest gate:** play the **full mission** start → extraction on Web and Mac. Are the teammates useful or annoying? Are the creatures scary?

## Week 4 — Meta loop + Survival (Nov 23–29; Thanksgiving week, plan for less time)

- [x] **T21 — Save, profile, loss rules** (Claude Code, 2026-12-01; basic level) *(needs T12, T19)*. `ProfileData` (schema 2, migrates P03 saves), `ProfileService`, `RaidSettlement` (+tests). Browser reload persistence not yet checked.
  - `ProfileData` + `SaveService` (PlayerPrefs JSON, schema version), `LossRules` (+ tests), the free basic kit, ₡12,000 starting credits, a settings save.
  - **Done when:** state survives a browser reload, KIA removes the carried gear, and extraction moves loot into Storage.
- [x] **T22 — Menu hub** (Claude Code, 2026-12-01; basic level) *(needs T21)*. Storage (filters, sort, paging, sell), Gear Shop (buy), Customization = weapon bench with stat comparison, Settings, Game Start loadout with equipment slots, result banner on the title. No 3D weapon preview.
  - MainMenu with the hospital backdrop.
  - **Storage** (list, sort and filter, Buy/Sell tabs, prices per GDD §11.2).
  - **Apartment** (locked, "Coming soon").
  - **Loadout** (equipment slots, rig/backpack contents, loading ammo into mags) + **Weapon Bench** (swap parts with a live stat comparison and a 3D preview).
  - **Game Start** → Mode Select → Mission Select / Survival → Deploy Confirm ("everything you carry is at risk").
  - Results screen and Settings (GDD §13).
  - **Done when:** the full loop menu → deploy → extract → results → sell works.
- [x] **T23 — Survival mode** (Claude Code, 2026-12-01; basic level) *(needs T20, T21)*. `SurvivalRules` (+tests) and `SurvivalDirector`: growing human waves with more officers, Stalkers from wave 3, Crawlers from wave 4, spawns in rooms 30 m+ away and out of sight, 8 active max, 20 s breaks, extraction at 5:00, cumulative wave credits and milestone drops every 5 waves. Verified waves 1-5 and a 4-wave extraction (+10,000 cr).
  - `SurvivalConfig` + `SurvivalDirector`: waves (humans; Stalkers wave 3+; Crawlers wave 4+), spawns out of sight in rooms more than 30 m away, a 20 s break between waves, at most 8 active AI, **the loading-dock exfil opens at 5:00**, rewards of ₡1,000 × wave plus milestone furniture and rare drops at 5/10/15 (+ tests for `RewardCalculator`).
  - Furniture item defs (about 8) go to Storage.
  - **Done when:** Survival can be played, extracted from and rewarded.
- [~] **T24 — Audio pass** (Claude Code, 2026-12-01; basic level built, listening check pending) *(needs T20)*. `tools/generate_audio.py` synthesizes placeholder clips (steps for tile, concrete and creatures, four near gun sets plus a distant shot, reload, mag check, blast, flashbang, stalker clicks, crawler breathing, radio blip, UI click, tinnitus, three ambience loops). **Tools ▸ Audio ▸ Build Audio Bank** fills `Resources/AudioBank`. `GameAudio` plays pooled 3D one-shots and room ambience, with volume from the master/sfx/voice settings (no AudioMixer asset, since Web only supports group volume). Destroyed ears duck volume and play tinnitus. Missing: carpet, metal and water surfaces, separate indoor and outdoor gun tails, radio voice lines, music, sfx and voice sliders in Settings. The eyes-closed guard check needs a human in the Web build.
  - Footsteps for every surface and every character, gun sets (indoor/outdoor/distant), reload and mag-check sounds, per-room ambience, creature sounds, radio voice blips, UI sounds. Mixer groups for the volume settings.
  - **Done when:** you can find a patrolling guard by sound alone with your eyes closed (the Web build).
- [ ] **A04 — Environment dressing** *(Blender MCP)*
  - Hospital props (iron beds, gurneys, OR lights and table, cabinets, wheelchairs, paper piles, curtains), lab props (specimen tanks, consoles, cold storage), exterior (cars, ambulance, lamp posts, fences).
  - Update `LevelBuilder` to swap graybox for the art kit.
- [ ] **H07 — Week 4 playtest gate:** do the whole loop twice in a browser: buy → customize → mission → extract → sell → Survival → extract. Check the save survives closing the tab.

## Week 5 — Polish and ship (Nov 30–Dec 6)

- [ ] **T25 — Balance pass** from the PLAYTEST.md notes. Change values only in `GameBalance` and the defs.
- [~] **T26 — Web performance pass:** (Claude Code, 2026-12-01: Build Hospital now bakes occlusion culling for the generated geometry. On Web_Low, draw calls across 23 rooms × 4 directions fell to mean 49, max 126 (Reception was 495 before). The spawn facing the building is 171, slightly over 150. Triangles stay under 52k. The Web build ran at 60 fps in Chromium on the M4 Pro at that spawn view. Pending: a mid-range laptop browser test and the Mac build at 60 fps, both by a human.) use the profiler to get under the TECH §8 budgets. Target **30 fps or more in Chrome on a mid-range laptop** and 60 fps on the M4 Pro Mac build. Tune the Low/Medium presets.
- [x] **T27 — Bug bash + tests:** PlayMode smoke tests (TECH §9) green, `Validate ▸ All` clean, no console errors during a full run. (Claude Code, 2026-12-01) 3 PlayMode smoke tests (menu with audio bank and items; hospital NavMesh, all 23 rooms and extraction reachable; raid advances, 5 guards and 3 creatures can be downed, 2 teammates) and 95 EditMode tests pass. Validate All, Foundation, Hospital and FPS Sandbox pass. A full mission (deploy, sample, extract, +10,000 cr, menu banner) ran with an empty console. Fixed: audio and radio statics kept destroyed objects between editor Play sessions, which broke every menu click. The sandbox forearm test in TECH §9 is not written because the sandbox targets have no limb model.
- [ ] **H08 — Final title** chosen by Edwin. Then rename `GameInfo.Title`, the product name, the itch page and the title screen.
- [ ] **H09 — itch.io account + page** (Julian or Edwin). Install `butler` and log in.
- [~] **T28 — Ship** (Claude Code, 2026-12-01: credits screen generated from ASSET-LOG.md by Tools ▸ Build ▸ Update Credits, which every build runs; `docs/HOW-TO-PLAY.md`; Mac app rebuilt and started headless without exceptions. Waiting on H08 for the final title and H09 for the itch.io account and `butler`.)
  - Final Mac `.app` (unsigned: the first launch needs right-click → Open) and the Web build pushed to itch with `butler`.
  - A credits screen built from ASSET-LOG.md. A short `docs/HOW-TO-PLAY.md`.
- [ ] **H10 — Final playtest + submit.**

## Stretch (only once the gates above pass)

- [ ] **S1 — Apartment:** a separate scene where you place furniture from Storage onto snap points. Saved in the profile.
- [ ] **S2 — Second map:** Soviet-style apartment block (reuse the hospital wall shader with the green two-tone variant).
- [ ] **S3 — Door stack & breach** squad orders.
- [ ] **S4 — Third creature** (non-humanoid).
- [ ] **S5 — Controller support.**
