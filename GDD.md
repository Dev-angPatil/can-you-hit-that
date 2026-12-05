# CAN YOU HIT THAT?
## Game Design Document (GDD) — Version 1.0

**Genre:** Competitive FPS / Aim Challenge  
**Platform:** Windows 11 (64-bit)  
**Engine:** Unity 3D  
**Language:** C#  
**IDE:** JetBrains Rider  
**Players:** Single-player  
**Session duration:** Approximately 2–3 minutes  
**Core concept:** Recreate iconic professional VALORANT flicks and compete for the highest score.

---

# 1. Game Overview

Can You Hit That? is a short, competitive first-person shooting challenge inspired by iconic moments from professional VALORANT esports matches.

Players are presented with six handpicked flicks from VCT matches. Each challenge recreates the professional player's starting viewpoint, crosshair placement, weapon and target position.

Players watch the reference clip, enter the recreated scenario and attempt to execute the same flick.

The game measures their reaction-to-shot time, aim precision and shot execution.

**Core hook:**

"You've watched the pros hit these shots. Now can you?"

# 2. Core Gameplay Loop

The game consists of six consecutive challenges.

Each challenge follows this sequence:

1. **Reference Clip:** Show the selected professional VCT moment.
2. **Scene Transition:** Transition into the recreated playable scenario.
3. **Setup:** Position the player's camera, crosshair, weapon and target according to the reference.
4. **Countdown:** Display 3, 2, 1.
5. **Flick Challenge:** The target becomes active and the player must reproduce the flick.
6. **Measurement:** Record the time taken to shoot, aim deviation and hit result.
7. **Second Attempt:** Reset the exact scenario and give the player one more attempt.
8. **Results:** Display both attempts and the higher score.
9. **Next Challenge:** Continue to the next professional moment.

After completing all six challenges, display the final performance report and leaderboard.

# 3. Challenge Structure

There will be six curated challenges selected by the developer.

The challenges will feature a mixture of weapons, including:

- Operator and Outlaw
- Vandal and Phantom
- Sheriff and Guardian

Each challenge will be based on one recognisable professional flick.

The challenge configuration must recreate:

- Starting camera position and viewing direction
- Initial crosshair position
- Target position and size
- Weapon type and relevant scope settings
- Target movement, where applicable
- Original scene orientation and approximate viewing conditions

For the initial version, prioritize scenarios with a clear, reproducible starting viewpoint and one identifiable focal shot.

Each challenge should have its own difficulty rating and reference information.

# 4. Sensitivity Calibration

A central feature of the game is allowing players to use settings corresponding to their actual VALORANT configuration.

Before starting, the player enters:

- Mouse DPI
- VALORANT in-game sensitivity
- Scoped sensitivity multiplier, where applicable

The game calculates an equivalent mouse rotation sensitivity using physical mouse distance per 360-degree turn (cm/360).

### Sensitivity Conversion Formula

VALORANT uses a yaw value of approximately **0.07 degrees per mouse count**.

- **Degrees per count:** `degPerCount = sens × 0.07`
- **Counts per 360°:** `counts360 = 360 / (sens × 0.07)`
- **cm/360:** `cm360 = 360 / (DPI × sens × 0.07) × 2.54`

In-game, each raw mouse delta (in counts) is converted to rotation as `rotationDegrees = mouseDeltaCounts × sens × 0.07`, so the same physical hand movement produces the same turn as in VALORANT.

**Example:** 800 DPI at 0.4 sensitivity → 360 / (800 × 0.4 × 0.07) × 2.54 ≈ **40.8 cm/360**.

For scoped weapons, multiply the sensitivity by the scoped sensitivity multiplier and account for the weapon's zoom level.

A calibration screen should allow players to validate their settings before beginning.

The implementation should use raw mouse movement and account for relevant weapon zoom settings rather than copying the numerical sensitivity value directly.

The objective is to make the flick movement feel as close as technically practical to the player's familiar VALORANT setup.

# 5. Scoring System

Each challenge is scored out of 1,000 points.

Three primary metrics contribute to the score:

| Metric | Weight |
|---|---:|
| Successful shot execution | 50% |
| Time to shoot | 25% |
| Aim precision | 25% |

**Time to shoot:** Time between target activation and the player's shot.

**Aim precision:** Angular deviation between the crosshair and target centre when the shot is fired.

**Shot execution:** Whether the shot successfully connects with the target.

Misses receive a substantial scoring penalty.

The speed score should use challenge-specific timing benchmarks so that different flick distances and target conditions remain reasonably comparable.

### Attempts

Each challenge allows exactly two attempts.

- Both attempts are recorded.
- The higher-scoring attempt counts toward the final result.
- The player can compare both attempts.
- The second attempt begins from the identical initial scenario.

### Final Score

Six challenges × 1,000 points = 6,000 maximum points.

The final result includes the total score, individual challenge scores, average time to shoot, accuracy and completion statistics.

# 6. Visual Design

### Art Direction: Tactical Aim Laboratory

The game will use an original 3D aim-training environment inspired by the architectural style and atmosphere of tactical FPS training maps.

Visual characteristics:

- Clean, modern training arena
- Industrial and tactical architectural elements
- Neutral environment colours
- Distinctive target colours and hit indicators
- Clear crosshair visibility
- Minimal HUD
- Smooth camera transitions and shooting effects

The environment should resemble a familiar competitive FPS training facility without reproducing VALORANT maps, assets, characters or proprietary UI.

The aim is to make the shooting experience feel familiar while retaining an independent visual identity.

# 7. User Interface

### Main Menu
- Game title and branding
- Start challenge
- Sensitivity settings
- Local leaderboard

### Sensitivity Setup
- DPI input
- VALORANT sensitivity input
- Scoped sensitivity input
- Calibration test
- Start button

### Challenge Screen
- Challenge number (1–6)
- Reference clip
- Weapon information
- Countdown
- Crosshair and target
- Minimal gameplay indicators

### Results Screen
- Time to shoot
- Aim deviation
- Hit or miss
- Score
- Attempt comparison

### Final Results
- Total score out of 6,000
- Performance across all six challenges
- Best flick
- Fastest successful shot
- Local leaderboard ranking

# 8. Leaderboard

The game will use a locally stored leaderboard.

Features:

- Player nickname
- Total score
- Best individual challenge score
- Average time to shoot
- Completion date

The leaderboard must work without an internet connection.

The game should support an event-kiosk experience where a new player can start immediately after the previous player finishes.

# 9. Technical Architecture

| Component | Proposed technology |
|---|---|
| Game engine | Unity 3D |
| Programming language | C# |
| Development environment | JetBrains Rider |
| Input processing | Unity Input System / raw mouse input |
| Shooting | Camera-based raycasting |
| Target detection | Colliders and hit registration |
| Scenario configuration | ScriptableObjects |
| Local leaderboard | JSON or SQLite |
| Deployment | Windows 11 x64 build |

### Suggested Core Systems

1. **Challenge Manager:** Loads the six scenarios and controls progression.
2. **Scenario Controller:** Configures the initial camera, crosshair and target position.
3. **Input Manager:** Handles mouse input, sensitivity and shooting.
4. **Scoring System:** Calculates speed, precision and execution scores.
5. **Replay / Comparison System:** Displays professional reference and player attempt.
6. **Leaderboard Manager:** Stores and retrieves local results.

Each challenge should be data-driven so that new scenarios can be added without rewriting the main gameplay logic.

# 10. Development Scope

### Essential MVP Features

- One original 3D aim-training environment
- Six curated challenge scenarios
- Mixed weapon configurations
- Reference-to-game transitions
- Countdown and target activation
- Two attempts per challenge
- Mouse sensitivity calibration
- Shot timing measurement
- Aim deviation calculation
- Hit registration
- Combined scoring system
- Final results screen
- Offline local leaderboard

### Explicitly Out of Scope

- Multiplayer
- Online matchmaking
- Global leaderboard
- User accounts
- Large explorable environments
- Character selection
- Weapon customization systems
- Complex AI opponents

The focus is on making six carefully reconstructed flick challenges extremely satisfying and accurate.

# 11. Important Content and Licensing Considerations

Actual VCT footage and third-party game assets must only be incorporated where the required permissions or organizer-approved usage rights are established.

The playable environment, targets, weapons, UI and other game assets should be independently created or appropriately licensed.

If permission to include original footage is unavailable, the project should use an original reference presentation and reconstructed scenario instead.

The project should not imply official endorsement or affiliation with Riot Games or VALORANT.

# 12. Definition of Success

The finished game should satisfy these requirements:

- A new player can understand the objective within seconds.
- A complete six-challenge session takes approximately 2–3 minutes.
- All six scenarios are reproducible and consistently reset.
- Mouse sensitivity is calibrated and validated.
- Shot timing and aim precision are measured consistently.
- Players can compare their two attempts.
- Scores are saved locally.
- The game works offline on a standard Windows PC.
- The experience is visually polished and immediately replayable.

---

## Final Product Vision

**CAN YOU HIT THAT?**

Six iconic professional flicks.

Twelve attempts.

One final score.

Can you recreate the shots that made the pros famous?
