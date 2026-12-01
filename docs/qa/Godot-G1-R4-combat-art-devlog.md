# G1-R.4 — recover original enemy/boss chassis poses and armor

Previous native R3 run 46660710693 failed before any runner or step was allocated (runner_id 0, steps [], two seconds). Browser visual QA failed as well. Keep the 25% expert estimate unchanged until actual evidence.

## Implementation
- Extract exact pure art sections from sealed original HTML base source (SHA verified), run original sprite(), bossDesign427() and kinetic431Rotor() offline with Chromium. Generate 11 regular enemy atlases, 48 boss atlases (12 x four armor states), 13 pose tiles per atlas (767 tiles); verify each nonempty, 192 px, write per-atlas SHA. No embedded browser in Godot or regenerated art.
- Battle uses original pose atlases in native Godot meshes, original size multipliers and layered contact/silhouette shadows. Keep original GLBs as legacy assets, not the live battle actors. Native pose selection uses existing attack wind, smoothstep, recoil decay, mite oscillation, splitter health and boss 9 phase. Boss armor thresholds 72%,45%,20%; chameleon fade and hit brightness. Simulation timing and damage unchanged; ordinary enemy windTotal now records actual attack duration.
- Fixed R3 approach stopping short without opening: reaching target automatically opens the intended workspace as in salvage507. Manual input still cancels.
- Smoke checks all required atlas paths, pose formulas, actual enemy pose/material selection, boss damaged state and captures. CI now runs the offline bake before import, compiles, launches, and checks original combat checkpoint.
- Limits: radius and state timing use current native combat domain, not verified equivalent to old 5.08; boss hardware's continuous rotor/reactor effects, cryo chassis, live enemy motion details, original wrecks/particles and audio remain open. Boss silhouette shadows use a tint and native sampling rather than original canvas source-in. This is a candidate, not independently accepted parity. No visual scores without rendered comparison. No published release.

## Local build
See updated GodotProject/README.md: Chromium is only needed at asset authoring time. No web runtime dependency in exported player.
