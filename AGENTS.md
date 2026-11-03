# AGENTS.md — rules for coding agents (Codex and Claude Code)

You are building **LOW SIGNAL** (working title), a single-player tactical FPS in **Unity 6 LTS (6000.0.81f1), URP**, for **Mac and Web**. This is Edwin's 5-week final project (Coding Minds). Agents write the code and make the assets. Julian (tutor) and Edwin (student) direct, make taste calls and playtest.

## Read first, every session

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
unity status                                   # editor connected and "ready"?
unity recompile                                # recompile and report compile errors
unity command                                  # list commands the editor exposes
unity command editor_play --caller plugin --skill unity-cli
unity command eval --caller plugin --skill unity-cli '<C# expression>'
unity test --mode EditMode --output Builds/test-editmode.xml
unity test --mode PlayMode --output Builds/test-playmode.xml
```

- Pass `--project-path "$PWD"` if more than one editor might be open.
- If the CLI can't connect, the editor is probably in **Safe Mode** because of compile errors. Fix the errors (read `~/Library/Logs/Unity/Editor.log`), then retry. Don't fall back to blind YAML edits.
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
7. Commit on the current branch with a message like `T04: player controller — stances, sprint, dive, lean`. Only commit your own task's files. Don't push unless asked.

## Playtest feedback

Humans write notes in `docs/PLAYTEST.md`. When a task says "balance" or "fix playtest issues", work from the latest unresolved notes there and mark each one resolved with your commit hash.
