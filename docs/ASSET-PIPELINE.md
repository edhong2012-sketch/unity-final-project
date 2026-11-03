# Asset Pipeline — AI-made assets through Blender MCP

All 3D art is made by an agent driving **Blender 5.1.2** through the **Blender MCP** addon (`blender_mcp.py` v1.8, already installed in Blender). Audio comes from free CC0 sources. This doc is the agent's rulebook for art work: art tasks `A01`–`A04` in the [ROADMAP](ROADMAP.md).

## 1. Connecting

1. Open Blender. In the 3D viewport sidebar (N) → **BlenderMCP** tab → **Connect to MCP server**.
2. The agent's MCP client launches the server with `uvx blender-mcp`. It's registered for Claude Code in `.mcp.json`; for Codex see [SETUP.md](SETUP.md).
3. Only **one** agent at a time can talk to the Blender instance.

What the addon gives the agent:
- `execute_code` runs Blender Python (bpy). Use it for **procedural modeling, UVs, materials and export**.
- `get_scene_info`, `get_object_info` and `get_viewport_screenshot` let the agent **check its own work visually** before exporting.
- **Poly Haven** (CC0): PBR textures, HDRIs and some models. This is the default source for textures.
- **Poly Pizza** (CC0 / CC-BY low-poly models): props for blocking out and dressing.
- **Sketchfab** (licences vary, needs an API key): only for CC0 or CC-BY models, and only when logged.
- **Hyper3D Rodin** / **Hunyuan3D** (text or image → 3D mesh, needs a key or trial): organic shapes such as creature bodies, bio-growths and clutter. Use the free trial first. **Any paid plan is a decision for Julian. Check the budget before buying.**

## 2. Which method for which asset

| Asset | Method |
|---|---|
| Modular hospital kit (walls, trims, doors, windows, ceiling, floor, stairs) | **Procedural bpy** on the grid in §3. Clean UVs onto a shared trim sheet |
| Weapons and parts | **Procedural bpy** (hard-surface primitives + bevels + booleans), with separate part meshes and attach points |
| Furniture, hospital and lab props | Procedural bpy for simple items (beds, cabinets, tanks). Poly Pizza / Poly Haven for complex ones, restyled |
| Human characters | **CC0 base humanoid** (e.g. Quaternius) with restyled clothing and gear plus bpy-modelled gear (vests, helmets, pouches). Rig and animations from **Mixamo** |
| Creatures (Stalker, Crawler) | The same base humanoid, distorted (longer limbs, gaunt torso) plus generated bio-growths (Hyper3D/Hunyuan or sculpted bpy displacement). **Must keep the humanoid bone layout** so the shared rig, Mixamo animations and limb hitboxes work |
| Textures | Poly Haven CC0 PBR (plaster, tiles, lino, concrete, rust, metal) + generated decals (stains, peeling paint, papers) |
| Audio | §7 |

## 3. Technical rules (Unity-ready output)

- **Units:** 1 Blender unit = 1 m. Apply all transforms before export.
- **Axes:** export FBX with *Forward −Z, Up Y*, "Apply Unit" and "Apply Transform" on. Check in Unity that the import scale is 1 and rotation is (0,0,0).
- **Pivot:** at floor level, centred on the grid footprint, for kit pieces and props. Weapons pivot at the grip.
- **Grid (environment kit):** 1 m. Walls are 3 m tall and 0.2 m thick, in widths 1 / 2 / 4 m. Door openings are 1.0 m single and 1.8 m double, 2.2 m tall. Corridors are 2.4–3 m. These must match the TECH §6 ASCII builder.
- **Triangle budgets (Web):** kit piece ≤ 500, prop ≤ 2k, weapon ≤ 5k (all parts), character ≤ 10k, creature ≤ 12k.
- **Textures:** characters and weapons max 1024², props 512², trim sheet 2048². PBR: BaseColor, Normal, and a packed Mask (Metallic in R, AO in G, Smoothness in A for URP Lit).
- **Materials:** keep the count down. The kit shares **one trim-sheet material** per colour scheme (hospital: pale green-grey upper / dark teal lower band; lab: white/teal).
- **Collision:** add `UCX_<name>` convex meshes for complex props. Kit pieces use simple box colliders made by the Unity import postprocessor.
- **Naming:** `SM_` static mesh, `SK_` skinned mesh, `T_` texture, `M_` material, `A_` animation. E.g. `SM_Hosp_Wall_2m_Window`, `SM_Wpn_HaldenK7_Body`, `SM_Wpn_Part_Suppressor_9mm`.
- **Weapon attach points:** empties named `AP_Optic`, `AP_Muzzle`, `AP_Underbarrel`, `AP_Mag`, `AP_Stock`, `AP_Barrel`, plus `AP_SightLine`, an empty on the sight axis that ADS lines the camera up with. Every part mesh has its pivot at its own mount point.
- **Files:** working `.blend` files in `ArtSource/<category>/` (Git LFS). Exported FBX in `Assets/_Project/Art/Models/<category>/`. Textures in `Assets/_Project/Art/Textures/<category>/`.

## 4. Look — matching the PDF mood images

- **Hospital:** institutional two-tone walls (dark teal or green below about 1.1 m, pale above), peeling paint, water stains, dropped acoustic ceiling tiles (some missing), worn lino, scattered papers, rusty iron beds, barred windows, dated 70s–90s equipment.
- **Lab:** clean, cold, newer. White panels, teal accent light, glass specimen tanks with dark organic shapes. It should feel like it **doesn't belong** under that hospital.
- **Exterior:** night, sodium-orange lamps, wet asphalt, old cars.
- **Characters:** contractors in muted olive and black kit. Halvorsen security in grey uniforms with company patches. Creatures are pale, gaunt and wet-looking, with lumpy biological growths.
- The game goes through a VHS filter, so **lean towards strong silhouettes and contrast** rather than fine detail. Fine detail disappears anyway.
- Every art task starts with a **style test render**, a viewport screenshot that Julian and Edwin approve before the agent mass-produces assets (roadmap H02).

## 5. Characters: rig and animation

1. Start from one CC0 base humanoid. Restyle it and export a **T-pose FBX** for each character.
2. Upload it to **Mixamo** (needs an Adobe login: roadmap H05) → auto-rig. All characters get the **same Mixamo skeleton**.
3. Download animations "Without Skin", FBX for Unity, 30 fps:
   - **Humans:** idle, walk, run, crouch idle and walk, prone idle and crawl, rifle idle/aim/shoot/reload, pistol idle/shoot, hit reactions (front/back/left/right), death ×3, throw, downed idle, revive, flee run.
   - **Stalker:** creature idle, fast run, lunge/jump attack, claw swipe, flinch, death.
   - **Crawler:** crawl forward and back, crawl idle, a lunge-grab (or crawl + arm swipe), death on the ground.
4. In Unity, set the Rig to **Humanoid**. Use one `AC_Human` Animator controller and `AnimatorOverrideController`s for the creatures.
5. Hit colliders go on the bones (head → `HeadTop` / `HeadFront` / ears, neck, spine, hips front/back, upper and lower arms and legs) through a `HitRigBuilder` editor script, not by hand.

## 6. Unity import

An `AssetPostprocessor` (`Game.Editor/ArtImportRules.cs`) enforces these settings automatically by path:
- `Art/Models/Env/**`: generate colliders off (the builder adds box colliders), static, lightmap UVs **on**.
- `Art/Models/Props/**`: lightmap UVs on, convex `UCX_` colliders used.
- `Art/Models/Characters/**`: Rig Humanoid, avatar copied from the shared base.
- `Art/Models/Weapons/**`: no lightmap UVs, read/write off.
- Textures: max size per category (§3), compression on, normal maps flagged.

## 7. Audio (free sources)

- **Sources:** freesound.org (prefer **CC0**; CC-BY only if credited), Sonniss GDC free bundles (royalty-free), Kenney audio packs (CC0), `jsfxr` for UI blips.
- Needed: footsteps on tile / lino / carpet / metal / concrete / water-debris (4+ variations each), gunshot sets per gun (close indoor, close outdoor, distant), suppressed variants, mechanical sounds (reloads, mag check, empty click), shell drops, grenade bounce and explode, flashbang ring, tinnitus loop, ambience loops (hum, drips, wind, lab machinery, distant thunder), creature vocals, radio click and static, UI.
- Format: WAV 44.1 kHz in `Assets/_Project/Audio/`. Trim silences. Normalise to about −1 dBFS peak.
- **Remember the Web limits** (TECH §8): no reverb or filters, so bake the "indoor" character into the clips.

## 8. Licence log — required

Every third-party file (texture, model, sound, font, base mesh) gets one row in [ASSET-LOG.md](ASSET-LOG.md) **in the same commit that adds it**. The Credits screen (T28) is built from that log. No row means the asset doesn't ship.
