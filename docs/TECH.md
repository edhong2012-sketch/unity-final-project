# Technical Architecture

How the game in [GDD.md](GDD.md) is built. If this doc and the code disagree, fix one of them in the same change.

> **Implementation status (2026-11-09):** §§1–10 describe the target architecture. The existing prototype is in `My project/` on Unity 6000.6.7f1; §11 records what is implemented. T01 foundation assets and packages are complete in the existing project; standalone builds are pending.

## 1. Stack

| Thing | Choice | Why |
|---|---|---|
| Engine | **Unity 6 LTS `6000.0.81f1`** (installed) | LTS is stable for a 5-week deadline |
| Render pipeline | **URP**, Forward path (not Forward+) | Runs on WebGL2. Full-screen pass for the VHS effect |
| Input | **Input System** package (`com.unity.inputsystem`), one `.inputactions` asset | Rebindable, and a controller can be added later |
| Navigation | **AI Navigation** (`com.unity.ai.navigation`), NavMeshSurface baked per scene | Standard and works on Web |
| Level blockout | **ProBuilder** + the ASCII layout builder (§6) | Agents can generate levels from text |
| UI | **uGUI + TextMeshPro** | Agents know it well. World-space canvas for the scanner screen |
| Serialization | **Newtonsoft JSON** (`com.unity.nuget.newtonsoft-json`) | Dictionaries and polymorphism for the save file. AOT-safe on IL2CPP/Web |
| Tests | **Unity Test Framework** (EditMode + PlayMode) | Core logic is tested without the editor UI |
| Editor control for agents | **Unity CLI** (`~/.unity/bin/unity`) + **`com.unity.pipeline`** package | Agents can enter Play mode, run C#, read the console and take screenshots |
| Targets | **macOS (Apple Silicon)** and **Web (WebGL2)** | Web is required. Every milestone build must run in a browser |

Web needs the **Web Build Support** module. It is installed for the current editor, 6000.6.7f1, but not for the planned `6000.0.81f1`: see [SETUP.md](SETUP.md).

## 2. Project layout

The **planned** Unity layout places `Assets/`, `Packages/` and `ProjectSettings/` at the repo root. The **current** project instead lives in `My project/`; apply the asset layout below relative to that directory. Moving it is pending human direction.

```
/                         planned Unity project root (currently My project/)
├─ Assets/
│  └─ _Project/
│     ├─ Art/            Models/ Materials/ Textures/ Animations/ VFX/ (FBX exported from Blender, see ASSET-PIPELINE.md)
│     ├─ Audio/          SFX/ Ambience/ Music/ Voice/
│     ├─ Data/           ScriptableObject assets (Items/, Weapons/, Parts/, Ammo/, Armor/, Medical/, Grenades/,
│     │                  LootTables/, Archetypes/, Missions/, Survival/, Balance/, Levels/ (ASCII layouts))
│     ├─ Input/          GameControls.inputactions
│     ├─ Prefabs/        Characters/ Weapons/ Items/ Environment/ UI/ Systems/
│     ├─ Rendering/      URP assets per quality level, VHS shader + material
│     ├─ Scenes/         Boot, MainMenu, Hospital, Sandbox_Combat, Sandbox_AI
│     ├─ Scripts/
│     │  ├─ Core/        (asmdef Game.Core)    pure C# rules, no MonoBehaviours (see §3)
│     │  ├─ Runtime/     (asmdef Game.Runtime) MonoBehaviours, by feature folder
│     │  └─ Editor/      (asmdef Game.Editor)  builders, validators, build scripts
│     └─ Tests/
│        ├─ EditMode/    (asmdef Game.Tests.EditMode)
│        └─ PlayMode/    (asmdef Game.Tests.PlayMode)
├─ ArtSource/            .blend files and source textures (Git LFS, outside Assets so Unity ignores them)
├─ Builds/               gitignored build output (Mac/, Web/)
└─ docs/
```

Rule: **everything we make goes under `Assets/_Project/`**. Third-party imports keep their own folder under `Assets/ThirdParty/<Name>/` and are recorded in `docs/ASSET-LOG.md`.

## 3. Code architecture

### 3.1 Two layers

**`Game.Core`** holds the game rules as plain C# classes. It can reference `UnityEngine` for math types (`Vector3`, `Mathf`) but has **no MonoBehaviours and no scene access**. All of it is EditMode-testable. If a rule has a number in the GDD, it lives here.

**`Game.Runtime`** holds MonoBehaviours that connect Core to Unity: physics, animation, audio, UI and input. Runtime components hold a Core object and forward events to it.

`Game.Runtime` depends on `Game.Core`. Core never depends on Runtime.

### 3.2 Core modules (namespace `LowSignal.Core.*`)

| Module | Key types | Covered by GDD |
|---|---|---|
| `Body` | `BodyRegion` (enum of 15), `BodyGraph` (adjacency + overflow targets), `BodyModel` (HP per region, `ApplyDamage(DamageInfo)` → `DamageReport`), `WoundModel` (bleeds, fractures, blood pool, `Tick(dt)`), `BodyEffects` (computes sway/speed/sprint flags from the current state) | §5 |
| `Armor` | `ArmorZone`, `ArmorResolver.Resolve(hit, armorState, ammo, rng)` | §5.4 |
| `Weapons` | `WeaponStats`, `WeaponStatsCalculator.Compose(weaponDef, parts)` → final stats, `FireModel` (fire rate, modes, mag state) | §6 |
| `Ballistics` | `DamageFalloff`, `ShrapnelPattern` (fixed fragment directions) | §6.4, §7 |
| `Movement` | `StaminaModel`, `AimEnduranceModel`, `StanceRules` (speeds, transition times, what's allowed) | §3 |
| `Inventory` | `ItemInstance`, `Container`, `Loadout`, `InventoryRules` (slots, weight, what fits where) | §11.4 |
| `Economy` | `Wallet`, `MarketPricing`, `RewardCalculator` (mission, survival waves, milestones) | §11.2, §11.5, §12 |
| `Raid` | `RaidConfig` (mode, mission id, loadout snapshot), `RaidResult` (status, items in/out, credits), `LossRules.Apply(profile, result)` | §11.3 |
| `Save` | `ProfileData` (credits, stash, loadout, mission flags, settings, stats), `ProfileMigrator` (schema version) | — |
| `Perception` | `DetectionModel` (pure math: distance, stance, light, movement → detection rate) | §8.1 |
| `Util` | `IRandom` (seedable RNG for tests), `Ids` | — |

**Randomness always goes through `IRandom`.** Tests pass a seeded RNG, and runtime uses `UnityRandom`.

### 3.3 Runtime feature folders (namespace `LowSignal.*`)

- `App/`: `GameBootstrap` (Boot scene, creates services), `Services` (static locator: `Save`, `Audio`, `SceneFlow`, `Items`, `Settings`), `SceneFlow` (loads scenes and passes `RaidConfig`).
- `Player/`: `PlayerMotor` (CharacterController; stance, sprint, dive, lean), `PlayerLook`, `PlayerInputRouter`, `ViewmodelController` (procedural sway, recoil, ADS, reload, mag check), `PlayerBodyRig` (third-person body hidden from the FP camera, carrying the hit colliders).
- `Combat/`: `Health` (wraps `BodyModel` + `WoundModel`, raises `OnDamaged` / `OnDowned` / `OnDied`), `HitCollider` (`region`, `armorZone`, owner `Health`), `Firearm` (fires, hitscans, applies recoil), `GrenadeBlast` / `GrenadeShrapnel` / `GrenadeFlash`, `NoiseEmitter` → `NoiseSystem`.
- `AI/`: `AiAgent` (NavMeshAgent + state machine host), `AiPerception` (sight/hearing using `DetectionModel`), `AiStates/*` (Patrol, Investigate, Combat, Search, Flee, Downed), `CoverPoint`, `EnemyBrain`, `StalkerBrain`, `CrawlerBrain`, `TeammateBrain`, `SquadController` (orders, target selection), `RoomZone` + `RoomRegistry`, `RadioService` (subtitle queue).
- `Lighting/`: `LightSensorRegistry` (registers flashlights; the **light level at a point = the room's ambient darkness value + nearby flashlight cones that see the point**, which is cheap and good enough for AI).
- `Items/`: `ItemDatabase` (all defs by id), `WorldItem`, `LootContainer`, `LootSpawner` (rolls `LootTable`s).
- `Raid/`: `RaidRunner` (mode setup, end conditions), `MissionRunner` (objectives from `MissionDef`), `SurvivalDirector` (waves, spawn selection, timer), `ExtractionZone` (unlock time, hold F 5 s, interrupted by damage), `ResultsScreen` handoff.
- `UI/`: `Menu/*` (Main, Storage+Market, Loadout+WeaponBench, ModeSelect, MissionSelect, DeployConfirm, Settings, Results), `Raid/*` (Compass, ObjectiveLine, InteractPrompt, Subtitles, CommandWheel, InventoryScreen, LootScreen, PauseMenu, MagCheckText, ScannerScreen).
- `Rendering/`: `VhsController` (intensity setting, damage/flash glitch pulses), `RecOverlay`.
- `Audio/`: `GameAudio` (static: pooled 3D one-shots, ambience and tinnitus loops, volumes from settings, picks the distant shot clip past `distantShotMeters`), `AudioBank` (Resources asset of named clip lists, built by Tools ▸ Audio ▸ Build Audio Bank), `Footsteps` (one step per stride, surface from `SoundRules.SurfaceAt`). Clip choice and volume rules are in `Core/SoundRules.cs`. Placeholder clips come from `tools/generate_audio.py` (standard library Python, fixed seeds).

### 3.4 Data: ScriptableObjects with stable string ids

Every definition asset has an `id` string such as `wpn.varn_p9`, `part.smg.suppressor`, `ammo.9mm.ap` or `med.bandage`. **Saves store ids, never asset references.** The `ItemDatabase` asset lists every def, and an editor validator (§7) fails the build if ids are duplicated or missing.

```
ItemDef (abstract): id, displayName, description, icon, weightKg, baseValue, category, worldPrefab
├─ WeaponDef      class, calibre, actions/fireModes, baseStats, slots[] {slotType, compatibleParts[], defaultPart}, viewmodelPrefab
├─ PartDef        slotType, statModifiers[] {stat, op(add|mul), value}, visualPrefab
├─ MagazineDef    calibre, capacity, reloadTimeMul, fitsWeapons[]   (the "Magazine" slot = which mag is inserted)
├─ AmmoDef        calibre, penetration, damageMul, bleedMul, pellets, pelletDamage
├─ ArmorDef       coverage[] (ArmorZone), class, maxDurability
├─ ContainerDef   kind(rig|backpack), slots
├─ MedicalDef     useTime, effect enum + params, uses
├─ GrenadeDef     type(blast|shrapnel|flash), fuse, radius, damage, fragments
├─ ScannerDef / KeyItemDef / MissionItemDef / ValuableDef / FurnitureDef
Other SOs:
  BodyProfile      region HP table + multipliers (Human, Stalker ×0.7, Crawler)
  EnemyArchetype   brain type, BodyProfile, loadout LootTable, perception params, accuracy curve
  LootTable        weighted entries {itemId, min, max, chance}, nested tables allowed
  MissionDef       id, title, objectives[] {type: EnterZone|PickUp|UseKeycard|Extract, target id, text}, rewards
  SurvivalConfig   waves (enemy mix per wave, scaling), spawn rules, exfilUnlockSeconds=300, milestone rewards
  GameBalance      ONE asset with every movement/stamina/aim/wound tunable → playtesters tune here
```

**`GameBalance` is the tuning dial.** Every GDD number marked (tune) is a field on `GameBalance` or on a def. Nothing is hard-coded.

### 3.5 Runtime item state

```csharp
class ItemInstance {           // serializable, lives in Core.Inventory
  string uid;                   // GUID
  string defId;
  int stack;                    // ammo stacks
  float durability;             // armor
  string loadedAmmoId; int rounds;          // magazines (one ammo type per mag)
  Dictionary<string,ItemInstance> parts;    // weapons: slotType → part instance
  ItemInstance insertedMag;                 // weapons
  int usesLeft;                             // surgical kit etc.
}
```

### 3.6 Events

Use plain C# `event`s on components (`Health.OnDamaged`) plus a small static `GameEvents` for cross-cutting raid events (`ObjectiveChanged`, `RoomChecked`, `WaveStarted`, `ExtractionOpened`, `PlayerDied`). Don't use a reflection-based event bus.

## 4. Scenes and flow

| Scene | Contents |
|---|---|
| `Boot` | `GameBootstrap`, which loads the profile, applies settings, shows a **click-to-start** screen (browsers need a user gesture for audio and pointer lock), then goes to MainMenu |
| `MainMenu` | Menu UI and a VHS-filtered backdrop (a slow camera pan over a dark hospital corridor) |
| `Hospital` | The map: graybox / art kit, `RoomZone`s, NavMeshSurface, spawn points (player, squad, enemies per mode), loot containers, `ExtractionZone`, `RaidRunner` |
| `Sandbox_Combat` | Dummies with every armor setup and a range. Used to test guns, the damage model and grenades |
| `Sandbox_AI` | A small room set for testing AI states and squad orders in isolation |

`SceneFlow.StartRaid(RaidConfig)` loads `Hospital`. `RaidRunner` reads the config and turns on the matching spawners and objectives: mission spawners and objectives for Mission mode, `SurvivalDirector` for Survival. At the end it builds a `RaidResult`, applies `LossRules`, saves, and loads `MainMenu` with the Results panel open.

## 5. Key implementation notes

- **First person:** the camera sits on `PlayerMotor`. The viewmodel (gloved arms + gun) is drawn by a **URP overlay camera** with its own FOV so it never clips into walls. Viewmodel motion is **procedural** (sway, bob, recoil kick, ADS lerp to a sight anchor, reload dip, mag-check tilt), so first-person animation clips aren't needed.
- **Player hitboxes:** the player has a full humanoid body on a layer the FP camera doesn't render (it still casts shadows). Its bones carry `HitCollider`s so enemies hit real regions.
- **Prone:** a CharacterController can only be an upright capsule. For prone, shrink it to height 0.6 m and add a forward ground check so you can't crawl into walls. Hit colliders follow the prone animation pose.
- **Lean:** rotate and offset a `LeanPivot` between the body and the camera. Check with a spherecast so leaning can't push the camera through walls.
- **Hitscan:** `Physics.Raycast` against the `HitCollider` and `Environment` layers. Hit colliders are kinematic, on the `HitCollider` layer, and collide with nothing physically.
- **Shrapnel:** `ShrapnelPattern` gives about 80 fixed, evenly spread directions (Fibonacci sphere) with a random rotation per explosion. Each one is a raycast, so bodies and walls naturally shield.
- **AI light check:** `LightSensorRegistry.LightAt(point)` = `room.ambient` (0 = pitch dark … 1 = lit) + for each registered flashlight: whether the point is inside the cone, within range and in line of sight → add intensity. A player with their own flashlight on gets a large flat bonus.
- **Teammate "Split Up":** `RoomRegistry.NearestUnchecked(from, radius, excluding)` gives each teammate a room. `TeammateBrain` walks to the room's door, sweeps its `checkPoints`, marks it checked, and sends a `RadioService` line.
- **Pause on Web:** losing pointer lock (Esc in the browser) → `PauseMenu`. Clicking the game view re-locks.

## 6. ASCII level layouts (agent-friendly level building)

The hospital floor plans live as text in `Assets/_Project/Data/Levels/hospital_L0.txt` (ground floor + parking lot), `hospital_L1.txt` (Level 2 patient wing), and `hospital_B1.txt` (basement lab). A menu item **Tools ▸ Level ▸ Build Hospital** (`LevelBuilder`) reads them and rebuilds the `Hospital/Generated` root in the scene, using ProBuilder graybox now and the art kit later (same layout, swapped prefabs). **Never hand-edit objects under `Generated`.** Change the text file and rebuild instead. Hand-placed things (props, lights, cover points, spawns) go under `Hospital/Authored`.

Format (1 character = 1 m cell):

```
# legend (header lines start with '!')
!room a = Lobby (ambient 0.35)
!room b = Pharmacy (ambient 0.05)
!room c = Ward A (ambient 0.20)
#########D######
#aaaaaaa#bbbbbb#
#aaaaaaaDbbbbbb#
#aaaaaaa#bbbbbb#
###DD####W######
#ccccccccccccccc
```

| Char | Meaning |
|---|---|
| `#` | Wall, full height |
| `W` | Wall with a barred window |
| `D` | Doorway, single door (`d` = locked, needs a keycard) |
| `=` | Double door |
| `.` | Floor that belongs to no room (corridors get their own letter if they should be checkable) |
| `a`–`z` | Floor that belongs to the room declared in the legend. Its bounds become the `RoomZone` |
| `S` / `E` | Stairs / elevator shaft (connects to the same position on the other floor) |
| `R` | Ground-floor stairwell tile with a floor and an open ceiling |
| `P` / `1` / `2` | Player / Alpha / Bravo spawn |
| `X` | Extraction cell |
| `,` | Outdoor ground (parking lot) |
| ` ` (space) | Nothing |

The production builder should merge runs of wall cells into longer meshes, turn door cells into door prefabs facing the open side, create `RoomZone` trigger volumes from each letter's bounds, set their `ambient`, and report unreachable rooms. Ceiling height is 3 m.

The P02 implementation uses `!room <letter> | <name> | <x> <z> | <ambient>` for named anchors and fixture intensity. `!point`, `!entrance`, `!patrol`, `!prop`, `!sign`, and `!light <x> <z> <strength>` add placements above the ASCII grid. `F` marks a parking barrier. Grid indices start at zero and increase along Unity's positive X and Z axes. The higher of each pair of grids defines the rectangular stair run with `S`. The lower grid defines the landing. Level 2 sits 3.45 m above the ground floor and its stair run requires a matching `R` opening in the ground-floor ceiling.

## 7. Editor tooling (agents should build and run these)

- `Tools ▸ Validate ▸ All`: duplicate or missing item ids, broken loot table references, weapons whose default part isn't in the compatible list, scenes missing a NavMesh, missing `RoomZone` names. **This must pass before every commit.**
- `Tools ▸ Level ▸ Build Hospital`: §6.
- `Tools ▸ Data ▸ Generate Item Database`: finds every `ItemDef` and fills the `ItemDatabase`.
- `Tools ▸ Build ▸ Web` / `Mac`: `BuildScripts.BuildWeb()` / `BuildMac()`. They can also be called headless with `-executeMethod LowSignal.Editor.BuildScripts.BuildWeb`.
- Sandbox scenes are created by editor builder scripts too, so they can be regenerated.

## 8. Web (WebGL) constraints — required target

- **Audio:** Unity Web supports only basic `AudioSource` playback (rolloff, pitch, doppler). **The AudioMixer can only change group volume. Audio filters, mixer effects and (in practice) reverb zones do not work.** So:
  - Indoor vs. outdoor gunshots are **separate clips** chosen by `RoomZone`, not reverb.
  - Ear damage: on Mac, an `AudioLowPassFilter` on the listener. On Web, duck the volume, shift stereo pan away from the damaged side, and play a tinnitus loop. Hide this behind `PlatformAudio` (`#if UNITY_WEBGL && !UNITY_EDITOR`).
  - Audio can't start until the player clicks or presses a key. The Boot scene's click-to-start handles this.
  - Use WAV sources, Load Type *Decompress On Load* for SFX and *Compressed In Memory* for music and ambience.
- **Rendering:** WebGL2, URP Forward. Separate URP assets for `Web_Low`, `Web_Medium` and `Mac_High`.
  - Additional lights per object: 4 on Web, 8 on Mac.
  - **Only the player's flashlight casts real-time shadows** (shadow atlas 1024 on Web).
  - Fluorescents and lamps are **baked** (lightmaps + light probes). Flickering lights are a few non-shadowing real-time lights (at most 2 visible per room) plus an emissive material flicker.
  - No SSAO on Web. The VHS pass hides a lot.
- **Budgets (Web):** under 300k triangles on screen, under 150 draw calls (static batching and GPU instancing on), textures max 1024² for characters and weapons, 512² for props, 2048² for trim sheets. At most **8 active AI at once** in Survival (queue the rest).
- **Threads:** none. Avoid `async` code that depends on threads. Coroutines and `Awaitable` on the main thread are fine.
- **Saves:** `PlayerPrefs` holding one JSON string (on Web this is stored in IndexedDB). Keep the profile under 500 KB. Save on extraction, KIA, menu purchases and quit.
- **Build settings:** Brotli compression **with Decompression Fallback on** (itch.io doesn't send `Content-Encoding` headers), IL2CPP code stripping Medium plus a `link.xml` for Newtonsoft, initial memory 256 MB / max 2 GB, and a custom WebGL template with a click-to-focus overlay.
- **Keys:** no Ctrl-key or F-key bindings (browser shortcuts). Esc is taken by the browser for pointer unlock.
- **Hosting:** itch.io, uploaded with `butler`. See SETUP.md.

## 9. Testing strategy

- **EditMode (fast, run on every change):** all of `Game.Core`. Minimum required tests:
  - `BodyModel`: 25% one-hop spread for every region; no second-hop spread; damage to a destroyed limb passes on at 0.5×; death conditions (Face, Neck, Upper Torso); effects table.
  - `WoundModel`: bleed chances with seeded RNG, blood drain math, blood at 0 → dead.
  - `ArmorResolver`: penetration formula edge cases, blocked → 25% blunt damage, durability loss.
  - `WeaponStatsCalculator`: add-then-multiply order, every part slot.
  - `StaminaModel`: 20 s of sprint drains a full bar, regen delay, aim endurance gives 120 s of steady aim.
  - `InventoryRules` / `LossRules` / `RewardCalculator` / profile save round trip.
- **PlayMode (smoke tests):** load `Sandbox_Combat` → fire a scripted shot at a dummy's forearm → assert forearm and upper-arm damage. Load `Hospital` → NavMesh exists, every `RoomZone` can be reached from the player spawn, `ExtractionZone` exists.
- **Running tests:**
  - With the editor open: use the Unity CLI to drive it (see AGENTS.md).
  - With the editor closed: `"/Applications/Unity/Hub/Editor/6000.0.81f1/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/test-editmode.xml -logFile -`
  - Batch mode **can't run while the editor has the project open**.
- **Manual playtests** by Julian and Edwin: [PLAYTEST.md](PLAYTEST.md).

## 10. Version control

- Git at the repo root with a Unity `.gitignore`. **Git LFS** for binaries (`.fbx .blend .png .jpg .tga .psd .exr .wav .mp3 .ogg .ttf .otf`). See `.gitattributes`.
- Editor settings: Asset Serialization = **Force Text**, Version Control = **Visible Meta Files**. These are Unity 6 defaults; confirm them in task T01.
- **Scenes cause merge conflicts.** Only one task edits `Hospital.unity` at a time. Prefer prefabs and generated content (§6). To set up Unity's smart merge tool (`UnityYAMLMerge`) for git, see SETUP.md.
- Commit `.meta` files with their assets, always.

## 11. P01 prototype (2026-11-09)

The user-opened project currently lives in `My project/` and uses Unity 6000.6.7f1 with URP 17.6 and Pipeline 0.9.1. This is a recorded deviation from the planned root project / 6000.0.81f1, not an approved migration. Do not move or downgrade an open project.

`Tools > Prototype > Build FPS Sandbox` regenerates `Assets/_Project/Scenes/Sandbox_Combat.unity`; `Validate FPS Sandbox` checks prototype references. `Game.Core` holds stamina, aim endurance, stance rules and firearm cadence/reload/falloff. `Game.Runtime` connects these to CharacterController, Input System, hitscan targets and a URP overlay viewmodel. `GameBalance.asset` and `HaldenK7.asset` hold tuning values. The prototype has one gun, infinite training reloads, simple resettable target durability, no limb system, and no audio/VHS pass yet. Full item validation and production firearm runtime are tracked in T08 and T09.

Builds: **Tools ▸ Build ▸ Mac / Web**, or `-executeMethod LowSignal.Editor.BuildScripts.BuildMac` / `BuildWeb`. Output goes to `Builds/Mac/LOWSIGNAL.app` and `Builds/Web`. Scenes are Boot, MainMenu, Hospital. `BuildWeb` applies the §8 Web settings first. The WebGL template is at `Assets/WebGLTemplates/LowSignal/` because Unity only looks there; it shows a loading bar and a click-to-focus overlay that returns when the page loses focus. Boot waits for a click or key, then opens MainMenu. Runtime primitives (loot cases, grenades) borrow a scene material, because Web builds strip the default primitive material.

VHS: `Rendering/Vhs.shader` runs through `VhsFeature`, a renderer feature on all three renderers. It runs once per frame on the last camera of a stack, so the overlay viewmodel is filtered too. Screen Space Overlay UI (HUD, menus) is drawn after it and stays clean. `VhsController` sets the `_VhsIntensity` (PlayerPrefs, 30–100%, default 80%) and `_VhsGlitch` globals. Damage and grenade shock pulse the glitch for `GameBalance.vhsDamageGlitchSeconds` / `vhsShockGlitchSeconds`. The pause menu has a VHS button that steps 30/50/80/100%. Grading happens in gamma space so dark rooms do not band.

Current implementation map (paths relative to `My project/Assets/_Project/`):

| Path | Implemented responsibility |
|---|---|
| `Scripts/Core/MovementRules.cs` | Pure C# stamina, aim endurance, stance/weight rules and IMovementBalance tuning contract |
| `Scripts/Core/FpsRules.cs` | Firearm state and seeded randomness |
| `Scripts/Core/GameBalance.cs`, `WeaponDef.cs` | Prototype tuning definitions |
| `Scripts/Runtime/FpsPrototype.cs` | Sandbox coordinator, viewmodel, firing, pause and HUD |
| `Scripts/Runtime/Player/` | Motor, look and GameControls routing |
| `Scripts/Runtime/TrainingTarget.cs` | Simple damage reaction and timed target reset |
| `Scripts/Editor/PrototypeBuilder.cs` | Reproducible scene, viewmodel, materials and UI generation |
| `Scripts/Editor/PrototypeValidation.cs` | Prototype reference/data checks, distinct from planned T08 validation |
| `Tests/EditMode/FpsRulesTests.cs` | 11 passing test cases at P01 verification |

The sandbox reads gameplay actions from `Input/GameControls.inputactions` through `PlayerInputRouter`. Lighting is prototype lighting; the baked lighting and Web performance budgets in §8 have not been verified. Training-target damage does not implement `BodyModel` or armor.

## 12. T01 foundation (2026-11-09)

`Tools > Project > Bootstrap Foundation` creates missing folders, scene placeholders and controls; configures serialization/input; and reapplies the named rendering/quality presets. It preserves existing scenes and controls. `Validate Foundation` checks scene/control assets, browser-safe bindings, Forward renderers, light/shadow limits and required packages. It is separate from T08 item validation.

`Rendering/{Web_Low,Web_Medium,Mac_High}` each have a pipeline and renderer with one renderer feature, `VhsFeature`. Each renderer uses URP's default `PostProcessData`, which the pain, shock and gas volume effects need (Validate Foundation checks this). Web presets use 4 additional lights per object and a 1024 shadow atlas; Mac uses 8 and 2048. Only additional-light shadows are enabled for the player flashlight. MSAA is 1×/2×/4×; HDR is enabled for Mac only. Web defaults to Low; Standalone defaults to High. These settings have editor rendering verification, not browser performance verification.

At T01, Boot, MainMenu, Hospital and Sandbox_AI were empty placeholders. P02 fills Hospital and puts it first in the build scene list. Boot, MainMenu and Sandbox_AI remain placeholders. Installed direct foundation packages: Input System 1.20.1, AI Navigation 2.0.16, ProBuilder 6.1.4, Test Framework 1.4.6, Newtonsoft JSON 3.2.1, Pipeline 0.9.1-exp.1 and URP 17.6.0. Editor/package upgrades were not performed.


## 13. T03 movement rules (2026-11-09)

`MovementRules.cs` uses only System and the pure C# `IMovementBalance` interface. `GameBalance` implements that contract through its existing serialized fields, so editor tuning remains live without passing Unity types into movement rules. The Core assembly still references Unity for its ScriptableObject definitions and the older firearm prototype.

Stamina remains normalized: 20 s sprint, 1.5 s regeneration delay, 30 s empty-to-full recovery, and 20% dive cost. Regeneration counts only the portion of a tick after the delay; sprinting and successful dives reset it. Aim remains steady through 120 s, ramps over 5 s, recovers at twice real time, and saturates at full fatigue. Nonpositive ticks do nothing. Sprint eligibility requires standing, forward input, zero sideways input, no ADS and positive stamina. Stance speeds and all transition pairs use the GDD §3 values; ADS takes priority over a contradictory sprint flag.

Weight uses `unpenalizedWeightKg=20`, `maximumPenaltyWeightKg=40`, and `maximumWeightPenalty=0.3` on GameBalance. Speed and sprint duration share the linear, capped multiplier. `StaminaModel.Tick` and `StanceRules.Speed` accept carried weight, defaulting to zero for the prototype; inventory supplies actual loadout weight in T12. Damage and stock sway modifiers remain for subsequent combat work.

T03 verification: 42/42 EditMode tests (the original 11 plus 31 movement cases), zero compile errors/warnings, both existing validators, advancing Play frames, and an inspected start-screen capture. This was an editor smoke check, not a new human movement playtest. Web/Mac builds remain unverified pending H01/T02. T04 verification is recorded below.

## 14. T04 player controller (2026-11-23)

`PlayerMotor` connects the Core movement rules to the CharacterController. It keeps the capsule aligned to the player's feet when changing stances, checks headroom before expanding it and checks the ground ahead while crawling. It uses the tuned step offset where there is clearance for the controller's step lift. After sprint exhaustion, the player must release Shift or stop moving straight forward before sprinting again. The Core stamina model returns the available sprint time so the last partial frame cannot extend sprint distance.

`PlayerLook` handles yaw, pitch, collision-limited camera lean and head bob. `PlayerInputRouter` uses a private instance of GameControls and reads the configured reload and mag-check actions with the duration from GameBalance. The pause menu freezes scaled time, releases cursor lock and disables gameplay actions. The head-bob toggle applies to the current run. The Web player opts out of sticky cursor lock so a browser unlock can pause the game.

Editor verification covered stance speeds, heights and transition timing, dive distance and stamina cost, stairs, low clearance, lean, the 100 m sprint, and simulated mouse/keyboard input through the menu and gameplay. Browser pointer-lock behavior and standalone builds remain pending H01/T02.


## 15. P02 Clean Room prototype (2026-11-24)

`Hospital.unity` starts the prototype encounter. Build Hospital ends by marking generated meshes (except sign text) Occluder and Occludee Static and baking occlusion culling into `Scenes/Hospital/OcclusionCullingData.asset`. `LevelBuilder` saves generated content in `Hospital/Generated` and preserves `Hospital/Authored`. `HospitalGeometry` reads the three one-metre ASCII grids plus metadata headers for room names and anchors, points, patrol pairs, signs, and props. It combines the visuals by 12 m sector and material, and bakes a `NavMeshSurface` from the separate collision volumes. Both stairwells use continuous slope colliders. The locked shutter carves the navigation mesh in Play Mode so guards stay on their side until the shutter opens. Each guard enables its NavMeshAgent in Start after the surface registers its baked data. The validator checks the open route to 23 named room anchors and extraction and checks all five patrol paths.

Both playable scenes reuse the same FPS controller, K7 and GameControls. `HospitalEncounter` adapts interaction, mission objects, guard damage and UI to pure-C# `HospitalRun` rules. The mission has success, extraction without the case, and KIA outcomes with scene reload for redeployment. The light and damage cues use the existing HUD and original geometry. `HospitalGuard` adapts the pure `HospitalGuardRules` state machine to NavMesh steering, line of sight, movement and wound-free prototype damage. `HalvorsenGuard.asset` and `GameBalance.asset` expose the encounter tuning.

This layout is approximately 92 m × 78 m with 23 named navigation anchors across the ground floor, Level 2 and the basement. Production T07 room trigger zones and door prefabs, baked lighting, T14 shared perception, T15 cover tactics and loot, and T19 inventory-backed mission state are pending. The standalone Mac build passed a headless startup check. Web performance and the browser build are pending H01/T02.

## 16. P03 Operations and injury prototype (2026-11-30)

`Tools > Operations > Build Title` saves the MainMenu scene and registers it first in the active build profile. P03 still needs to update the tracked global scene list. The menu uses the existing TextMesh Pro/uGUI stack with a backdrop rendered from the hospital. `OperationsMenu` carries the selected mode and item IDs into Hospital. It removes deployed items from the PlayerPrefs stash at launch and restores the surviving kit and loot after extraction. Direct Hospital Play Mode uses a practice kit.

`BodyCondition` owns regional HP, one-hop spread, fractures, and the requested pain, bleed, gas, and shock rules. Guard damage resolves through its existing hit capsule and the player's damage uses a region chosen by the existing seeded RNG. `FpsPrototype` connects the rules to sprinting, aim sway, medical item use, grenades, and the URP injury volumes. `RaidHud` draws stamina and injury feedback and switches between treatment and loot transfer. `RaidSupplies` attaches loot sources to room anchors and downed guards. Item quantities are stored as repeated stable IDs. The hospital shares one loadout weapon, the K7. Parts can be looted and traded.

Survival uses the hospital's security routes between wave breaks. Production armor, equipment slots and weight, the handheld scanner, reload penalties for injured arms, distinct survival archetypes and wave rewards, and the remaining grenade types remain on the roadmap. See [the Operations checklist](OPERATIONS-UPDATE.md).
