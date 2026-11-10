# Progress Log

Newest entry first. One entry per agent session. Format:

```
## YYYY-MM-DD — <task id> — <agent (Codex / Claude Code)>
- Changed: …
- Verified by: tests run / play mode / screenshot / Web build …
- Known issues: …
- Questions for humans: …
```

---

## 2026-11-09 — D01 Agent instructions and documentation — Codex
- Changed: updated root AGENTS.md and added My project/AGENTS.md; documented the actual nested Unity project, editor-version mismatch, prototype scene, implementation map, builder/validator commands and tuning locations. Updated README, SETUP and TECH to distinguish the implemented prototype from the target architecture. Preserved P01 results and full production milestone status.
- Verified by: compared instructions with ProjectVersion.txt, prototype source/tests and the previous session evidence; checked documentation links/file paths and git diff whitespace. Documentation-only session: no new Unity compile, tests, playtest or standalone build was run.
- Known issues: the P01 asset commit still needs Git LFS available; Web support, standalone verification and the editor/layout decision remain outstanding. No new gameplay changes.
- Questions for humans: unchanged from P01; see the entry below.

## 2026-11-09 — P01 FPS feel prototype — Codex
- Changed: read design/technical/decision docs; used the existing open nested project via Unity Pipeline CLI/MCP bridge. Added reproducible hospital-style combat sandbox, tested Core stamina/aim/stance/fire rules, K7 overlay viewmodel with physical sights, recoil, semi/auto, reload and hold-R checks, flashlight, reactive targets, stance passages, stairs, 100 m lane, click-to-start/pause and REC/bearing/date HUD. Added tuning assets, prototype validator, controls guide, nested build/cache ignores and third-party resource log.
- Verified by: 11/11 EditMode tests passed; final compilation 0 errors/0 warnings; builder regenerated successfully and validator passed; Play mode frame-count wait proved advancing frames; controlled keyboard-state check moved 0.487 m and entered crouch; zero-spread live hitscan dealt 24 damage and consumed a round; viewed start and gameplay screenshots in `My project/Builds/Verification/`; clean final runtime console.
- Known issues: Web support absent; no Web/Mac standalone builds. Existing project is 6000.6.7f1 in `My project/`, differing from planned 6000.0.81f1/root. One prototype gun, unlimited training reload supply, simple target durability, no limb/armor system, enemy AI, audio or VHS filter. Full T01/T04/T09 remain unchecked. Automated Pipeline key injection did not persist across background frames; controlled keyboard state verified movement instead. Git LFS executable is absent, preventing a normal complete asset commit.
- Questions for humans: retain the currently open editor/project layout or later migrate to the documented root/version? Install Web Build Support for the chosen editor before T02.

## 2026-11-02 — Planning — Claude Code
- Changed: Read the design PDF and ran the design interview with Julian and Edwin (3 rounds). Wrote GDD, TECH, ROADMAP, ASSET-PIPELINE, SETUP, DECISIONS, PLAYTEST, AGENTS.md, plus `.gitignore`, `.gitattributes` and `.mcp.json`.
- Verified by: checked the machine's tooling. Unity 6000.0.81f1 is installed with Mac support only. Web module **missing** (H01). Unity CLI beta.13 is present. Blender 5.1.2 has the MCP addon v1.8. git-lfs is installed. Unity's Web docs confirm there are no audio filters or mixer effects on Web.
- Known issues: no Unity project exists yet (T01).
- Questions for humans: see DECISIONS.md "Assumed by Claude". Override anything there.
