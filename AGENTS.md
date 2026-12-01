# AGENTS.md — rules for coding agents (Codex and Claude Code)

You are building **LOW SIGNAL** (working title), a single-player tactical FPS in **Unity 6 LTS (6000.0.81f1), URP**, for **Mac and Web**. This is Edwin's 5-week final project (Coding Minds). Agents write the code and make the assets. Julian (tutor) and Edwin (student) direct, make taste calls and playtest.

## Current checkout (updated 2026-11-30)

- The repository root holds these instructions and `docs/`. The actual Unity project is **`My project/`**; its `ProjectSettings/ProjectVersion.txt` specifies **6000.6.7f1**. The planned engine remains 6000.0.81f1 (DECISIONS D4). This difference has not been approved as a permanent migration. Work with the existing project; do not move it or change editor/package versions without human direction.
- Asset paths in these rules are relative to the Unity project, so our files currently go in `My project/Assets/_Project/`.
- **P03 adds the Operations title, loadout, survival and injury systems.** Start in `Assets/_Project/Scenes/MainMenu.unity` or rebuild it through **Tools ▸ Operations ▸ Build Title**. See `docs/OPERATIONS-UPDATE.md` for the feature checklist.
- **P02 adds a playable Clean Room prototype:** open `Assets/_Project/Scenes/Hospital.unity`, then Play and Deploy. The 23-room hospital and five guards are rebuilt with **Tools ▸ Level ▸ Build Hospital** and checked with **Validate Hospital**. The three ASCII plans under `Data/Levels` drive the generated map. Level 2 is an optional patient wing reached by stairs from Emergency. Production T07/T14/T15/T19 work remains pending.
- **P01 is implemented:** `Assets/_Project/Scenes/Sandbox_Combat.unity`, one Halden K7, stance movement, sprint/dive/lean, ADS, reload/mag check, flashlight, reactive training targets, and minimal HUD/start/pause UI. See `docs/HOW-TO-PLAY-PROTOTYPE.md`.
- Movement rules are in `Scripts/Core/MovementRules.cs`; firearm rules and randomness remain in `Scripts/Core/FpsRules.cs`; tuning is in `Data/GameBalance.asset` and `Data/HaldenK7.asset`. T04 routes GameControls through `PlayerInputRouter` and runs `PlayerMotor` and `PlayerLook` under `FpsPrototype`. The prototype still owns firing, viewmodel and HUD integration.
- Rebuild through **Tools ▸ Prototype ▸ Build FPS Sandbox** and check **Validate FPS Sandbox**. Rebuilding replaces the current scene; save unrelated scene work first. Keep durable sandbox changes in the builder and tuning assets.
- Last verified for T04: **44 EditMode tests passed**, clean compile and final console, both existing validators, advancing Play-mode frames, movement course and simulated-input checks. Rerun relevant checks after changes. Human playtesting remains outstanding.
- Driving the editor: simulated keys from `runtime simulate_key` reach the keyboard device but not the game's actions while the Unity window lacks OS focus, and `editor focus` pauses the game through `OnApplicationFocus`. Drive raid features through the public methods the keys call (`ToggleInventory`, button `onClick`). `capture game_view` only writes inside the project; it saves under `Assets/`, so move captures to `Builds/Verification/` and delete the stray `Assets/Builds` folder. Do not edit scripts during Play mode: Unity recompiles mid-play and resets the player's non-serialized state.
- P02 built a standalone macOS app and verified scene startup headlessly. Full standalone playtesting and Web remain pending. Web Build Support (WebGLSupport) is installed for 6000.6.7f1 as of 2026-12-01. No Web build exists yet because T02 is not done. Full item validation, armor, production AI, audio and VHS effects remain outstanding; the REC overlay alone is not the VHS effect. See ROADMAP for production milestone status.
- T01 foundation is implemented in the existing project: Tools ▸ Project ▸ Bootstrap Foundation / Validate Foundation, scene placeholders, GameControls bindings and Web_Low/Web_Medium/Mac_High quality presets. The sandbox uses these bindings through the T04 router.
- Git LFS 3.8.1 is bundled at `/Applications/GitHub Desktop.app/Contents/Resources/app/git/libexec/git-core/git-lfs`; prepend that directory to PATH for Git commands. Preserve LFS tracking. Never include the unrelated modified design PDF in a task commit.

## Read first, every session

Before starting work, pull the current branch with `git pull --ff-only` (using the Git LFS PATH above). Preserve unrelated local changes; if the pull is blocked or branches have diverged, report it and resolve without discarding work or force-pushing.

1. `docs/ROADMAP.md`: pick the task you were given, or else the **first unchecked task whose dependencies are done**. Mark it `[~] (agent, date)` when you start.
2. `docs/PROGRESS.md`: the last few entries (what changed recently, known issues).
3. The doc sections your task points to:
   - `docs/GDD.md`: *what*, with every number
   - `docs/TECH.md`: *how*, covering architecture, data and Web limits
   - `docs/ASSET-PIPELINE.md`: art tasks
4. `docs/DECISIONS.md` before you change anything that looks like a design choice. It was decided with the humans on purpose.

## Hard rules

- **The GDD is the spec.** If something is unclear or seems wrong, choose the reading closest to the GDD, write the question in PROGRESS.md under "Questions for humans", and carry on. Don't stall. Never quietly change a design decision.
- **Never add:** jumping, sliding, a crosshair or reticle, hit markers, an ammo counter, health bars, or on-screen sound indicators.
- **Web is a required target.** Before you use any API, check TECH §8. In particular: no audio filters or reverb on Web, no threads, no Ctrl or F-key bindings, and keep to the budgets.
- **Game rules go in `Game.Core`** (pure C#, EditMode-tested). MonoBehaviours in `Game.Runtime` stay thin. Every tunable number lives in `GameBalance` or a definition ScriptableObject, never hard-coded.
- **All randomness goes through `IRandom`.**
- **Saves store string ids**, never asset references. New `ItemDef`s need a unique `id`. Run `Tools ▸ Validate ▸ All`.
- **Generated level content** (`Hospital/Generated`) comes only from the ASCII layouts plus `LevelBuilder`. Edit the `.txt` and rebuild; never hand-edit generated objects.
- **Everything of ours goes under `Assets/_Project/`.** Third-party files go in `Assets/ThirdParty/` **plus a row in `docs/ASSET-LOG.md` in the same commit.**
- **One agent drives the Unity editor at a time, and one drives Blender at a time.** Pure-C# Core tasks and Blender art tasks can run in parallel with an editor task. Don't edit `Hospital.unity` if another in-progress task owns it (check ROADMAP `[~]` markers).
- Don't install other Unity packages, editor versions or paid services without asking. Never buy anything.

## Working with the Unity editor

Use the **Unity CLI** (`unity`, at `~/.unity/bin/unity`) and the project's `com.unity.pipeline` package to drive the running editor. Don't hand-edit `.unity` or `.prefab` YAML when an editor is available.

```bash
# From the repository root:
cd "My project"
unity status --project-path "$PWD" --format json
unity recompile --project-path "$PWD" --format json
unity command --caller plugin --skill unity-cli --detail full --format json
unity command eval --caller plugin --skill unity-cli '<C# expression>'
# Current Pipeline 0.9.1 command names; rediscover after a package change:
unity command test run --caller plugin --skill unity-cli -- --mode EditMode --filter LowSignal.Tests --async_tests true
unity command test status --caller plugin --skill unity-cli
unity command editor set_auto_tick --caller plugin --skill unity-cli
unity command editor.playmode start --caller plugin --skill unity-cli
unity command editor.playmode stop --caller plugin --skill unity-cli
```

- Target `My project/`, not the repository root, with `--project-path`. Discover commands from the installed Pipeline package rather than relying on old aliases.
- If the CLI cannot connect, check sandbox/local connection restrictions, package loading and Safe Mode. The current editor forwards its startup log at `~/Library/Logs/Unity/Editor.log` to `My project/Logs/Editor.log`. Fix reported compile errors and retry; do not fall back to blind YAML edits. Avoid printing startup command lines, which can contain access tokens.
- **Verifying play mode:** enter Play mode, check that the game is actually advancing (not frozen at frame 1), take a screenshot, read the console. Codex users: the Unity plugin's `unity-cli` skill has the full playmode verification loop.
- **Editor closed:** run batch tests with the editor binary (see TECH §9). This won't work while the editor has the project open.
- Prefer **editor builder scripts** (menu items under `Tools ▸ …`) for anything structural (sandbox scenes, hit rigs, item database, level), so results can be rebuilt and reviewed in git.

## Working with Blender (art tasks)

Blender MCP. Follow `docs/ASSET-PIPELINE.md` exactly: units, axes, budgets, naming, attach points. **Take a viewport screenshot and look at it before you export.** Style tests need human approval (ROADMAP H02) before mass production.

## Definition of done (every task)

1. The ROADMAP "Done when" criteria are met **and you checked them** (tests, play mode, screenshot), not just assumed.
2. Zero compile errors. The console is clean of new warnings you caused. `Tools ▸ Validate ▸ All` passes (once T08 adds it).
3. EditMode tests pass. New Core logic comes with new tests.
4. If the task touches rendering, input, audio or performance: **a Web build is made and loads** (once T02 exists).
5. Docs are updated if behaviour or structure changed (GDD numbers, TECH structure).
6. The ROADMAP checkbox is ticked, and there's a PROGRESS.md entry: date, agent, task, what changed, how it was verified, known issues, and questions for humans.
7. Commit on the current branch with a message like `T04: player controller — stances, sprint, dive, lean`. Only commit your own task's files. Push at the end of every session; Edwin has authorized this as the standing workflow.

## Close out every session

**Update the docs before the final reply in every work session**, including documentation-only sessions and sessions that stop with incomplete or blocked work. This is required even when no roadmap task is completed.

- Add a dated entry at the top of `docs/PROGRESS.md`: what changed, verification actually performed, known issues, questions for humans, and the next actionable step. Include implementation commit hashes when available. Clearly distinguish historical results from checks run this session.
- Update `docs/ROADMAP.md` to reflect actual completion or remaining work; leave incomplete tasks unchecked or in progress. Never tick a task just because the session ended.
- Update the affected reference docs (`TECH`, `SETUP`, `README`, controls guide, `ASSET-LOG`, and these instructions) when their current descriptions become stale. Change GDD or DECISIONS only when the work actually changes the spec or records a human decision.
- Commit the session's documentation with its work and push the current branch before the final reply. This applies to every session, including documentation-only and incomplete work. If there are no changes, do not create an empty commit; still ensure the branch is pushed. If pulling, committing or pushing is blocked, record the blocker and report it in the final reply.

## Playtest feedback

Humans write notes in `docs/PLAYTEST.md`. When a task says "balance" or "fix playtest issues", work from the latest unresolved notes there and mark each one resolved with your commit hash.
