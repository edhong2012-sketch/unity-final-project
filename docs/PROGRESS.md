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

## 2026-11-23 — T04 Player controller — Codex
- Changed in `25da34a`: split player movement, look, and input routing into PlayerMotor, PlayerLook, and PlayerInputRouter. GameControls now drives movement and the existing weapon inputs. The rebuilt sandbox has marked sprint distances, low cover, two low-clearance corridors, stairs, and a pause-menu head-bob toggle. Sprinting uses only the time remaining in the stamina bar, including on the final frame. After exhaustion, release Shift or break forward movement to sprint again.
- Verified by: pulled the current branch (already up to date), compiled with zero errors or warnings, ran both existing validators, and passed 44/44 EditMode tests. Scripted Play mode checks covered all stance speeds and transitions, headroom, stairs, wall-limited lean, firing lockout while going prone, a 2.50 m dive costing 20% stamina, and 100.00 m in 20 seconds using one full stamina bar. Simulated mouse and keyboard input covered the menu, existing weapon controls, Esc, time freeze/resume and cursor unlock. Inspected pause and active Game view captures, confirmed advancing frames, stopped Play mode and checked a clean final console.
- Known issues: Web Build Support is missing for 6000.6.7f1, as confirmed by the Editor. Browser pointer lock and standalone Mac/Web builds are pending H01/T02. The GitHub push dry run found no usable HTTPS credential. Automatic approval review blocked the actual push because it could not verify that the configured repository was an authorized destination for the project contents.
- Questions for humans: confirm which Unity editor version should receive Web Build Support (existing 6000.6.7f1 or planned 6000.0.81f1).
- Next step: finish H01 and T02 to verify pointer-lock loss in Chrome and Safari. T05 is the next controller-independent roadmap task, with platform verification gated by the build pipeline. Restore GitHub push access and publish the local commits.

## 2026-11-09 — D03 Session Git synchronization policy — Codex
- Changed: recorded Edwin's standing authorization in both AGENTS.md files: pull at every session start, then commit and push at every session end, including documentation-only and incomplete work. Replaced the previous ask-before-push rule; retain task-only commits and preserve unrelated changes. Recorded D03 completion in ROADMAP.
- Verified by: `git pull --ff-only` reported already up to date; reviewed the instruction changes and ran `git diff --check`. Documentation-only session; no Unity tests or builds required or run. Commit and push results are reported in the session reply.
- Known issues: initial sandboxed pull could not write FETCH_HEAD; retry with elevated access succeeded. Session changes were committed, but `git push origin main` failed with `could not read Username for 'https://github.com': Device not configured`. Git uses osxkeychain and the GitHub CLI is unavailable; authenticated push remains blocked. Existing gameplay/build limitations remain unchanged.
- Questions for humans: none.
- Next step: restore GitHub HTTPS credentials and push main, then follow this synchronization policy in subsequent sessions; T04 remains the next eligible production controller task.

## 2026-11-09 — T03 Core movement rules — Codex
- Changed: extracted stamina, aim endurance and stance rules into Unity-independent MovementRules.cs behind IMovementBalance, implemented by the existing GameBalance asset. Added GDD weight thresholds and capped speed/sprint-duration penalties, strict forward-only sprint eligibility, ADS speed priority and nonpositive-time guards. Kept prototype runtime integration; actual inventory weight routing remains T12. Added 31 movement test cases alongside the existing 11. Updated roadmap, TECH, README and agent implementation paths.
- Verified by: 42/42 EditMode tests passed this session; final recompile up to date with zero errors/warnings; Validate Foundation and Validate FPS Sandbox passed. Play-mode frames advanced 11336 → 11468; prototype initialized with full stamina and standing stance; inspected the start-screen capture at My project/Builds/Verification/T03-movement.png. Runtime console had zero errors/warnings; exited Play mode. CLI updated from beta.13 to beta.17 per the Unity skill, with no editor/package changes. git diff --check passed.
- Known issues: no new human movement playtest or Mac/Web build. H01/T02 remain blocked by missing Web Build Support and the pending editor-version decision. T08 full item validator does not exist yet. Initial recompile request lost its connection during reload; reconnected successfully and final compilation was clean. Screenshot command wrote under Assets/Builds; moved this session's capture into ignored Builds and removed its temporary import metadata.
- Questions for humans: unchanged editor-version/module installation decision from prior sessions; no new design questions.
- Next step: T04 production player controller/input routing is now eligible. H01 resolution is still needed for T02 and browser verification.

## 2026-11-09 — D02 Session documentation policy and T01 handoff — Codex
- Changed: made documentation updates mandatory before the final reply in every work session, including documentation-only, incomplete and blocked sessions. Added the rule to both AGENTS.md files and recorded D02 in ROADMAP. T01 and prototype integration were committed on main as `6b435e8` (`T01: bootstrap foundation and integrate FPS prototype`); README, TECH, SETUP, ROADMAP and ASSET-LOG were updated in that commit.
- Verified by: reviewed the committed T01 handoff and current agent instructions; checked this documentation diff for whitespace errors. No Unity compile, tests, play mode or standalone builds were run in this documentation-only session. The preceding implementation session passed 11/11 EditMode tests, both validators, clean compilation and runtime console, with advancing Play-mode frames and inspected quality-preset screenshots.
- Known issues: no Mac/Web standalone build has been verified; Web Build Support is missing. Scene flow and the production input router remain unfinished. The existing nested project/editor version remains a recorded deviation, not an approved permanent migration. Nothing has been pushed.
- Questions for humans: retain or migrate the existing editor/project layout before choosing the editor for Web Build Support installation.
- Next step: resolve H01 and implement T02's Mac/Web build pipeline; T03 Core movement work is also eligible now that T01 is complete.

## 2026-11-09 — T01 Foundation + P01 integration — Codex
- Changed: integrated the existing uncommitted prototype into main (no separate prototype branch existed). Added Tools > Project > Bootstrap Foundation / Validate Foundation, required folders and PlayMode asmdef, four missing empty scenes while preserving Sandbox_Combat, GameControls with all GDD §3.4 bindings (23 actions), three URP Forward renderer/pipeline assets and matching quality levels. Enabled Force Text, Visible Meta Files and Input System only; Web defaults to Low and Standalone to High. Added approved AI Navigation 2.0.16 and ProBuilder 6.1.4 through Package Manager; pinned already resolved Newtonsoft JSON 3.2.1 and Test Framework 1.4.6 as direct dependencies. Fixed obsolete prototype validator calls and ignored generated .slnx files.
- Verified by: fresh compilation with 0 errors / 0 warnings; foundation builder ran twice successfully without replacing sandbox scene work; foundation package/asset validation and prototype validation passed; 11/11 EditMode tests passed; Play-mode frame wait advanced 12360 → 12500; inspected Mac_High, Web_Low and Web_Medium captures in My project/Builds/Verification/T01-*.png; clean runtime console. Web presets were inspected in the editor, not in a browser. Git LFS 3.8.1 is available via GitHub Desktop's bundled git-core directory; binary tracking is preserved.
- Known issues: Web support remains absent and no standalone build was made; H01/T02 remain outstanding. Boot/MainMenu/Hospital/Sandbox_AI are empty foundation scenes. GameControls is ready for the T04 input router; the existing prototype still reads Input System devices directly. Full item validation is pending T08. CLI self-update check could not resolve its CDN from the sandbox; existing CLI was used.
- Questions for humans: the original planned engine/root layout decision remains open. Existing 6000.6.7f1 and My project/ were retained without migration. The unrelated modified design PDF was excluded from the task commit.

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
