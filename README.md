# Bingo Horse Race

A lightweight, semi-realistic 3D race visualization for a bingo hall, driven by local network ball calls. Development starts with an offline Unity prototype. See the [agent work plan](docs/WORK_PLAN.md).

## Start here
- [Current project specification (v0.3)](docs/PROJECT_SPECIFICATION.md)
- [Original proposal (v0.1)](docs/PROPOSAL_v0.1.md)
- [AI implementation instructions](AGENTS.md)
- [Visual reference review](references/README.md)
- [Network samples](sample_data/README.md)

The engine choice remains provisional. Prioritize AI-editable workflows, camera readability, correct race outcomes and performance under concurrent display workloads. The proprietary protocol is pending; do not commit credentials or sensitive packet captures.

## Initial visual concept

![AI-generated initial race concept](references/bingo-horse-race-showdown.jpg)

Illustrative mockup for discussion, not a gameplay screenshot or approved production artwork.

## Windows prototype

Run [verify.ps1](verify.ps1) from PowerShell with Unity 6000.2.6f2 and Windows build support installed. Close this project in the editor first. Use -Unity to override the editor executable path.

~~~powershell
./verify.ps1 -TestsOnly
./verify.ps1
./artifacts/player/Race.exe
~~~

The full command runs scoring, motion and finish tests, regenerates Assets/Demo.unity from the editor script, builds the Windows player and saves artifacts/frame.png. Edit source rather than the generated scene. Inspect artifacts/build.log and artifacts/player.log on failure. Keep the player directory together. Close the demo with Alt+F4.

Each demo locks a synthetic winner after 21 seconds. A single checkered stripe appears on the selected straight. The result stays up for five seconds after the winning nose crosses, then the next race starts automatically. [See a finish capture](references/camera-finish.png).

![Windows player at simulation tick 880](references/camera-tracking.png)

### Camera review

[Watch the 12-second player capture](references/camera-review.mp4). The edit jumps from the first bend to the final approach at seven seconds. Run ./verify.ps1 -Clip with FFmpeg on PATH to regenerate artifacts/camera.mp4. The default verification needs no video encoder. It checks the camera across all five scripted races and saves selected frames, including each winning crossing. The captures use an offscreen render target and fixed simulation steps. They do not measure real-time frame rate.

### Rough draft review

Read [the Windows review guide](docs/REVIEW.txt) for controls and limitations. F1 selects 1080p/60, F2 selects 720p/30, F11 toggles fullscreen, R advances to the next simulated race and Esc exits. The player starts windowed. Use -raceLow or -raceFullscreen to change startup behavior.

To recreate the local review bundle, run these commands in PowerShell from the repository root.

~~~powershell
./verify.ps1 -Clip
./benchmark.ps1
./bundle.ps1
~~~

The ZIP in artifacts contains the Windows player, camera clip, benchmark summary and review guide. Extract the entire archive before opening player/Race.exe. The benchmark uses the packaged player with a hidden window and a single offscreen render target. See [the measurement notes](docs/WORK_PLAN.md) for scope and limitations.
