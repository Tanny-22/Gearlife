# GearLife performance report

Unity 6000.3.24f1, URP 17.3.0, Direct3D 12, Windows Editor Play Mode. Intel Core i5-13420H, RTX 4050 Laptop GPU, 16,087 MiB system RAM and 5,936 MiB reported graphics memory. The matched Standard tests used **3840 × 2160, render scale 1.0, VSync off and no FPS cap**.

NVIDIA reported 100% utilization at **210 MHz, P8, 5–6 W draw and a 10 W power limit** versus a 60 W default. The driver reported software power capping and software thermal slowdown. The measurements establish a GPU bottleneck at the observed operating point. The cause of the low hardware power state and performance under normal clocks were not established.

## Before and after

Each matched case used about 60 seconds of frame samples after eight seconds of warm-up. The scene normally contained 16 traffic vehicles and 12 pedestrians. The moving fixture used the same planned route and starting pose, the existing route QA controller, and the game's real vehicle physics. Both runs reached the destination during the sample, so the route averages include some time parked. Individual traffic movements were not deterministic. Main Thread includes waits. The 1% low is calculated from the mean duration of the slowest 1% of frames and is sensitive to Editor stalls.

| Scenario | FPS | 1% low FPS | Avg ms | p95 ms | p99 ms | Main ms | Render ms | GPU ms | Draw calls/frame |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Day, parked, mirror renderer only | 7.61 → 7.84 | 2.95 → 7.31 | 131.36 → 127.51 | 134.91 → 132.44 | 136.37 → 133.91 | 127.13 → 125.54 | 3.66 → 3.04 | 121.31 → 120.51 | 4032 → 3527 |
| Day, parked, final | 7.61 → 11.78 | 2.95 → 4.57 | 131.36 → 84.86 | 134.91 → 87.91 | 136.37 → 90.25 | 127.13 → 81.46 | 3.66 → 3.02 | 121.31 → 79.60 | 4032 → 3311 |
| Night light rain, mirror renderer only | 6.62 → 6.80 | 2.35 → 6.44 | 150.98 → 147.06 | 154.70 → 152.15 | 156.85 → 154.15 | 146.27 → 145.06 | 3.65 → 3.02 | 139.82 → 137.82 | 3633 → 3089 |
| Night light rain, final | 6.62 → 9.52 | 2.35 → 3.43 | 150.98 → 105.08 | 154.70 → 108.22 | 156.85 → 110.48 | 146.27 → 101.26 | 3.65 → 3.02 | 139.82 → 98.87 | 3633 → 3040 |
| City route, mirror renderer only | 7.55 → 7.76 | 2.81 → 2.92 | 132.41 → 128.91 | 137.02 → 133.52 | 140.50 → 137.49 | 128.07 → 124.72 | 3.62 → 3.04 | 118.27 → 118.28 | 4395 → 3055 |
| City route, final | 7.55 → 11.95 | 2.81 → 4.54 | 132.41 → 83.65 | 137.02 → 88.90 | 140.50 → 92.24 | 128.07 → 80.43 | 3.62 → 3.06 | 118.27 → 79.20 | 4395 → 3099 |
| Standing outside, mirror renderer only | 7.75 → 8.00 | 2.94 → 7.44 | 128.95 → 125.00 | 132.20 → 130.25 | 134.07 → 131.96 | 124.63 → 122.96 | 3.59 → 3.07 | 117.60 → 116.76 | 3964 → 3569 |

Unity memory counters include Editor allocations.

| Scenario | GC KiB/frame | Total used MiB | Gfx used MiB | Triangles/frame |
|---|---:|---:|---:|---:|
| Day, parked, mirror renderer only | 21.30 → 20.01 | 2550.60 → 2555.27 | 1061.29 → 1058.25 | 908368 → 831049 |
| Day, parked, final | 21.30 → 19.29 | 2550.60 → 2513.60 | 1061.29 → 1011.06 | 908368 → 804513 |
| Night light rain, mirror renderer only | 22.37 → 20.67 | 2553.26 → 2558.75 | 1053.29 → 1050.24 | 732821 → 641681 |
| Night light rain, final | 22.37 → 21.53 | 2553.26 → 2509.17 | 1053.29 → 1003.08 | 732821 → 634748 |
| City route, mirror renderer only | 25.72 → 23.00 | 2606.33 → 2618.62 | 1063.30 → 1060.50 | 942439 → 682888 |
| City route, final | 25.72 → 19.44 | 2606.33 → 2562.67 | 1063.30 → 1018.00 | 942439 → 702566 |
| Standing outside, mirror renderer only | 23.61 → 21.52 | 2643.18 → 2593.33 | 1063.28 → 1060.25 | 910066 → 842113 |


## Findings and changes

- A dedicated URP renderer serves left, right, interior and reverse feeds. It skips screen-space ambient occlusion and the extra camera depth and opaque-color copies. The feeds already skipped shadows, HDR, MSAA and post-processing. Culling masks, viewing distances and camera controls are preserved. An isolation case with the three regular mirrors disabled for diagnosis only cut about 1,145 draw calls and 5.3 ms. Shorter camera distances did not show a useful gain and were discarded.
- The main PC renderer now calculates ambient occlusion at half resolution, with scene rendering still at 4K and the AO effect still present. The isolated full/half/full test measured 118.94 → 80.34 → 118.13 ms GPU and 7.84 → 11.89 → 7.83 FPS. The matched cockpit images show slightly softer contact shading. Sun, headlights, traffic signals, streetlight intensity, weather and toon materials were preserved.
- The separate fixed clear-night mirror run measured 3,574 → 2,778 draw calls, 130 → 121 ms GPU, 347 → 236 SetPass calls, 3,223 → 2,440 batches and 1.136 M → 0.935 M vertices. Its average FPS fell 7.01 → 5.25 because the second run included large Editor stalls. This is mixed evidence for that condition.
- Approximately 7,908 of 11,401 renderers were already statically batched. The diagnostic inventory counted 2,736 colliders, 408 mesh colliders, 4 wheel colliders and 29 rigidbodies. The night sample averaged about 0.86 ms for Physics.Simulate. GPS road-graph planning was about 0.062 ms in a direct test of a route on the 1,286-edge graph. These results did not justify changing player physics, density, route logic, character assets, map structure or introducing streaming.
- In the night inventory, 327 spot and 36 point lights were active without shadows, in addition to a directional light. The existing rain and daylight systems were active in their respective cases. No separate maximum-density traffic or pedestrian stress tests were run. Walking and the regular populated driving route were exercised.
- Frame Debugger returned zero events for the paused Editor target. Dedicated animation processing time, player-process RAM, hardware VRAM by process, Memory Profiler and Profile Analyzer samples are unavailable. Unity Total Used and Gfx Used counters include Editor usage. Editor measurements are not a standalone performance claim. No production build was performed.

## Quality profiles

The existing desktop Performance, Standard, High and Custom settings continue to control display quality. Standard is the comparison profile. Feed refreshes are ultimately limited by the game frame rate.

| Preset | Side textures | Interior | Reverse | Target rate, side / interior / reverse |
|---|---|---|---|---|
| Performance | 256 × 153 | 256 × 63 | 384 × 228 | 15 / 15 / 20 Hz |
| Standard and Custom | 320 × 191 | 320 × 79 | 512 × 304 | 18 / 20 / 24 Hz |
| High | 512 × 306 | 512 × 126 | 512 × 304 | 24 / 24 / 30 Hz |

Textures are sized to their existing feed aspect ratios. Main camera render scale, shadow distance, texture limits and AO toggle continue to use the existing options. Light count and population density are preserved.

## Regression results

- All three city route passes reached the GPS destination. Complete sampled travel was approximately 167 m before, 166 m after the mirror change and 164 m on the final settings.
- All three mirrors rendered in the fixture. The reverse display produced 20 frames after selecting reverse, stopped after Park and returned to the 46-point GPS pickup route.
- The existing walk harness passed 18/19 checks. Its original fixed window reached 4.72 cycles at an observed 0.50 m/s. On a checked clear stretch, the targeted retest recorded 8.88 consecutive cycles with zero resets. Entry, exit, idle, turning and independent NPC movement passed. Raw results are in `walk_regression.json` and `walk_phase_retest.json`.
- `profile_smoke.json` verifies all four render targets and expected dimensions under Performance, Standard and High. The checks used the existing preset value in memory and did not commit preferences. Mobile configuration was checked in the asset, not on a mobile device.
- Existing URP automatically migrated serialization for the renderer and mobile pipeline asset when saved. No Unity or URP version was changed.
- The latest Unity compilation completed without errors.

## Changed files

- `Assets/Settings/PC_Renderer.asset` — half-resolution AO.
- `Assets/Settings/Mirror_Renderer.asset` and its meta — secondary URP renderer.
- `Assets/Settings/PC_RPAsset.asset` and `Mobile_RPAsset.asset` — secondary renderer registration.
- `Assets/_DivingInBangkok/Prefabs/Vehicles/PlayerTaxi.prefab` — secondary camera renderer and camera-copy overrides.
- `Assets/_DivingInBangkok/Scripts/Vehicles/VehicleMirror.cs` — feed size and rate per preset.
- `PerformanceQA/Backups` — pre-change data and asset meta files. No scenes changed.

## Visual comparison and raw data

- [Matched cockpit comparison](cockpit_comparison.jpg) · [Before PNG](comparison_before.png) · [After PNG](comparison_after.png) · [Reverse camera](reverse_verified.png)
- Raw JSON files record the individual scenarios, counters and diagnostics. The matched cockpit images use the same camera position, FOV and in-game time. Individual background vehicle positions can differ.

