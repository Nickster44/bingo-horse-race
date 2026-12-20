# Bingo Horse Race — AI Development Brief

**Revision:** 0.4 — December 19, 2026
**Status:** The owner confirmed the 15-horse scoring rule on December 19. Presentation and live integration remain provisional.

## 1. Mission

Build a real-time, cinematic 3D horse race visualization for a bingo hall. The audience should feel as though it is watching a televised horse race, rather than a progress bar with horse graphics. The application is a read-only presentation of externally determined bingo results, not a betting system or independent game of chance.

Act as a game technical director, graphics programmer, and software architect. Challenge the suggested implementation where a better approach exists. Preserve the mandatory requirements, explain tradeoffs, and keep uncertain choices configurable. Prioritize a working race and camera prototype before investing in final artwork.

## 2. Mandatory requirements

- Fifteen numbered horses represent columns 1–15. The five rows are B (1–15), I (16–30), N (31–45), G (46–60) and O (61–75).
- Ball n advances horse 1 + ((n − 1) mod 15). Horse h wins when h, h+15, h+30, h+45 and h+60 have all been called in the same race, in any order. Horse 1 needs 1, 16, 31, 46, 61. Horse 15 needs 15, 30, 45, 60, 75. The first completed column locks the result.
- Receive current ball information through a local network socket using an existing proprietary protocol. Protocol details will be supplied later. Do not invent its wire format.
- 16:9 presentation, fullscreen, resolution-independent; default internal target is 1920×1080; 4K output may be upscaled.
- Horses continuously gallop around a plausible oval track, generally remaining in a recognizable pack. Zero/one-ball horses tend toward the rear; four-ball horses tend toward the front.
- The fifth ball determines the winner irrevocably. The winning horse must visibly cross a finish line on a straight. Either straight may serve as the finish location.
- The visual race must never determine or change the actual winner. No runtime AI service or internet connection should be required for normal operation.

### Offline rough draft contract

Launch a Windows player offline and watch a full synthetic race without editor setup. Mark the display DEMO. Start moving immediately, show 15 numbered runners and the latest accepted ball, display the winning number on the first rendered frame after lock and hold the result for five seconds after crossing. Cycle winners on explicit simulated resets.

| Input or condition | Expected behavior |
|---|---|
| New simulated race ID | Clear calls, lock, gate and result together. Ignore repeated resets for the current ID. |
| Ordered calls in one tick | Process in source order before moving. Reject out-of-range, stale and duplicate calls without changing the display. |
| Four in every column | All 60 calls can stand indefinitely. The next distinct valid ball locks exactly one winner. |
| Loss or unknown order before lock | Mark input uncertain and suspend scoring until trusted recovery. Never break a tie by lane or animation. |
| Fifth distinct call | Freeze counts and latest accepted ball. Keep the result visible even if a safe gate is delayed. |
| Reset mid-finish | Cancel pending shots and crossing callbacks from the previous race. |

Use ordered input, 60 Hz simulation and independent display refresh. Log scenario, seed, lock tick, gate distance, nose crossing times and shot changes. A half-lap longer than 12 seconds at cruise can already exceed the desired delay before adding approach time. Measure lock-to-crossing delay over the whole lap before committing to gate spacing.

## 3. Recommended platform and AI workflow

Start with **Unity 6 LTS, C#, Universal Render Pipeline (URP), Cinemachine, and Blender**. Unity is the preferred candidate because its camera tooling, animation ecosystem, asset availability, and agent/editor integration address the most difficult parts of this project. Use a stable supported package combination and pin versions after a prototype.

| Candidate | Strength | Limitation |
|---|---|---|
| Unity 6 LTS | Cinemachine, animation tooling, C#, broad asset ecosystem, CLI/editor agent workflows | Licensing eligibility must be checked; more editor overhead than Godot |
| Godot 4 stable | Open source, text scenes, direct socket support, excellent agent-editable files | More custom cinematic camera and animation work |
| Unreal Engine 5 | High-end lighting, Sequencer, cinematic tooling and emerging editor agent integration | Higher hardware and development complexity |
| Three.js / Babylon.js | Browser deployment, TypeScript, easy automated visual testing | More custom camera, asset and raw socket bridge work |

Use an AI coding agent with repository access, terminal execution, and, where supported, editor control through CLI or MCP. Have it create scenes, run builds, inspect logs, capture screenshots, and iteratively correct defects. Use Git and small reviewable commits. Editor integrations are optional; do not make them runtime dependencies. Review third-party tool permissions and licenses.

### Agent-first engine selection

Unity remains the provisional first choice, with Godot as a serious lightweight alternative. Unity now documents an official CLI, MCP mode and coding-agent plugins for Codex and Claude Code. Godot has text-based scenes and third-party MCP integrations capable of scene editing, runtime screenshots and headless checks. Do not choose Unreal solely for graphical fidelity. The final choice should be based on a short, measured prototype, not engine reputation.

Require the agent to demonstrate a complete edit → run → inspect screenshot/log → fix → test → export loop. Keep camera logic, race state, quality settings and procedural scene construction in version-controlled source. Provide reproducible CLI commands, an AGENTS.md, deterministic sample races and screenshot capture hooks. Avoid requiring manual editor clicks for routine changes. Use local editor integration only during development; ship no agent or AI dependencies. Verify stable engine and plugin versions and licensing before committing.

### Runtime efficiency (mandatory)

The host PC has a dedicated GPU but also drives multiple monitor outputs and other workloads. Treat GPU headroom as a primary constraint. Render a single audience view; if identical output is required on multiple TVs, prefer existing display mirroring/distribution rather than independent 3D render instances where practical. Use one active rendering camera; inactive virtual camera rigs must not render additional views.

- Default to 1920×1080 internal resolution, 60 FPS cap, with selectable 30 FPS and 1280×720 fallback. Scale to the selected 16:9 output; native 4K rendering is optional, not a requirement.
- Use URP forward rendering or Godot Mobile/Compatibility as appropriate. Avoid ray tracing, expensive global illumination, volumetric effects, real-time reflections and heavy postprocessing. Prefer baked/static environment lighting, one main light, limited shadow distance, simple materials and instanced scenery.
- Use 15 shared-rig horse/jockey instances with material variants, LODs and modest texture sizes. Use spline-driven kinematic motion rather than full rigid-body simulation. Limit dust and crowd animation; no individual simulated spectators.
- Provide configurable resolution scale, shadows, anti-aliasing, particles and frame cap. Avoid per-frame allocations and synchronous network I/O. Keep state processing independent of rendering speed.
- Profile the packaged release on the actual host with all normal displays and applications active. Record CPU/GPU frame times, GPU utilization, VRAM, memory, dropped frames and impact on existing applications. Initial engineering target: 60 FPS with 95th-percentile frame time below 16.7 ms and approximately 30% GPU headroom under representative concurrent load; revise after hardware measurements. A stable 30 FPS mode is preferable to interfering with bingo operations. Do not claim these targets are validated.

## 4. Race simulation: separate truth from presentation

Maintain three independent layers:

1. **Authoritative state:** unique called balls, 15 column counts, race identity, winner, input health.
2. **Presentation simulation:** continuous distance, lane, velocity, acceleration, animation phase and visual offsets for each horse.
3. **Broadcast director:** camera selection, framing, finish scheduling, graphics overlays and replay.

The simulation should run on a fixed timestep and interpolate rendering. Store distance along the track as an unwrapped scalar `s`; evaluate the closed track spline at `s mod L`, where `L` is track length. Use arc-length sampling, tangent orientation, and lateral offsets for lanes. Do not sort horses by wrapped spline position near the lap boundary.

### Suggested pack model (tunable, not mandatory)

For each horse i:

```text
c_i = number of unique called balls in its column
s_pack = continuously advancing reference distance
c_max = maximum active column count
s_target_i = s_pack - gap_per_ball * (c_max - c_i) + noise_i + tie_offset_i
v_target_i = clamp(v_pack + Kp*(s_target_i - s_i), v_min, v_max)
```

Smooth velocity with acceleration and jerk limits; integrate distance forward. Noise should be low-frequency, bounded, seeded per race, and independent of the winner. Avoid frame-by-frame random jitter. Suggested initial tuning: 2–4 m per ball, ±0.5–1 m visual variation, 12–16 m/s nominal gallop, 2–5 seconds to settle after a call. These are illustrative starting values, not validated horse biomechanics.

Equal-count horses may exchange visual positions. Different-count horses may briefly overlap or challenge during transitions, but sustained inversions should be limited. A four-ball horse should appear close to the lead, not necessarily several lengths ahead. Focus on the front group. Trailing horses may leave the shot. Keep simulating them and frame rapid challengers as they close. Use separate lanes or controlled lateral movement to avoid intersecting meshes; begin with fixed lanes and add passing behavior later. Match animation playback to ground speed and test for hoof sliding.

Between calls, maintain believable motion indefinitely without drifting apart, stopping, or crossing a meaningful active finish line. No horse can win from visual progress alone. Avoid repeatedly showing a scoreboard leader as though it has already won.

## 5. Dynamic finish system — highest technical priority

### Recommended strategy: two candidate finish zones

Author two straight sections with predefined safe finish gates, camera anchors, and approach distances. During normal racing neither gate is presented as an active finish. Use neutral track markings and avoid a permanently prominent finish banner. On the winning ball, lock the winner immediately, then select a reachable gate ahead of the pack. Activate its presentation through a camera cut, broadcast graphic, or previously unobtrusive track-side signage. Do not visibly teleport a line or horses.

Evaluate each candidate using unwrapped distance, current velocity, remaining approach length, curvature, camera visibility, and feasible acceleration. Select the earliest gate for which the winner can arrive first with a readable finish. If the nearest gate is too close, use the next gate or lap. Use a bounded, configurable finish duration; initial goal 4–12 seconds when feasible, with longer fallback permitted rather than an impossible maneuver.

### Offline gate experiment

Use two possible placements on each 80 m straight, at 20 m and 60 m. Only the chosen stripe appears. Simulate a copy of the locked pack and check nose positions at the interpolated crossing. Take the first placement with at least four seconds of approach and a 1.3 m winning margin. The prototype checks physical feasibility and tests projected finish order for every scripted winner. See [the gate sweep](WORK_PLAN.md) before changing the spacing or cruise speed.

### Finish choreography

- Immediately acknowledge the fifth ball in the overlay (winner confirmed; finish animation pending).
- Snapshot current positions and velocities; plan smooth trajectories from those states.
- Allow the winner to accelerate or maintain speed and competitors to ease slightly, without reversing or freezing.
- Ensure no losing horse crosses the selected gate before the winner. Check continuous crossing times, not merely final positions. Account for the horse's nose rather than only its root transform.
- Choose a feasible finish margin (initially 0.5–2 horse lengths, configurable); use a dramatic close finish only when consistent with the presentation.
- Blend into a side-on finish camera; trigger victory graphics on crossing, then decelerate naturally or cut to a replay/celebration.
- Ignore later calls for winner selection until a valid reset; continue logging as appropriate.

If fixed gates produce excessive delays, prototype a **virtual finish gate** chosen from a continuous interval on either straight, revealed only after a cut. Alternative: broadcast-style editorial cut to a separately staged finish segment, preserving horse order, apparent motion, lighting and screen direction. Never silently rewrite authoritative results. Prefer continuous physical motion over a hidden scene reset when feasible.

## 6. Cinematic camera director

Implement a shot state machine rather than a single camera rigidly attached to the leader. Unity Cinemachine is a candidate for damping, target groups, spline/dolly motion, blends and composition; custom logic should decide when and where to shoot.

| Shot | Purpose | Suggested behavior |
|---|---|---|
| Establishing wide | Show the field and environment | Start, reset, occasional long idle |
| Side tracking | Primary race view | Frame the leaders and their nearest challengers |
| Three-quarter tracking | Depth and speed | Show leader plus challengers |
| Elevated curve | Maintain visibility around bends | Smooth orbit or authored rail |
| Finish approach | Build anticipation | Frame winner and selected gate |
| Finish line | Unambiguous result | Fixed or gently tracking side-on camera |
| Victory / replay | Celebrate confirmed result | Optional slow motion or replay label |

Use a weighted pack target (leader plus centroid), predicted forward position, and group bounds to control camera aim and distance. Apply damping to position, rotation and focal length. Use leader hysteresis and minimum shot dwell (initially 4–8 seconds) to prevent camera thrashing when the lead changes. Maintain screen direction across cuts where possible; use an establishing shot before crossing the action axis. Avoid occlusion by rails, horses and scenery. Never let a close-up hide the race result.

Use blends for compatible shots; use deliberate hard cuts when blending would travel through scenery or create disorienting motion. Prevalidate camera paths and clipping. During finish mode, override ordinary shot selection and synchronize the camera with predicted crossing time. Include a debug view showing shot, target, gate, lead horse and trajectory.

### Distance-first broadcast composition

The TVs will be viewed from a distance. Camera composition takes priority over environmental spectacle. Default to a medium side-tracking or slightly elevated three-quarter shot with the compact pack occupying roughly 65–85% of screen width and horse/jockey silhouettes approximately 20–35% of screen height where feasible. These are provisional framing targets, not rigid rules. Use a moderate telephoto-like perspective to reduce distracting perspective distortion; separate numbered contenders and allow distant trailers offscreen. Keep the leader and nearest challengers visible, with generous lead room. Avoid frequent aerial shots, extreme close-ups, shaky camera, excessive motion blur and rapid zooms. Use cuts to preserve composition when a continuous blend would be poor. During the finish, prioritize a clearly visible winner, challengers and line over dramatic angles. Evaluate screenshots at reduced size and on the actual TV from the farthest intended viewing location.

## 7. Visual direction and asset production

Proposed style: semi-realistic sports broadcast, recognizable thoroughbred anatomy, jockeys in distinct colored silks, natural daylight, groomed dirt or turf track, white rails, grandstand and distant trees. Aim for polished semi-realistic sports-game graphics, not photorealism. Favor clean silhouettes, simplified background geometry, strong tonal separation, saturated jockey silks and restrained detail. Avoid cartoon proportions, excessive bloom, clutter, or unreadable overlays. Use large high-contrast labels and test them at distance; initial overlay text target 48–64 px at 1080p, subject to viewing tests. Use color plus large horse numbers 1–15; do not rely on color alone.

### AI-assisted asset pipeline

- Generate concept images for the horse/jockey, track environment, broadcast framing and finish composition. Treat these as art references, not production meshes.
- Prefer a licensed, already-rigged horse with a convincing gallop cycle. Verify quadruped skeleton, loop continuity, UVs, materials, scale, root motion and commercial/public-display rights before purchase.
- Use Blender for mesh cleanup, material variants, animation retargeting and export. AI-assisted Blender scripting can generate rails, track geometry, stands and props from parametric definitions.
- Evaluate image-to-3D services such as Meshy or Tripo for static props or prototype meshes. Do not assume generated horse topology or automatic rigging will support realistic quadruped animation; test before committing.
- Generate or source seamless PBR dirt, grass and other materials. Use instancing for repeated scenery, baked lighting where useful, and LODs for distant objects.
- Reuse a common horse rig with 15 coat/silk variations, independent gait phase and subtle motion variation. Jockey animation should remain synchronized with the horse.

### Optional reference package (not yet generated)

| File | Concept brief |
|---|---|
| `references/01_broadcast_view.png` | 16:9 side-on tracking shot, leaders from a field of 15 numbered horses, daylight, visible track rails and grandstand, broadcast composition |
| `references/02_horse_design.png` | Side and three-quarter thoroughbred/jockey concept, anatomically plausible, distinct silk colors, neutral lighting |
| `references/03_track_environment.png` | Elevated view of an oval racetrack with two long straights, grandstand and unobstructed camera sightlines |
| `references/04_finish_view.png` | 16:9 side-on finish-line composition, winner narrowly ahead, readable finish marker and room for result overlay |

These are optional future image-generation prompts. They do not prescribe exact geometry, branding, horse colors or final UI. Do not claim the images exist until supplied.

## 8. Network and state integration

Define an input adapter interface independent of the rendering engine. Initial implementation should use a simulator and recorded-event playback. Later implement the proprietary decoder when packet examples and transport details are available.

Proposed internal events (not the wire protocol): `BallCalled(number)`, `RaceReset(race_id)`, `StateSnapshot(called_balls, race_id)` and `ConnectionStatus(status)`. Only implement reset/snapshot from the live feed if the protocol actually supports them; otherwise provide operator controls or a separate trusted source.

Validate range 1–75; deduplicate by race and ball; serialize state updates; preserve authoritative ordering. Do not infer a reset from silence or a repeated ball. If only the latest ball is available, missed calls may be unrecoverable; expose this limitation and provide a reconciliation workflow. If ordering is ambiguous near a winning call, flag it rather than inventing a winner. Keep network I/O off the render thread and use a bounded event queue. Log timestamps, raw packets where appropriate, decoded events and state transitions. Provide connection loss indication and avoid declaring results from incomplete data.

State machine: `Idle → Racing → WinnerLocked → FinishSequence → Results → Idle`. A reset during a finish requires explicit handling. Simulator must support manual balls, scripted sequences, bursts, duplicates, loss and resets.

## 9. Audience and operator experience

Audience display: race view, 15 numbered progress cells with five marks each, latest ball, leader identification, and winner banner. Make text legible at viewing distance; avoid unnecessary menus. Proposed operator controls: start/reset, manual test input, connection status, fullscreen, display selection, pause presentation, and logs. Test mode must be unmistakable and isolated from live operation. Keep live winner calculation active if presentation is paused, or explicitly disallow pause during a live race.

## 10. Development milestones and acceptance tests

1. **Technical spike:** select engine, build spline track, 15 placeholder horses, simulator, debug UI. Demonstrate stable pack behavior and both finish gates.
2. **Camera/finish vertical slice:** implement director, finish feasibility planner and result overlay. Capture videos of representative races; refine timing before final art.
3. **Asset integration:** rigged horses, jockeys, animation, environment, lighting, audio (optional). Verify performance and licenses.
4. **Live integration:** decode supplied protocol, test against recorded packets, validate recovery and operator controls.
5. **Deployment:** packaged Windows build (proposed), configuration file, startup instructions, offline operation, diagnostics and source repository.

Acceptance tests:
- Every column wins correctly in scripted and randomized sequences; duplicate/invalid calls never increment counts.
- Finish triggered at multiple points on both straights and both curves, including immediately before/after a gate and at lap wrap. Winner crosses first in every valid scenario.
- No winner before five balls; no later event changes a locked winner. Missing or ambiguous input is surfaced.
- Pack remains coherent during long pauses, rapid calls and repeated lead changes; no backward movement, mesh collisions or obvious teleportation.
- Camera avoids rapid switching, clipping and loss of important subjects; finish remains readable.
- Target 60 FPS at 1080p with all existing monitor workloads active; test 30 FPS and reduced-resolution fallback, record frame-time percentiles and resource headroom, and run an extended soak test. Verify readability at actual TV viewing distance.
- Replay identical input and random seed to reproduce simulation decisions; do not require pixel-identical rendering across hardware.

## 11. Open decisions for owner review

- [ ] Confirm live reset and ordering semantics. The board mapping is confirmed.
- [ ] Supply network transport (TCP/UDP), IP/port, sample packets, byte layout, event cadence and any sequence/reset/snapshot fields.
- [ ] Confirm display PC OS, CPU, GPU model/VRAM, RAM, resolution, viewing distance, monitor count, existing applications and whether outputs mirror.
- [ ] Choose preferred art realism, track surface, lighting, jockey colors, branding and audio.
- [ ] Set asset budget and verify engine/asset licensing eligibility.
- [ ] Agree acceptable delay between winning call and visual finish; decide whether both finish zones or virtual gates are acceptable.
- [ ] Decide how long results remain and whether replay is wanted.
- [ ] Decide operator interface location and whether the race starts automatically or manually.

## 12. Instructions to the implementing AI

First return a concise architecture decision, identify assumptions, and propose a small prototype that can prove the camera and finish system. Do not block the prototype on the proprietary protocol or final artwork. Use placeholders and a mock input adapter. Explain any departure from this brief. Keep tuning parameters externalized and document them. Provide runnable source, setup instructions, automated state/finish tests, and visual evidence from actual runs when tools permit. Do not claim a build or visual test was performed if it was not. Ask for missing information only when it materially blocks the next milestone. Do not add wagering, payouts or unrelated features.

## 13. Technical references to verify during implementation

- Unity: https://unity.com/ ; Cinemachine: https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/index.html
- Godot: https://godotengine.org/ ; documentation: https://docs.godotengine.org/
- Unreal: https://www.unrealengine.com/ ; Blender: https://www.blender.org/
- Asset sources: https://assetstore.unity.com/ ; https://www.fab.com/ ; https://polyhaven.com/
- AI asset candidates: https://www.meshy.ai/ ; https://www.tripo3d.ai/
- Official Unity AI/CLI/MCP overview: https://unity.com/features/ai
- Example third-party Godot editor/runtime agent integration: https://github.com/OREBRON/godot-mcp
- Example Godot editor toolkit: https://github.com/NPGameDev/godot-mcp-toolkit
- References reviewed December 15, 2026; integrations have not been installed or benchmarked for this proposal.
