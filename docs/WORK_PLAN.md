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
