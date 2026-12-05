# CAN YOU HIT THAT? — Execution Plan (draft v0.1)

Source of truth for design: `GDD.md`. This file covers *how* we build it. Open questions are at the bottom — several of them change scope, so they should be answered before Phase 2.

---

## 0. Guiding decisions (proposed)

| Topic | Proposal | Why |
|---|---|---|
| Engine | Unity 6 LTS (6000.0.x), **URP** | Current LTS, good perf/visual balance for a small polished arena |
| Scripting backend | **Mono** for dev builds, IL2CPP for final if built on Windows | Linux editor can cross-build Windows only with Mono; IL2CPP Windows needs a Windows machine |
| Input | New **Input System**, reading `Mouse.current.delta` (raw counts, no smoothing/accel) | Required for the cm/360 match |
| Frame pacing | VSync off, uncapped / capped at monitor Hz, fixed exclusive fullscreen | Minimises input latency, timing jitter |
| Data | One `ChallengeDefinition` ScriptableObject per flick + `WeaponDefinition` SOs | GDD requires data-driven scenarios |
| Leaderboard | JSON file in `Application.persistentDataPath` (atomic write + backup) | Simplest offline option; SQLite is overkill for <10k rows |
| VCS | git + Git LFS (video, FBX, textures), Unity `.gitignore` | Repo is not under git yet |
| Tests | Unity Test Framework (EditMode) for sensitivity math + scoring | These are the two things that must be provably correct |

## 1. Architecture

```
GameFlow (state machine, single scene + additive UI)
 ├─ Boot → Attract/MainMenu → PlayerSetup (nickname + sens) → Calibration
 ├─ ChallengeManager ── for each of 6 ChallengeDefinitions:
 │     ReferenceClip → Transition → Setup → Countdown → Flick → Measure
 │     → (repeat once: Attempt 2) → AttemptResults
 └─ FinalResults → Leaderboard → back to Attract (kiosk loop)

Systems
 ├─ SensitivityService   DPI/sens/scoped mult → deg-per-count (hip & per-zoom)
 ├─ PlayerLook           applies raw counts → yaw/pitch, no Unity smoothing
 ├─ ScenarioController   places camera, weapon, target(s) from the definition; exact reset
 ├─ WeaponController     hip/scope state, FOV, fire, recoil-free single shot
 ├─ ShotResolver         raycast, hit-zone, angular deviation, input-event timestamp
 ├─ ScoringService       pure C# (unit-tested), 1000 pts/challenge
 ├─ ReferencePlayer      VideoPlayer or original "reconstructed" presentation
 ├─ SessionRecorder      per-attempt data (+ optional crosshair path for replay)
 └─ LeaderboardService   JSON persistence, ranking
```

Key data (per challenge): start yaw/pitch, camera position, weapon + zoom level, target prefab/position/hit-zone, target motion (path + speed, optional), activation delay, timing benchmarks (pro time / max time), difficulty, reference metadata (player, team, event, map, clip file).

## 2. Technical notes that need care

1. **Sensitivity match.** Hip: `deg/count = sens × 0.07`. Scoped: VALORANT also scales by zoom, so the GDD formula needs a zoom term — roughly `deg/count = sens × 0.07 × scopedMult / zoom` (exact scaling to be verified against the real game with a 360/flick test). Camera must use VALORANT's **103° horizontal FOV** (Unity uses vertical FOV → ~70.5° at 16:9), with scoped FOV derived from each weapon's zoom.
2. **Timing accuracy.** Use the Input System event timestamp of the click, not `Time.time` of the frame, and start the timer on the frame the target is actually presented. Report ms.
3. **Aim deviation.** Angle between camera forward and the vector to the target's centre (hit-zone centre, e.g. head), in degrees.
4. **Exact reset.** Attempt 2 re-applies the definition from scratch (no residual state, moving targets restart on the same timeline, RNG seeded).
5. **Session length.** 6 × (clip + 3s countdown + 2 attempts + results) must fit 2–3 min → clips ≤ ~6s, results screens ~3s or skippable, attempt 2 starts quickly.

## 3. Phases & milestones

### Phase 0 — Setup (½–1 day)
- Install Unity Hub + Unity 6 LTS with Windows Build Support (Mono); link Rider.
- Create project (URP), git + LFS, folder layout (`_Project/Scripts|Data|Prefabs|Scenes|Art|Audio|Video`), assembly definitions, test assembly.

### Phase 1 — Core feel prototype (greybox) — *the most important milestone*
- PlayerLook with raw input + SensitivityService (+ unit tests for formula, incl. the 800/0.4 → 40.8 cm example).
- Hip-fire + one scoped weapon, raycast shooting, a sphere/head target.
- One hard-coded flick; on-screen debug: deviation, ms, cm/360.
- **Exit criteria:** a VALORANT player confirms hip and scoped movement feel identical; measured timing is stable.

### Phase 2 — Data-driven challenge loop
- `ChallengeDefinition` / `WeaponDefinition` SOs, ScenarioController, ChallengeManager state machine, countdown, 2 attempts, exact reset.
- ScoringService (tested) + per-attempt results with comparison.
- Editor tooling: "capture current camera as start pose / place target" buttons to author scenarios quickly.

### Phase 3 — Full flow & UI
- Main menu, nickname entry, sensitivity setup + calibration test (e.g. "turn 360° by moving X cm" and a simple flick check), challenge HUD, results, final report (total, per-challenge, best flick, fastest hit, avg time, accuracy), local leaderboard.
- Kiosk loop: idle timeout → attract screen, fast reset for next player, settings remembered or cleared per player (TBD).

### Phase 4 — Content: the six flicks
- Pick 6 clips (mix: Operator/Outlaw, Vandal/Phantom, Sheriff/Guardian).
- For each: extract start angle, target angular offset/distance/size, motion, pro reaction time from footage (frame counting) → fill the definition.
- Reference presentation: licensed video clip, or original reconstruction (animated camera pan + overlay text) if footage isn't cleared.
- Tune timing benchmarks per challenge.

### Phase 5 — Art & audio pass
- Original "tactical aim lab" arena (modular kit, neutral palette, accent target colours), original weapon viewmodels (or licensed assets), crosshair, hit/miss VFX, gunshot & hit SFX, scene transitions, post-processing.

### Phase 6 — Hardening, build, playtest
- Windows 11 x64 build, exclusive fullscreen, perf target (e.g. ≥240 fps on event hardware), input-latency check.
- Leaderboard corruption safety, Alt+F4/escape handling for kiosk, crash recovery.
- 2–3 playtest rounds; tune session length, difficulty and scoring curves.

## 4. Proposed scoring formula (to confirm)

Per attempt, max 1000:
- **Execution (500):** hit = 500, miss = 0.
- **Speed (250):** `250 × clamp01((tMax − t) / (tMax − tPro))` — full points at or below the pro's time, 0 at `tMax` (per-challenge).
- **Precision (250):** `250 × clamp01(1 − deviation / devMax)`, `devMax` per challenge (e.g. scaled to target angular size).
- **Miss penalty:** on a miss, speed = 0 and precision halved (so a miss is capped at ~125).
- No shot before timeout (`tMax`) = 0. Shot before target activates = false start (0, or attempt restarts — TBD).

---

## 5. Decisions (2026-12-05)

- Event: Cloud9 × JetBrains hackathon (Devpost). Footage permission unknown → plan for a reconstructed reference presentation; clips are optional.
- No trademarked names: weapons are **Pistol / Rifle / Marksman / Light Sniper / Sniper**.
- Hit = **headshot only**; targets are **spheres** (head-sized, r = 0.12 m by default).
- Scoped challenges **start already scoped in**.
- Target is **visible during the countdown**; the view is locked on the pro's crosshair placement until GO (pure flick test).
- Kiosk hardware is **fixed** → DPI is a preset (`AimSettings.KioskDefaultDpi`), players enter sens + scoped multiplier; last values remembered.
- Scoring per §4 accepted for now. Attempt comparison = side-by-side numbers.
- Dev on Linux + Rider; a separate Windows machine for builds and on-hardware testing.
- Priority: **aim feel → flick recreation → abstract look**. Start simple; details later.

## 6. Status

**Phase 1 (core prototype) — code written, not yet run in Unity.**

Open the repo root as a Unity project (Unity Hub → Add → this folder → pick a Unity 6 LTS editor). Press Play in any scene; `GameRoot` builds everything from code.

| File | What it does |
|---|---|
| `Runtime/Core/SensitivityMath.cs` | deg/count, cm/360, zoomed FOV, horizontal → vertical FOV |
| `Runtime/Core/AimMath.cs` | double-precision deviation angle + analytic ray–sphere hit |
| `Runtime/Core/Scoring.cs` | 500/250/250 scoring |
| `Runtime/Core/Weapons.cs` | weapon classes + zoom (values to verify) |
| `Runtime/Data/ChallengeDefinition.cs` | ScriptableObject: start view, flick offset (deg), distance, strafe, timing benchmarks |
| `Runtime/Data/ChallengeLibrary.cs` | loads `Resources/Challenges`, else 6 placeholder flicks |
| `Runtime/Game/PlayerLook.cs` | raw-count look, 103° hFOV, zoom |
| `Runtime/Game/ChallengeRunner.cs` | state machine, event-timestamped shots, 2 attempts, exact reset |
| `Runtime/Game/Hud.cs` | IMGUI crosshair/scope/results/settings/calibration (throwaway UI) |
| `Runtime/Game/ArenaBuilder.cs` | abstract range from primitives |
| `Editor/ChallengeAuthoringMenu.cs` | menu: export default challenges to editable assets |
| `Tests/EditMode/CoreMathTests.cs` | sensitivity, aim and scoring tests |

Controls: mouse aim/shoot · Esc/Tab settings · C calibration (360° test, Z cycles zoom) · P practice (endless random flicks, Z cycles zoom, shows flick angle + expected cm) · R restart · F3 debug.

### Next
1. Run it on Windows; do the 360° calibration test vs. the real game (hip + each zoom). Confirm/correct the scoped formula and zoom values.
2. Feel check with a few players → tweak crosshair, timing windows.
3. Measure the 6 real flicks from footage → replace placeholder values (export to assets, edit in Inspector).
4. Then: reference presentation, proper UI, leaderboard, art pass.
