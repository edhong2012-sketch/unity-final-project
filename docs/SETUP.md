# Setup

Do this once on the dev Mac (Apple M4 Pro, macOS 27) before the first implementation session. Steps marked 👤 need a person: a login, a GUI action or approval. The rest an agent can run.

## Current checkout (checked during T04, 2026-11-23)

The Unity project is in **`My project/`**, using **6000.6.7f1**, URP 17.6.0 and Pipeline 0.9.1-exp.1. Open that project to continue the prototype. The original 6000.0.81f1/root layout remains the documented plan; do not move or change versions without human direction.

Unity reported that 6000.6.7f1 still lacks Web Build Support during T04 verification. Choose the editor version to retain before installing its matching Web module. P02 packages the standalone macOS prototype and verifies scene startup headlessly. The full build pipeline and standalone playtesting are pending. Git LFS 3.8.1 was found during T01 in GitHub Desktop. For agent shell Git commands, prepend `/Applications/GitHub Desktop.app/Contents/Resources/app/git/libexec/git-core` to PATH. Binary LFS tracking is preserved. Foundation assets/packages are installed; regenerate with Tools > Project > Bootstrap Foundation and check Validate Foundation. Play Clean Room from `Hospital.unity`. The hospital builder and validator are under Tools > Level, and the scene is first in the current build list.

The table below records the original November 2 inventory, not a fresh installation check.

## Original tooling inventory (2026-11-02)

| Tool | State |
|---|---|
| Unity Hub + Editor **6000.0.81f1** (Unity 6 LTS) | Installed. **Only Mac Standalone build support.** |
| Unity Editor 6000.6.7f1 | Originally unused; now used by the P01 prototype in `My project/`. |
| Unity CLI `~/.unity/bin/unity` | v1.0.0-beta.13 |
| Unity agent plugin (`unity@unity-agent-plugin`) | Installed in **Codex** |
| Blender **5.1.2** + `blender_mcp.py` addon v1.8 | Installed. The MCP server isn't registered with Codex yet |
| `uvx` (runs the Blender MCP server) | `~/.local/bin/uvx` |
| git-lfs | Originally recorded as 3.8.0; unavailable in the P01 agent shell. |
| Codex CLI, Claude Code CLI | Installed. This folder is trusted in Codex |

## 1. 👤 Unity: add Web build support (roadmap H01)

Unity Hub → Installs → `6000.0.81f1` → ⚙ → **Add modules** → tick **Web Build Support** → Install.
Or from a terminal (an agent can run this if you approve the download):

```bash
unity install-modules -e 6000.0.81f1 --list                 # find the Web module id (usually "webgl")
unity install-modules -e 6000.0.81f1 -m webgl --accept-eula
```

## 2. Git

```bash
git lfs install                                   # once per machine
# Unity smart merge for scenes and prefabs:
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'/Applications/Unity/Hub/Editor/6000.0.81f1/Unity.app/Contents/Tools/UnityYAMLMerge' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

`.gitignore` and `.gitattributes` (LFS patterns + `merge=unityyamlmerge` for `.unity`/`.prefab`/`.asset`) are already in the repo.

👤 *Optional:* create a GitHub remote so work is backed up (`gh repo create --private`). LFS storage on GitHub's free tier is 1 GB per month of bandwidth and storage. That's enough for this project if source textures stay at 2K.

## 3. Unity CLI and editor bridge (for agents)

```bash
unity self-update --check
unity setup --help                 # sets up coding agents to work with Unity
cd "My project"                  # from the repository root
# com.unity.pipeline is already installed in this project; do not reinstall it.
unity skill install codex --local        # mirrors the Unity CLI skill into the project for Codex
unity skill install claude-code --local  # and for Claude Code
unity status --project-path "$PWD" --format json  # expect state "ready"
unity test --mode EditMode --output Builds/test-editmode.xml   # runs tests in the open editor
```

👤 For **Claude Code**, also install Unity's plugin (the skills Codex already has). Inside a Claude Code session:

```
/plugin marketplace add Unity-Technologies/unity-agent-plugin
/plugin install unity@unity-agent-plugin
```

## 4. Blender MCP

1. 👤 Open Blender → N sidebar → **BlenderMCP** → **Connect**.
2. **Claude Code:** the server is registered in this repo's `.mcp.json` (`uvx blender-mcp`). Approve it the first time Claude Code asks.
3. **Codex:** register it once:
   ```bash
   codex mcp add blender -- uvx blender-mcp
   ```
4. *Optional* API keys go in the addon's panel (none are needed for the core workflow): Poly Haven (none needed), Hyper3D Rodin (free trial key built in), Sketchfab (free account), Hunyuan3D. 👤 **Ask Julian before any paid plan.**

## 5. 👤 Accounts needed later

| When | Account | For |
|---|---|---|
| Week 3 (H05) | Adobe (free) → mixamo.com | Character rigging and animations |
| Week 5 (H09) | itch.io (free) | Hosting the Web build. Then `brew install --cask butler` or download butler from itch, and run `butler login` |

## 6. Session start checklist (for every implementation session)

1. Open `My project/` in its existing Unity `6000.6.7f1` editor, or leave it closed for documentation-only work. Do not run `unity open .` from the repo root, which is not currently a Unity project.
2. Open `Assets/_Project/Scenes/MainMenu.unity` for the Operations flow. Open `Hospital.unity` directly for practice or level work. Open Blender and click Connect only for art tasks.
3. Start the agent in the repo root. It reads `AGENTS.md` (Codex) or `CLAUDE.md` → `AGENTS.md` (Claude Code).
4. Paste the prompt: **"Do the next unchecked task in docs/ROADMAP.md."** Or name one: "Do T04."
