# Bingo Horse Race

A lightweight, semi-realistic 3D race visualization for a bingo hall, driven by local network ball calls. Development starts with an offline Unity prototype. See the [agent work plan](docs/WORK_PLAN.md).

## How the race works

**15 horses represent the numbered columns. B, I, N, G and O are the rows.** Each horse needs its five distinct balls, in any order. The first completed column wins.

| Horse | B | I | N | G | O |
|---|---:|---:|---:|---:|---:|
| 1 | 1 | 16 | 31 | 46 | 61 |
| 2 | 2 | 17 | 32 | 47 | 62 |
| 15 | 15 | 30 | 45 | 60 | 75 |

The camera follows the physical leaders. Trailers can leave the frame and catch up as new balls arrive. The progress strip always shows all 15 numbers. Only a completed column can trigger the green confirmation banner.

## Start here
- [Current project specification (v0.5)](docs/PROJECT_SPECIFICATION.md)
- [Original proposal (v0.1)](docs/PROPOSAL_v0.1.md)
- [AI implementation instructions](AGENTS.md)
- [Visual reference review](references/README.md)
- [Network samples](sample_data/README.md)

The engine choice remains provisional. Prioritize AI-editable workflows, camera readability, correct race outcomes and performance under concurrent display workloads. The proprietary protocol is pending; do not commit credentials or sensitive packet captures.

## Initial visual concept

![AI-generated initial race concept](references/bingo-horse-race-showdown.jpg)

This earlier concept sets a visual direction. Its five-runner layout is obsolete. The current prototype uses temporary horses and riders while the camera and movement are being refined.

## Windows prototype

Run [verify.ps1](verify.ps1) from PowerShell with Unity 6000.2.6f2 and Windows build support installed. Close this project in the editor first. Use -Unity to override the editor executable path.

~~~powershell
./verify.ps1 -TestsOnly
./verify.ps1
./artifacts/player/Race.exe
~~~

The full command runs scoring, motion and finish tests, regenerates Assets/Demo.unity from the editor script, builds the Windows player and saves artifacts/frame.png. Edit source rather than the generated scene. Inspect artifacts/build.log and artifacts/player.log on failure. Keep the player directory together. Close the demo with Alt+F4.

Each demo locks a synthetic winner after 21 seconds. The stripe appears immediately on a usable straight or as the leaders leave the bend. The camera follows the winner after the crossing. The result stays up for five seconds after the winning nose crosses, then the next race starts automatically. [See a finish capture](references/camera-finish.png).

![Windows player at simulation tick 1090](references/camera-tracking.png)

### Camera review

[Watch two races in 59 seconds](references/camera-review.mp4). The continuous clip shows an immediate reveal at 0:21 and a bend confirmation at 0:48. Watch the second stripe appear around 0:53. Run ./verify.ps1 -Clip with FFmpeg on PATH to regenerate artifacts/camera.mp4. The default verification needs no video encoder. It checks the camera across all 15 scripted races and saves selected frames, including each winning crossing. The captures use an offscreen render target and fixed simulation steps. They do not measure real-time frame rate.

### Rough draft review

Read [the Windows review guide](docs/REVIEW.txt) for controls and limitations. F1 selects 1080p/60, F2 selects 720p/30, F11 toggles fullscreen, R advances to the next simulated race and Esc exits. The player starts windowed. Use -raceLow or -raceFullscreen to change startup behavior.

To recreate the local review bundle, run these commands in PowerShell from the repository root.

~~~powershell
./verify.ps1 -Clip
./benchmark.ps1
./bundle.ps1
~~~

The ZIP in artifacts contains the Windows player, camera clip, benchmark summary and review guide. Extract the entire archive before opening player/Race.exe. The benchmark uses the packaged player with a hidden window and a single offscreen render target. See [the measurement notes](docs/WORK_PLAN.md) for scope and limitations.
