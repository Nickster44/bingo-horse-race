# Implementation agent handoff
Read docs/PROJECT_SPECIFICATION.md first. Treat this repository as a design package, not a finished game. Preserve the external bingo result as authoritative; never infer a winner from animation. Confirm the five-ball mapping and reset semantics before live integration.

## First deliverable
Build a reproducible graybox prototype with five moving placeholders, an oval spline, a synthetic ball source, and a single rendered camera. Compare Unity URP/Cinemachine and Godot only as needed to establish a reliable agent edit/run/capture/test/export workflow and acceptable concurrent GPU load. Document the selected versions and commands. Do not buy assets without approval.

## Integration contract
Keep packet decoding, race state, motion planning, camera direction and presentation separate. The proprietary packet layout is unknown. Use a mock adapter that emits normalized distinct ball events and explicit resets; do not assume UDP, TCP, port, or packet sequence semantics. Repeated current-ball packets must not increment counts twice. If ordering or reset cannot be established, flag the ambiguity rather than fabricate a result. Never publish live network captures or secrets in this public repository.

## Review gates
1. Deterministic race tests including all five winners, repeated packets, long pauses, and a fifth call while the pack is on either curve or straight.
2. Finish planner locks winner immediately, chooses a feasible straight/gate, and guarantees the winner crosses first without teleportation. Display authoritative winner promptly even if choreography is delayed.
3. Camera tests cover lead swaps, occlusion, pack spread, curves and finish transitions. Capture 16:9 screenshots and clips; prioritize readable horses and labels over cinematic variety.
4. Profile packaged build on the actual multi-display host, with 1080p/60 and 720p/30 modes. Record frame times and GPU/VRAM impact on existing applications.
5. Only then replace placeholders with licensed rigged horses and synchronized jockey animations. Keep source assets and licenses documented.

Commit small changes with tests and screenshots. Report unresolved assumptions, measured performance and deviations from the specification. Do not require runtime AI or internet access.

For offline development follow [the work plan](docs/WORK_PLAN.md) and update its evidence after each verified step.
