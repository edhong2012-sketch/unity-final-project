# Agent instructions for the Unity project

Read and follow [the repository instructions](../AGENTS.md) and the docs under `../docs/` before changing this project. This file supplements those rules.

- This directory is the Unity project root. Its current editor version is 6000.6.7f1; do not silently downgrade, move the project or upgrade packages to reconcile the original plan.
- Open `Assets/_Project/Scenes/MainMenu.unity` for the Operations title, map selection and loadout. Build it with Tools ▸ Operations ▸ Build Title. Open `Hospital.unity` directly to practice Clean Room. Press Play, focus the Game view and click **Deploy**. Open `Sandbox_Combat.unity` and click **Enter Sandbox** to practice. Controls are in `../docs/HOW-TO-PLAY-PROTOTYPE.md`.
- Put our assets and code under `Assets/_Project/`; keep third-party imports under `Assets/ThirdParty/` and record them in `../docs/ASSET-LOG.md`.
- Use Unity Pipeline/MCP through `~/.unity/bin/unity`, targeting this directory. Discover the installed command catalog. One agent drives the editor at a time; do not hand-edit scene or prefab YAML.
- Change hospital layouts in `Assets/_Project/Data/Levels`, then run Tools ▸ Level ▸ Build Hospital and Validate Hospital. Keep hand-authored scene content under `Hospital/Authored`.
- Change sandbox structure in `PrototypeBuilder.cs`, then run Tools ▸ Prototype ▸ Build FPS Sandbox and Validate FPS Sandbox. The builder replaces the current scene, so preserve unrelated scene work first.
- Game rules belong in Game.Core with EditMode tests; runtime adapters belong in Game.Runtime. Use GameBalance/definition assets for tuning and IRandom for randomness.
- Keep the hardcore HUD rules in the parent instructions: no jump, slide, reticle, hit markers, ammo counter, health bars or sound indicators.
- The prototype has one gun, unlimited sandbox reloads, resettable training targets and five hospital patrol guards. Hospital raids use finite magazines, regional injuries and loot. Production weapon data, armor, squad and creature AI, audio, VHS filtering and the full build pipeline remain open.
- Keep Library, Temp, Logs, UserSettings and Builds out of git. Commit asset meta files with their assets; preserve Git LFS for binary files.
- At the start of every session, pull the current branch per the parent instructions. Before ending every session, update `../docs/PROGRESS.md`, roadmap status and affected reference docs, then commit the session's changes and push. This includes documentation-only or incomplete work; preserve unrelated changes.
