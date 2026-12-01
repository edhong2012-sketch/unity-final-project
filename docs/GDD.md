# LOW SIGNAL — Game Design Document

> **Working title.** "LOW SIGNAL" is a placeholder; Edwin will pick the final title. Rename freely — nothing in code should depend on it (use `GameInfo.Title`).
>
> Source of truth for *what* the game is. For *how* it is built see [TECH.md](TECH.md); for *when*, see [ROADMAP.md](ROADMAP.md). Every decision here came from the design interview logged in [DECISIONS.md](DECISIONS.md). Numbers marked **(tune)** are starting values for playtesting, not sacred.

---

## 1. Pitch

A slow, grounded, single-player tactical FPS. You and two AI teammates clear a claustrophobic hospital that hides a biotech lab in its basement. There is no reticle, no hit markers and no health bar. You learn your condition by pulling out a scanner, you learn your ammo by checking the magazine, and you find enemies by sound. Everything is seen through a worn VHS tape.

**Setting:** semi-biopunk, modern day, a world like ours. Biotech companies quietly run human experiments in ordinary-looking buildings.

**Premise (placeholder):** You lead a three-person contractor team hired by an anonymous client. Halvorsen Biotechnica turned St. Aldric Regional Hospital into a front for human experimentation. Get in, recover the sample case from the hidden lab, and get out.

**Mood references:** the five images in `Edwin Unity Final Project.pdf`. These are the sepia old-town streets (future maps), a dark hospital corridor, an abandoned operating room, a decayed ward with barred windows, and a green-painted institutional corridor. The slice uses the hospital ones: peeling two-tone walls (dark lower band, pale upper band), dropped ceiling tiles, paper on the floor, hard light through barred windows, flickering fluorescents.

## 2. Scope of the final project (5 weeks)

**In scope (must ship):**
- One map: **St. Aldric Hospital**, a parking lot plus hospital floors plus a hidden basement lab plus the loading dock at the far end.
- **Mission mode**: one story mission on that map.
- **Survival mode** on the same map.
- Full movement, the combat model, limb damage, three grenade types, deep weapon customization (pistols, SMGs and shotguns only).
- 2 AI teammates with orders, human enemies, and 2 creature types.
- Menu hub: Storage (with Buy/Sell), Loadout, Game Start → Missions / Survival. Apartment is shown **locked**.
- Persistent money and stash, loot, and losing your gear when you die.
- VHS filter.
- Builds: **Mac** and **Web** (itch.io). Web is a required target, not best effort.

**Out of scope (stretch, in priority order):** customizable apartment (placing furniture), a second map (apartment block → school → old-town streets → radar station lab), more story missions, a third creature, controller support, more weapon classes.

**Never:** multiplayer, jumping, sliding, reticle, hit markers, visual sound indicators.

## 3. Player

### 3.1 Movement — grounded and slow

| Action | Input | Value (tune) |
|---|---|---|
| Walk | WASD | 2.0 m/s |
| Walk while ADS | | 1.3 m/s |
| Crouch walk | C (toggle) | 1.2 m/s, eye height 1.10 m |
| Prone crawl | Z (toggle) | 0.5 m/s, eye height 0.35 m |
| Sprint | Shift (hold) | 5.0 m/s, forward only (no sprinting backwards or sideways) |
| Dive | Z while sprinting | Lunges ~2.5 m forward over 0.6 s, lands prone, costs 20% stamina |
| Lean / peek | Q / E (hold) | 15° roll, 0.35 m sideways camera offset, works in every stance (prone: small roll only) |
| Stand eye height | | 1.65 m |

- **No jump, no slide, no vault.** Stairs and small steps use the controller's step offset (0.35 m).
- Stance changes take time (tune): stand↔crouch 0.25 s, crouch↔prone 0.8 s, stand→prone 1.0 s. You can't fire while going prone.
- Head bob is subtle and can be turned off in settings.

### 3.2 Stamina and aim endurance

- **Sprint stamina:** a full bar lasts **one 100 m sprint** (5 m/s × 20 s). It starts refilling 1.5 s after you stop sprinting, and goes from empty to full in 30 s.
- **Aim endurance:** while aiming down sights (ADS), the sight is **perfectly steady for 120 s** of continuous aiming. After that, sway ramps up over 5 s to "tired" levels. It refills at 2× speed while not aiming.
- **Weight:** carrying more than 20 kg scales sprint duration and move speed down linearly, to −30% at 40 kg (tune).
- Arm damage, low blood and the weapon's stock all add sway, even inside the 120 s window.

### 3.3 Aiming

- **No reticle anywhere.** Hip fire uses a spread cone, so you aim by feel. ADS uses the weapon's actual sights (iron sights, red dot or holo) rendered on the model.
- No hit markers and no hit sounds. You confirm a hit from the enemy's reaction (flinch animation, blood decal, scream).

### 3.4 Controls (keyboard and mouse; avoids browser-reserved keys like Ctrl and F-keys)

| Key | Action |
|---|---|
| Mouse | Look |
| LMB | Fire / throw grenade overhand |
| RMB (hold) | ADS / grenade: roll underhand |
| Shift | Sprint |
| C | Crouch toggle |
| Z | Prone toggle (while sprinting: dive) |
| Q / E | Lean left / right (hold) |
| R (tap) | Reload |
| R (hold 0.5 s) | Magazine check |
| X | Cycle fire mode (where the gun supports it) |
| T | Toggle the gun's tactical device (flashlight / laser) |
| 1 / 2 | Primary / sidearm |
| 3 | Grenade (press again to cycle type) |
| 4 | Diagnostic Scanner |
| H | Quick heal (uses the selected medical item on the most urgent problem) |
| F | Interact / loot / revive (hold) |
| Tab | Inventory |
| G (hold) | Squad command wheel |
| B | Cycle order target: Both → Alpha → Bravo |
| Esc | Pause. On Web, losing pointer lock also pauses. |

## 4. HUD — hardcore

Visible:
- A thin **compass strip** (top centre, bearing only, no markers).
- A one-line **objective text** that fades after 5 s and comes back on objective change.
- **Interaction prompts** ("[F] Search body").
- **Radio subtitles** from teammates.
- The command wheel while G is held.
- A **"REC ● HH:MM:SS"** timestamp as part of the VHS overlay (§10).

Not visible: crosshair, hit markers, ammo counter, health bars, minimap, footstep or gunshot indicators, enemy markers.

Damage feedback is in-world only: a blood vignette, a camera flinch, muffled audio for ear damage, and desaturation at low blood.

## 5. Body and damage model

The same model applies to the **player, teammates, human enemies and creatures**. Creatures are humanoid, so they use the same regions.

### 5.1 Regions (15) and default max HP (tune)

| Region | HP | Destroyed (0 HP) effect |
|---|---|---|
| Face (whole head except ears) | 30 | **Death** |
| Ear L / Ear R | 10 each | That side is muffled; both destroyed means near-deaf plus tinnitus |
| Neck | 25 | **Death** |
| Upper Torso | 80 | **Death** |
| Lower Torso Front | 60 | Heavy bleed, no sprint |
| Lower Torso Back | 60 | Heavy bleed, no sprint |
| Upper Arm L / R | 45 each | Sway ×2 (that arm), reload time ×1.4 |
| Forearm L / R | 35 each | Sway ×2 (that arm), reload time ×1.4 |
| Upper Leg L / R | 55 each | No sprint, no dive, move speed ×0.6 (limp) |
| Lower Leg L / R | 45 each | No sprint, no dive, move speed ×0.6 (limp) |

Hands count as the forearm and feet as the lower leg. For armor purposes the head has two collider zones that both map to the **Face** region: `HeadTop` (a helmet protects it) and `HeadFront` (only a visor would protect it; there is no visor in the slice).

### 5.2 Damage spread to connected limbs

When a region takes damage `d` (after armor), **each directly connected region also takes `0.25 × d`**. This is one hop only: spread damage does not spread again. Connections:

```
Face — Ear L, Ear R, Neck
Neck — Face, Upper Torso
Upper Torso — Neck, Lower Torso Front, Lower Torso Back, Upper Arm L, Upper Arm R
Lower Torso Front — Upper Torso, Lower Torso Back, Upper Leg L, Upper Leg R
Lower Torso Back — Upper Torso, Lower Torso Front, Upper Leg L, Upper Leg R
Upper Arm X — Upper Torso, Forearm X
Forearm X — Upper Arm X
Upper Leg X — Lower Torso Front, Lower Torso Back, Lower Leg X
Lower Leg X — Upper Leg X
```

**Damage to a region already at 0** is passed on at 0.5× to its torso-side neighbour: forearm → upper arm → upper torso, lower leg → upper leg → lower torso front, ear → face (tune).

### 5.3 Wounds

- **Blood:** a body-wide pool of 100. Light bleed drains 0.5/s and heavy bleed drains 2/s. Each bleed source adds its own drain. At 0 blood you die. Below 50 blood your vision desaturates, sway goes up, and max stamina is −30%.
- **Light bleed:** 35% chance on any hit of 10 damage or more.
- **Heavy bleed:** 30% chance on a torso or neck hit of 25 damage or more, and guaranteed when a lower-torso region is destroyed.
- **Fracture:** an arm or leg hit of 30 damage or more, or a destroyed arm/leg region. A fractured arm gives sway ×1.5. A fractured leg gives no sprint and no dive.
- Hollow-point ammo multiplies bleed chance (§6.3). AP ammo reduces it.

### 5.4 Armor

- **Helmet** protects `HeadTop` and the ears. A **vest** protects Upper Torso, Lower Torso Front and Lower Torso Back (lower torso only with a "full" vest).
- Armor has **Class 1–4** and **Durability**.
- On a hit to a covered collider, penetration chance is `clamp01((ammoPen − class×10 + 10) / 20) × (durability / maxDurability)^0.5`.
  - **Penetrated:** damage × (1 − 0.08 × class). Durability drops by damage × 0.5.
  - **Blocked:** 25% of the damage arrives as blunt damage (no bleed). Durability drops by damage × 1.0.
- An armor item at 0 durability gives no protection but can still be repaired or sold for scrap.

### 5.5 Medical items

| Item | Use time | Effect |
|---|---|---|
| Bandage | 3 s | Stops one light bleed |
| Hemostatic Pack | 5 s | Stops one heavy bleed |
| Splint | 5 s | Fixes one fracture |
| Field Medkit | 2 s per region, 300 HP pool | Heals regions at 10 HP/s and stops light bleeds |
| Surgical Kit (3 uses) | 8 s | Restores a **destroyed** region to 1/3 max HP. That region's max HP drops by 30% for the rest of the raid. |
| Painkillers | 2 s | Hides limb penalties (sway, limp, no sprint) for 90 s. Does not heal. |
| Hemo-Stim *(biopunk)* | 2 s | +40 blood, plus 0.5 blood/s for 30 s |

You can't fire while using medical items, but you can walk at crouch speed.

### 5.6 Diagnostic Scanner

- A handheld device you equip with key 4, like a weapon. You can't shoot while it's out.
- Its in-world screen shows a **body silhouette** with each region tinted green → yellow → red → black (destroyed), plus bleed and fracture icons and a blood % readout.
- **While the scanner is out, you apply a medical item by clicking a region on its screen.** The mouse cursor unlocks onto the device screen.
- **Without the scanner**, H (quick heal) applies the selected item to the most urgent valid target, 25% slower.
- It's part of the **free basic kit**, can be lost on death like any gear, and is cheap to rebuy.

## 6. Weapons

### 6.1 Roster (original names — no real manufacturers)

| Gun | Class | Calibre | Action | Mag (std) | Base dmg | Notes (tune) |
|---|---|---|---|---|---|---|
| **Varn P9** | Pistol | 9 mm | Semi | 15 | 28 | Light and accurate |
| **Corvus .45** | Pistol | .45 | Semi | 8 | 38 | Heavier recoil |
| **Halden K7** | SMG | 9 mm | Semi / Auto 800 rpm | 30 | 24 | Fast, low recoil |
| **Ossian R45** | SMG | .45 | Semi / Auto 600 rpm | 25 | 32 | Harder hitting, more recoil |
| **Mercer 12P** | Shotgun | 12 ga | Pump | 6 (tube) | Buck 9×12 / slug 70 | Loaded shell by shell |
| **Brask A12** | Shotgun | 12 ga | Semi | 8 (box) | Buck 9×12 / slug 70 | Mag-fed |

Loadout: **1 primary** (any class) plus **1 sidearm** (pistol). A pistol can also be the primary.

### 6.2 Parts — deep customization (6 slots)

Each gun has slots, and each slot accepts parts compatible with that gun. Parts change stats additively or multiplicatively, defined in data.

| Slot | Options (examples) | Affects |
|---|---|---|
| Barrel | Short / Standard / Long | Handling, ADS time, spread, effective range, loudness |
| Stock | None / Folding / Full | ADS sway, recoil, ADS time, weight |
| Magazine | Standard / Extended / Drum (shotgun: tube extension) | Capacity, reload time, weight, ADS time |
| Optic | Iron / Red Dot / Holo | Sight picture, ADS time. With no reticle, the optic matters a lot. |
| Muzzle | None / Suppressor / Compensator | Loudness (how far AI hears it), recoil, muzzle flash |
| Underbarrel / Tactical | None / Vertical Grip / Angled Grip / Flashlight / Laser | Recoil / ADS time / **light** / hip-fire spread |

**Flashlight** is critical, since the hospital is dark. A lit flashlight also makes **you** much more visible to the AI (§8.1). Toggle with T.

**Stats every gun ends up with:** damage, penetration, fire rate, fire modes, mag capacity, reload time (tactical / empty), ADS time, hip spread, ADS spread, recoil (vertical / horizontal / recovery), sway multiplier, effective range and damage falloff, loudness radius, weight, and value.

### 6.3 Ammo

| Ammo | Pen | Damage × | Bleed chance × | Calibres |
|---|---|---|---|---|
| Standard (FMJ) | 15 | 1.00 | 1.0 | 9 mm, .45 |
| Armor-Piercing | 35 | 0.85 | 0.7 | 9 mm, .45 |
| Hollow-Point | 5 | 1.25 | 1.6 | 9 mm, .45 |
| Buckshot | 5 | 9 pellets × 12 | 1.2 | 12 ga |
| Slug | 25 | 1 × 70 | 1.0 | 12 ga |

Ammo is loaded **into magazines** at the loadout screen and while looting. Magazines are items, and the gun reloads whichever spare magazine is fullest. Tube shotguns load shells one at a time from loose ammo.

### 6.4 Ballistics

- **Hitscan** with damage falloff past the effective range (to keep Web builds fast).
- Thin materials can be penetrated at reduced damage (tune; stretch).
- Each shot raycasts against **hit colliders** (§5.1 zones), resolves armor, then applies damage to the body.

### 6.5 Magazine check (there's no ammo counter)

Hold R for 0.5 s. The weapon tilts and a short vague text appears for 1.5 s: **"Full" / "Most" / "About half" / "Almost empty" / "Empty"**. Spare mags and their *exact* counts are visible only in the inventory (Tab).

## 7. Grenades (three types)

| Type | Behavior |
|---|---|
| **Blast** | Radius 6 m. Damage falls off with distance and is applied to **every region equally, whatever your stance**. Walls block it via a line-of-sight check from the blast centre to the body centre. |
| **Shrapnel** | Fires about 80 fragment raycasts in all directions. Each ray that hits a **hit collider** damages that region. Exposure therefore depends on hitbox size and position: lying prone or facing away changes which regions get hit (e.g. facing the grenade → face and torso). Bodies and walls block fragments. |
| **Flashbang** | Blinds (white screen, then fade) and deafens (ears ring) based on whether you're facing it and how far away it is. AI hit by it is stunned for 3–5 s. |

Fuse 3.5 s (tune). LMB throws overhand, RMB rolls underhand. Grenades take inventory slots and weigh 0.5 kg each.

## 8. AI

### 8.1 Perception (shared by all AI)

- **Sight:** a view cone (110°, 35 m) with line of sight. Detection builds up over time, scaled by distance, **the target's stance** (prone is hardest to spot), movement, and **light level at the target**. A dark corridor hides you; a lit flashlight gives you away.
- **Hearing:** events have a loudness radius. Sprinting about 15 m, walking 6 m, crouch-walking 3 m, prone 1 m. Gunshots use the weapon's loudness (a suppressor cuts it by about 70%). Reloads 5 m, grenade blasts 60 m. Reverb isn't simulated for AI.

### 8.2 Human enemies (Halvorsen security)

- States: **Idle/Patrol → Suspicious (investigate the noise or glimpse) → Combat → Search → back to Patrol.**
- In combat they hold cover near their position (cover points are placed by hand in the level), peek and fire, reposition when flanked, and occasionally throw a grenade if the target is behind cover.
- Accuracy depends on distance, the target's stance and movement, visibility, and their own limb damage.
- **Gear comes from loot tables** (gun, ammo, armor, meds, grenades). What they carry is what you can loot.
- Variants: **Guard** (pistol / SMG, light vest), **Security Officer** (SMG or shotgun, vest and helmet), **Lab Technician** (unarmed or pistol, flees, carries lab loot).

### 8.3 Creatures (humanoid mutants from the lab) — basement and Survival wave 3+

- **Stalker:** fast and fragile (region HP ×0.7). **Light-averse:** it hides in dark rooms, ambushes, and lunges for melee (damage to the upper torso and arms, high bleed chance). It backs off for a moment when hit by a flashlight beam, then circles back.
- **Crawler:** moves on all fours with a **low profile** (its hitbox pose is like a prone human, so it's hard to hit). It comes out from under beds and through vents, **grabs legs** (damage to the lower legs, 50% fracture chance), and tries to drag you to the ground (forcing crouch for 1 s).
- Creature loot: **Mutagenic Tissue** (valuable to sell) and sometimes a Hemo-Stim.

### 8.4 Teammates — Alpha and Bravo

- **Fixed kits:** Alpha carries the Halden K7 (SMG) and Bravo the Mercer 12P (shotgun). Both have a vest and helmet. They don't use your stash.
- **Orders** (hold G for the wheel; B cycles the target Both / Alpha / Bravo):

| Order | Behavior |
|---|---|
| **Follow** | Stay 2–4 m behind you in a loose formation, and stop when you stop. |
| **Hold** | Stay at the current spot and engage enemies from there. |
| **Move Here** | Go to the point you're aiming at, then hold. |
| **Check Room** | Aim at a door or room. The selected teammate goes in, sweeps the room's check points, and reports. |
| **Split Up** | Each teammate takes the nearest **unchecked room** within 25 m, clears it, reports, then comes back to Follow. |

- **Radio subtitles:** "Bravo: Pharmacy clear." / "Alpha: Contact, Radiology!" / "Bravo: I'm hit!" / "Alpha: Moving."
- Rooms are **named zones** in the level (§9.3) and remember whether they've been checked.
- They engage on their own, using the same perception and combat rules as enemies.
- **Downed, not dead:** when a vital region hits 0 they go down and bleed out after 90 s. Hold F for 5 s to revive them (they come back with low HP). A teammate who bleeds out is gone for the rest of the raid but **returns next mission**.

## 9. Map — St. Aldric Regional Hospital

### 9.1 Layout (start → far end)

1. **Parking lot (start).** Night, sodium lights, abandoned cars, an ambulance bay. Light patrols. There are several ways in: main entrance, ER bay, and a side service door.
2. **Ground floor.** Lobby and reception, ER, a ward corridor (barred windows, iron beds), pharmacy, radiology.
3. **Admin wing.** Offices and the security office. The **lab keycard** is in the director's office. Humans are concentrated here.
4. **Hidden access.** A maintenance stairwell or freight elevator behind a locked door that needs the keycard.
5. **Basement lab (biopunk).** Clean-room look that contrasts with the decayed hospital above: specimen tanks, an operating theatre, a cold storage room. Creatures, plus a few guards and technicians. The **sample case** (mission item) is in cold storage.
6. **Loading dock / service tunnel (far end).** The **extraction point** for both modes.

**Level 2 (optional).** A stair at the back of Emergency leads to the Patient Ward, Isolation Ward, Rehabilitation and Staff Supplies. The Clean Room objectives follow the ground-floor and basement route.

Size target: about 120 m × 80 m footprint across 3 levels, including the smaller Level 2 wing. Corridors 2.4–3 m wide, ceilings 3 m. It should feel tight.

### 9.2 Mission: "Clean Room" (story mission 1)

Objectives in order:
1. **Enter St. Aldric.**
2. **Find the lab access keycard** (admin wing).
3. **Find the hidden lab.**
4. **Recover the sample case.** It takes a backpack slot, weighs 3 kg, and the whole team must survive carrying it.
5. **Extract at the loading dock.**

Extracting without the case counts as **mission failed**: you keep what you carry, but get no mission reward. Dying means **KIA** (§11.3).

### 9.3 Rooms

Every named room has a `RoomZone`: a trigger volume, a display name ("Pharmacy"), entry doors, a few check points, cover points, and a lit/dark flag. Rooms drive teammate orders, radio callouts and Survival spawn selection.

## 10. Presentation

### 10.1 VHS filter (always on)

A full-screen post effect: scanlines, horizontal chroma bleed / colour offset, tape noise, occasional tracking wobble bands, slight vignette, reduced colour depth, soft blur.

- **REC ● HH:MM:SS** overlay in the top-left (elapsed mission time) and a date stamp in the bottom-right (the real current date, e.g. `NOV 02 2026`). The setting is modern day: the tape look is a style choice, not a period setting.
- **Intensity slider** in settings, from 30% to 100% (default 80%).
- Glitches briefly get stronger when you take damage or a flashbang goes off.

### 10.2 Lighting

Mostly dark interiors: flickering fluorescent tubes, emergency lights, moonlight through barred windows. Your flashlight and the enemies' flashlights are the main dynamic lights. The lab uses cold white and teal light.

### 10.3 Audio

Audio matters most in this game: it's how you find enemies.
- Footsteps per surface (tile, carpet, metal, concrete, water/debris), for every character.
- Gunshots with indoor tails and distant versions.
- Ambience per area (hum, drips, wind through broken windows, lab machinery).
- Creature sounds (stalker clicks, crawler wet breathing).
- Radio chatter.
- **On Web, audio filters, reverb and mixer effects don't exist** (see TECH §8). Indoor and outdoor gunshot variants are separate clips, and ear damage is simulated with volume and pan.

## 11. Meta game

### 11.1 Menu (matches the PDF)

```
MAIN MENU
├─ Storage        (stash list + Buy / Sell tabs)
├─ Apartment      (LOCKED — "Coming soon")
├─ Loadout        (equip primary, sidearm, armor, rig, backpack, meds, grenades, scanner; gun customization bench)
└─ Game Start ──► MODE SELECT
                   ├─ Missions ──► mission list (Clean Room) ──► Deploy confirm ──► Hospital
                   └─ Survival ──► St. Aldric ──► Deploy confirm ──► Hospital
Settings and Quit are small buttons in the corner.
```

### 11.2 Currency and market

- Currency: **credits (₡)**. Start with **₡12,000** plus the free basic kit.
- **Buy/Sell** tabs live in Storage. Sell price is 50% of buy price. Furniture and creature tissue sell at listed values.
- Price guide (tune): pistols ₡1.5–2.5k, SMGs ₡5–8k, shotguns ₡4–7k, parts ₡300–2.5k, vests ₡3–12k, helmets ₡2–6k, rigs and backpacks ₡1–4k, meds ₡100–1.5k, grenades ₡400–800, Scanner ₡250.
- **No per-mission budget cap**: bring whatever you own.

### 11.3 Stash, loss and the free kit

- What you **deploy with is at risk**. On **KIA** you lose everything you carried in and everything you picked up.
- On **extract** you keep everything in your rig and backpack (including loot) and it goes to Storage.
- **Free basic kit** (always available, unlimited, worth ₡0 when sold): Varn P9, 3 × 15 standard 9 mm in magazines, 2 bandages, 1 Diagnostic Scanner. You can never be stuck with nothing.

### 11.4 Inventory — slots and weight

- **Equipment slots:** primary, sidearm, helmet, vest, rig, backpack, scanner.
- **Rig:** 4 / 6 / 8 quick slots by tier (magazines, grenades, meds).
- **Backpack:** 0 / 8 / 14 / 20 slots by tier (loot, spare items, the sample case).
- Each item takes 1 slot. Ammo stacks and magazines don't.
- **Weight** affects movement (§3.2).
- **Looting:** hold F on a body or container to open a two-panel transfer screen (theirs ↔ yours). Move items by click or drag. The game keeps running while you loot.
- **Storage:** unlimited, with a sort and filter list.

### 11.5 Rewards

- **Mission "Clean Room" completed:** ₡10,000 the first time, ₡4,000 on replays. You also keep all loot.
- **Survival:** see §12.

## 12. Survival mode

- Same map. You start in the parking lot with Alpha and Bravo.
- Enemies come in **waves**: human squads at first, with **Stalkers from wave 3 and Crawlers from wave 4**. They spawn at points out of the player's line of sight, in rooms at least 30 m away.
- A wave ends when all its enemies are dead, then there's a 20 s break. Each wave adds more enemies and better gear, so their loot gets better too.
- The **extraction point at the loading dock (far end of the map) opens at 5:00** of elapsed time. After that you can extract at any moment by walking there and holding F for 5 s, which interrupts if you take damage.
- **Rewards on extract:**
  - Money: ₡1,000 × wave number for each wave cleared (wave 1 ₡1k, wave 2 ₡2k…).
  - **Milestone drops** at waves 5, 10 and 15: furniture items (for the future apartment; they go to Storage) and rare items (drum mags, AP ammo, surgical kits).
  - All loot carried out.
- **KIA in Survival:** standard loss rules. No rewards.

## 13. Settings

Mouse sensitivity, invert Y, FOV (60–90, default 75), VHS intensity, head bob on/off, master / SFX / music / voice volume, graphics quality (Low / Medium / High; Web defaults to Low or Medium).

## 14. Content list for the slice (checklist for production)

- **Characters (humanoid, one shared rig):** player body (hidden in first person, still casts shadows), Alpha, Bravo, Guard, Security Officer, Lab Technician, Stalker, Crawler.
- **Weapons:** 6 guns, ~25 parts, 5 ammo types, 3 grenades.
- **Gear:** 3 helmets, 4 vests, 3 rigs, 3 backpacks, Diagnostic Scanner, 7 medical items, keycard, sample case.
- **Loot and valuables:** about 10 sellables (electronics, drugs, documents, Mutagenic Tissue…).
- **Furniture (stored items for now):** about 8.
- **Environment kit:** modular hospital (walls, two-tone trims, doors, windows with bars, ceiling tiles, stairs, elevator), hospital props (beds, gurneys, OR set, cabinets, wheelchairs, papers), lab props (tanks, consoles, cold storage), exterior (cars, lamps, ambulance, fences).

## 15. Operations and injury update

Edwin's 2026-11-30 request updates the menu flow in §11.1 and the gameplay feedback in §§4–5.

- The title opens Storage, Gear Shop, and Operations. Customization and Online are unavailable placeholders. The two large local-mode cards lead to a map list. Confirm leads to a Game Start loadout. Begin deploys the selected kit.
- Display separate leg sprint stamina and arm aim endurance bars. Display regional condition as a compact upper-right silhouette and show active debuffs alongside it.
- Direct hits start a local bleed and 20 seconds of pain. Bleeding drains HP from the wounded region until bandaged. Pain reduces saturation and blocks sprinting, and remains active while a limb is fractured.
- Gas drains 1 HP per second from the torso down to 5 HP. The lung-damage effect persists for ten seconds after leaving the gas. Grenade shock temporarily desaturates and blurs the view for 30 seconds.
- Medkits restore region HP, surgical kits repair fractures and destroyed limbs, and bandages stop local bleeding. The inventory can target a specific region for treatment. Hold Interact to open a downed enemy or supply container for transfer.
