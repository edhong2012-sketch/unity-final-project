# LOW SIGNAL *(working title)*

A slow, grounded, single-player tactical FPS. You and two AI teammates clear a decaying hospital that hides a biotech lab, seen through a VHS tape. No reticle, no hit markers, no health bar: limb-by-limb damage, scavenged gear, and you lose what you carried if you die.

Edwin's Unity final project (Coding Minds). Planned engine: Unity 6 LTS 6000.0.81f1, URP. Required targets: Mac + Web.

## Play the current prototype

Open **`My project/`** in Unity **6000.6.7f1**. Open `Assets/_Project/Scenes/MainMenu.unity` and press **Play**. Choose **Operations**, **Mission** or **Survival**, then select St. Aldric and confirm your loadout.

**Clean Room** starts outside St. Aldric. Pick an entrance, find the director's keycard, get past security into the basement, recover the sample case, and hold **F** at the loading dock to extract. Five guards patrol the hospital and lab. Take the stairs at the back of Emergency to explore the optional Level 2 patient wing. The hospital has 23 named rooms across three levels.

`Sandbox_Combat.unity` is still available for practicing stances, movement, and the Halden K7. See the [controls and rebuilding guide](docs/HOW-TO-PLAY-PROTOTYPE.md).

The project uses 6000.6.7f1 while the planned Unity 6 LTS version awaits a migration decision. The current operations prototype includes regional injuries and treatment, stash and loadout, and looting. Full production equipment, squad AI, creatures, audio, and VHS filtering remain roadmap work. Browser testing depends on T02. Web Build Support is installed for 6000.6.7f1.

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
| [docs/OPERATIONS-UPDATE.md](docs/OPERATIONS-UPDATE.md) | Operations, inventory and injuries checklist |
| [docs/PROGRESS.md](docs/PROGRESS.md) | Session-by-session log |
| [AGENTS.md](AGENTS.md) | Repository rules and current implementation status |
| [My project/AGENTS.md](My%20project/AGENTS.md) | Instructions at the Unity project root |
| [How to play](docs/HOW-TO-PLAY.md) | Modes, controls, squad orders and survival tips for players |
| [Prototype controls](docs/HOW-TO-PLAY-PROTOTYPE.md) | Play and regenerate the FPS sandbox |
| `Edwin Unity Final Project.pdf` | The original pitch and mood images |

**To start a build session:** follow [SETUP.md §6](docs/SETUP.md#6-session-start-checklist-for-every-implementation-session), then tell the agent *"Do the next unchecked task in docs/ROADMAP.md."*
