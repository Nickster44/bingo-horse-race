# Offline rough draft

Read the specification and AGENTS.md. Check git status and recent commits. Continue the first incomplete row with a reproducible test. Keep evidence here for the next session.

| Stage | Evidence required to advance |
|---|---|
| A. Workflow | Build from source, test synthetic scoring and inspect a player capture with five moving placeholders. |
| B. Motion | Run a ten-minute pause, bursts, ties and swaps. Check positive speed, bounded spread and order across lap wrap. Compare a replay at 30 and 60 FPS. |
| C. Finish | Sweep all five winners every metre around the oval and either side of both gates. Verify earliest feasible straight, interpolated nose order, continuous velocity and reset cancellation. Record maximum and median delay. |
| D. Camera | Compare elevated, side and finish shots using the reference rubric. Inspect clips and reduced frames for clipping, hidden letters, rapid cuts and false visual winners. |
| E. Review build | Cycle through all winners unattended. Provide Windows build, short clip, controls, known issues and development-machine frame times at both presets. Pause for rough draft review. |

## Decisions

Use installed Unity 6000.2.6f2 and Windows standalone support for the workflow experiment. Batch initialization succeeded on December 17. Start with built-in rendering and one scripted camera to isolate automation from package setup. Revisit URP and Cinemachine when comparing shots and frame costs. Try Godot if unattended edits, export or GPU load prove problematic. Keep scoring independent of Unity.

Work in small commits. Run regression checks after edits, inspect changed shots and record failures. Choose reversible defaults independently. When blocked on a later dependency, work on another offline test. Keep generated logs and builds local. Actual hall load, display readability, protocol and operator reset behavior remain separate deployment checks.

## Evidence and handoff — December 17, 2026

A passed locally. Run ../verify.ps1 from this directory. Export.Test checks range, duplicate calls, stale IDs, repeated resets, all 20 nonwinning calls, all five locks and 12,000 ticks over five demo races. The Windows player explicitly renders the camera to a texture because hidden-window screen capture produced black frames. Inspected the [1280×720 capture](../references/prototype-tick-880.png). All five identifiers are visible and counts match B2 at tick 880. This is a single frame. Pack width is roughly 30%, below the desired 65–85%. The legs and riders are placeholders.

### B. Motion verified — December 17

The full verify.ps1 command passed. Pack.cs uses a 60 Hz simulation, unwrapped double distances and three damping stages. Defaults are seed 173, 14 m/s cruise, 2.5 m per call, ±3 m/s correction and 0.36 s per stage. Presentation interpolates the two latest states. Leg phase follows centreline distance, so inner and outer lane hoof speed still needs work on curves.

MotionTests ran 37,200 ticks with bursts, a B-to-I lead change and ten simulated minutes at four calls each. Centreline speed ranged from 11.05 to 16.99 m/s. Maximum spread was 11.33 m, falling below 1.561 m during the settled tie. B completed 29 lap wraps and traded places with I 142 times during the settled tie. No premature lock occurred. Five scripted races matched exactly for interpolated distance, speed and winner at shared sample times under simulated 30 and 60 FPS sampling. This checks determinism, not hardware performance.

Inspected player captures at [440](../references/prototype-tick-440.png), [650](../references/prototype-tick-650.png) and [880](../references/prototype-tick-880.png). They replace the earlier single-frame baseline. All letters are readable. Tight packs still overlap on the bend, and the pack occupies only about a third of the screen width at tick 880.

Next up is C. Use Pack.Distance and Speed at lock. Author two straight gates and account for the 1.46 m placeholder nose offset. Test near-gate skips, lap wrap and cancellation before attaching the visual marker. Replace the fixed 40-second demo reset with crossing plus five seconds. Keep the synthetic call order. Camera composition and measured frame times remain D and E.
