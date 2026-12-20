# Offline rough draft

Read the specification and AGENTS.md. Check git status and recent commits. Continue the first incomplete row with a reproducible test. Keep evidence here for the next session.

| Stage | Evidence required to advance |
|---|---|
| A. Workflow | Build from source, test synthetic scoring and inspect a player capture with 15 moving placeholders. |
| B. Motion | Run a ten-minute pause, bursts, ties and swaps. Check positive speed, bounded spread and order across lap wrap. Compare a replay at 30 and 60 FPS. |
| C. Finish | Sweep all 15 winners every metre around the oval and either side of straight entries and exits. Verify earliest feasible straight, interpolated nose order, continuous velocity and reset cancellation. Record maximum and median delay. |
| D. Camera | Compare elevated, side and finish shots using the reference rubric. Inspect clips and reduced frames for clipping, hidden letters, rapid cuts and false visual winners. |
| E. Review build | Cycle through all 15 winners unattended. Provide Windows build, short clip, controls, known issues and development-machine frame times at both presets. Pause for rough draft review. |

## December 20 · Faster finishes and rotating camera

- The stripe now uses a forecast position on either straight. The old 20 m and 60 m sites and four-second minimum no longer apply. Across 5,115 scripted cases the median confirmation-to-crossing interval fell from 6.723 to 2.617 seconds. The longest interval was 10.683 seconds. A late charge or insufficient straight remaining can require waiting for another straight.
- The 58.9-second clip is continuous. Horse 1 was confirmed at tick 1260 on a straight and crossed at 1346 (1.43 seconds). Horse 8 was confirmed at 2906 on a bend. The stripe appeared at tick 3153 on entry and the crossing followed at 3234 (1.35 seconds after reveal).
- The packaged camera check covered 28,458 simulation frames, all nine shot types and all 15 winning crossings. It checks the front group during racing and the winner during celebration. The first scripted finish showed the stripe immediately. The remaining 14 used delayed reveals because the fixed call cadence and reset timing repeatedly put the next lock on a bend. Consider more varied call intervals in later demos.
- Reviewed reduced renders of both races, including the new post at the inside edge, low angles, pullback, and the wider view including the stripe. Check the [shot notes](../references/README.md). Low shots can mask horses behind other riders. The leader badge remains prioritized. The winner orbit and pullback use the same orthographic camera.

### December 20 verification

Ran verify.ps1 -Clip, benchmark.ps1 and bundle.ps1, then extracted the Windows package and repeated the camera checks. The extracted finish image and 1,767-frame MP4 matched their originals byte for byte. The 38-second offscreen measurements averaged 59.99 FPS at 1080p and 30.00 FPS at 720p. P95 frame intervals were 16.822 and 33.564 ms respectively. The former slightly exceeds the 16.7 ms goal. Venue playback, TV visibility and concurrent application impact remain unverified.

## December 19 revision · 15 horses

The owner confirmed that numbered columns 1–15 race, and B/I/N/G/O are the five rows. See [the updated rules](PROJECT_SPECIFICATION.md) and [current captures](../references/README.md). Keep placeholder assets until the racing and camera pass review. Check existing owner assets and usage rights before considering purchases.

- Verified the five calls for Horse 1, every possible winning column after 60 distinct nonwinning calls, duplicate and invalid packets, 500 seeded shuffles and all 15 scripted races.
- Pack motion uses a 4.2 m target gap per missing call, up to 4.8 m/s speed adjustment and 0.30 s filter stages. The ten-minute tied hold, lead swaps and 30/60 Hz sampling comparisons passed. The finish sweep passed 5,115 scenarios with median 6.723 s and maximum 11.731 s from confirmation to crossing.
- The single camera sorts unwrapped distances and protects the leader and everyone within 4.5 m. A closing-speed term anticipates arrivals. A 15-cell strip keeps scores visible offscreen. The physical lead is separate from winner confirmation. Badges near the edge or colliding with a higher-ranked badge can be hidden.
- The player checked 29,096 simulation frames across 15 finishes. The front group remained in bounds. At least one trailer was outside the usable picture in 23,783 frames. Horse 1 fell over 8 m back and out of view, returned, took the lead and won. Peak zoom change was 2.53% per simulation step. Fixed lanes still force wide shots for contenders near opposite rails. Test lane changes and wider-field readability before polishing assets.

### December 19 build and measurement

Ran verify.ps1 -Clip, benchmark.ps1 and bundle.ps1. The extracted ZIP passed all 15 camera sequences and matched the original finish capture byte for byte. The 16-second clip shows the comeback and first finish. The demo uses the same call pattern rotated across numbered columns. Randomized scoring tests are independent of the demo.

| Offscreen target | Mean FPS | P95 interval | Max interval | Intervals over 1.5× budget |
|---|---:|---:|---:|---:|
| 1080p/60 | 59.89 | 16.870 ms | 34.025 ms | 4 of 2276 |
| 720p/30 | 30.00 | 33.499 ms | 38.008 ms | 0 of 1140 |

Each measurement covered 38 seconds in the packaged Windows player with a hidden window. The 1080p P95 exceeded 16.7 ms. Device-wide GPU load varied from 4–45% and 25–47% respectively across samples after six seconds. Peak sampled device memory was 5,142 and 5,190 MiB. These include concurrent activity, so the difference cannot be attributed to the demo. Peak player working sets were 399 and 392 MiB. Venue performance and viewing distance still need validation.

## Decisions

Use installed Unity 6000.2.6f2 and Windows standalone support for the workflow experiment. Batch initialization succeeded on December 17. Start with built-in rendering and one scripted camera to isolate automation from package setup. Revisit URP and Cinemachine when comparing shots and frame costs. Try Godot if unattended edits, export or GPU load prove problematic. Keep scoring independent of Unity.

Work in small commits. Run regression checks after edits, inspect changed shots and record failures. Choose reversible defaults independently. When blocked on a later dependency, work on another offline test. Keep generated logs and builds local. Actual hall load, display readability, protocol and operator reset behavior remain separate deployment checks.

## Historical five-horse prototype — December 17, 2026

The remaining entries describe the superseded rules. See the December 19 revision above for the active board mapping and current measurements.

A passed locally. Run ../verify.ps1 from this directory. Export.Test checks range, duplicate calls, stale IDs, repeated resets, all 20 nonwinning calls, all five locks and 12,000 ticks over five demo races. The Windows player explicitly renders the camera to a texture because hidden-window screen capture produced black frames. Inspected the [1280×720 capture](../references/prototype-tick-880.png). All five identifiers are visible and counts match B2 at tick 880. This is a single frame. Pack width is roughly 30%, below the desired 65–85%. The legs and riders are placeholders.

### B. Motion verified — December 17

The full verify.ps1 command passed. Pack.cs uses a 60 Hz simulation, unwrapped double distances and three damping stages. Defaults are seed 173, 14 m/s cruise, 2.5 m per call, ±3 m/s correction and 0.36 s per stage. Presentation interpolates the two latest states. Leg phase follows centreline distance, so inner and outer lane hoof speed still needs work on curves.

MotionTests ran 37,200 ticks with bursts, a B-to-I lead change and ten simulated minutes at four calls each. Centreline speed ranged from 11.05 to 16.99 m/s. Maximum spread was 11.33 m, falling below 1.561 m during the settled tie. B completed 29 lap wraps and traded places with I 142 times during the settled tie. No premature lock occurred. Five scripted races matched exactly for interpolated distance, speed and winner at shared sample times under simulated 30 and 60 FPS sampling. This checks determinism, not hardware performance.

Inspected player captures at [440](../references/prototype-tick-440.png), [650](../references/prototype-tick-650.png) and [880](../references/prototype-tick-880.png). They replace the earlier single-frame baseline. All letters are readable. Tight packs still overlap on the bend, and the pack occupies only about a third of the screen width at tick 880.

### C. Dynamic finish verified — December 17

The first experiment used a finish 58 m down each straight. 400 of 1,675 simulated finishes took longer than 12 seconds, with a maximum of 14.588 seconds. Moving to two possible stripe placements per straight (20 m and 60 m) shortened the longest gap. Only one is active. The planner copies the motion filters and predicts crossing times using a 1.46 m nose offset. It skips candidates with under four seconds to approach or under 1.3 m of winning margin.

The full verify.ps1 run passed 1,705 cases. The winning nose crossed first in every case. Median delay was 6.723 seconds and maximum was 11.731 seconds. Cases cover each winner every metre around the oval, exactly on and 1 cm either side of each candidate, and bursts from behind every 10 m. Tests also check the first feasible placement, speed continuity, interpolated forecast accuracy, all five rotating results, five-second holds and reset cancellation. These are simulated times at the default tuning. DemoCalls.Tick retains its fixed cadence only for earlier regression tests.

Inspected the Windows player at [lock](../references/finish-lock.png), [approach](../references/finish-approach.png), [crossing](../references/finish-crossing.png) and [result](../references/finish-result.png). The first demo locks N at tick 1260, crosses at 1953.793 and beats I by about 0.17 s. The side view makes the line readable. G and O overlap in this shot. The placeholder pack still looks narrow.

### D. Camera checks — December 17

Ran ./verify.ps1 -Clip and inspected [the clip](../references/camera-review.mp4) at 320×180 every half second and reduced stills of each winner. See [the shot comparison](../references/README.md). A single orthographic camera uses projected bounds to frame the pack, blends over two seconds, and reserves a side shot for the gate. Ordinary switches have a four-second minimum dwell. Finish overrides can start sooner. The confirmation banner now shares the header.

An experimental front angle left only 44.3 px between a badge and another helmet centre, failing the 47 px threshold. The trailing 43° tracking and 31° bend angles passed. At 1280×720 the packaged player checked 9,924 simulation frames across five demo races. Minimum badge spacing was 68.9 px along the more separated axis for 44 px squares. The nearest other helmet was 80.4 px from a badge. No projected horse boxes or letters crossed the overlay boundaries. All five projected winning noses crossed first. Peak zoom change was 0.70% per simulation tick.

These checks use projected geometry and centre distances. They cannot rule out all limb overlap. Average pack bounds occupied 45.5% of width, below the provisional 65–85% target. Preserve all five labels and vertical clearance for now. Revisit framing with final silhouettes and actual TV tests.

### E. Offline review build ready — December 17

Ran verify.ps1 -Clip, benchmark.ps1 and bundle.ps1. Extracted artifacts/Bingo-Horse-Race-Windows.zip and ran the extracted player in capture mode. It passed 9,924 projected frames and five finishes. The N finish image matched the original build byte for byte. The [review guide](REVIEW.txt) lists controls, presets and visual limitations. Keyboard interaction and actual TV output have not been checked in person.

The Windows player ran on a Core i9-14900K and GeForce RTX 4090. After three seconds of warmup each run measured 38 seconds between successive camera draws, including a finish. Each frame rendered to one texture at the requested dimensions with no readback. These intervals include frame pacing and CPU scheduling. They do not measure display presentation, individual CPU/GPU render time or dropped frames at the TV.

| Render target | Samples | Mean FPS | Median ms | P95 ms | P99 ms | Max ms |
|---|---:|---:|---:|---:|---:|---:|
| 1920×1080 | 2280 | 59.99 | 16.666 | 16.840 | 17.043 | 21.029 |
| 1280×720 | 1140 | 29.99 | 33.335 | 33.628 | 33.995 | 38.677 |

The 1080p P95 missed the provisional 16.7 ms target. No measured interval exceeded 1.5 times its preset budget. One-second NVIDIA samples after the first six seconds showed device-wide GPU use of 6–7% and 2–3% respectively. Device memory rose from 4,074 MiB before each launch to 4,361 and 4,299 MiB. Peak sampled player working sets were 387 and 385 MiB. Other applications can affect these figures.

Pause here for feedback on the synthetic rough draft. Venue profiling, sustained runs with the actual display workload, TV legibility, licensed models and live protocol details remain open. The engine choice is provisional.
