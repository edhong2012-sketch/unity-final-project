# LOW SIGNAL *(working title)*

A slow, grounded, single-player tactical FPS. You and two AI teammates clear a decaying hospital that hides a biotech lab, seen through a VHS tape. No reticle, no hit markers, no health bar: limb-by-limb damage, scavenged gear, and you lose what you carried if you die.

Edwin's Unity final project (Coding Minds). Planned engine: Unity 6 LTS 6000.0.81f1, URP. Required targets: Mac + Web.

## Current prototype — November 9, 2026

Open **`My project/`** with its existing **Unity 6000.6.7f1** editor, then open `Assets/_Project/Scenes/Sandbox_Combat.unity`. Press Play, focus Game view and click to enter. [Controls and rebuilding](docs/HOW-TO-PLAY-PROTOTYPE.md).

Implemented: walk/crouch/prone, forward sprint, dive, lean, one Halden K7 with physical iron sights, recoil, automatic/semi fire, tactical/empty reloads, hold-R magazine checks, flashlight, reactive targets, cover, stance passages, stairs and a 100 m lane. The HUD includes REC, bearing and date; a VHS filter is still pending.

P01 verification: 11/11 EditMode tests, clean compilation and final runtime console, advancing Play-mode frames, controlled movement/crouch and target-hit checks. No Mac or Web standalone build has been verified. Web Build Support remains a setup gap. T01 foundation is complete: required packages, scene placeholders, controls and Web/Mac quality presets. Git LFS is available through GitHub Desktop. T03 core movement rules are complete: pure C# movement models, tunable weight penalties, and 42/42 EditMode tests. Production player controllers remain T04.

The nested project and editor version differ from the original plan; migration remains a human decision. Full production milestones, limb damage, enemies, inventory, audio and VHS filtering are still outstanding.

## Project docs

| Doc | What's in it |
|---|---|
| [docs/GDD.md](docs/GDD.md) | Game design: every mechanic and number |
| [docs/TECH.md](docs/TECH.md) | Architecture, data model, Web limits, testing |
| [docs/ROADMAP.md](docs/ROADMAP.md) | The 5-week task list. **Start here to build.** |
| [docs/ASSET-PIPELINE.md](docs/ASSET-PIPELINE.md) | Making art with Blender MCP, Mixamo, audio sources |
| [docs/SETUP.md](docs/SETUP.md) | One-time machine setup + session checklist |
| [docs/DECISIONS.md](docs/DECISIONS.md) | What was decided, and what was assumed |
| [docs/PLAYTEST.md](docs/PLAYTEST.md) | Weekly playtest checklists + notes |
| [docs/PROGRESS.md](docs/PROGRESS.md) | Session-by-session log |
| [AGENTS.md](AGENTS.md) | Repository rules and current implementation status |
| [My project/AGENTS.md](My%20project/AGENTS.md) | Instructions at the Unity project root |
| [Prototype controls](docs/HOW-TO-PLAY-PROTOTYPE.md) | Play and regenerate the FPS sandbox |
| `Edwin Unity Final Project.pdf` | The original pitch and mood images |

**To start a build session:** follow [SETUP.md §6](docs/SETUP.md#6-session-start-checklist-for-every-implementation-session), then tell the agent *"Do the next unchecked task in docs/ROADMAP.md."*
