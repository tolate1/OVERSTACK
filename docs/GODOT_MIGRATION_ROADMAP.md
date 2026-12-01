# OVERSTACK — Godot migration
Frozen Unity U1.4: 5d1d2e292e833dccf7a0470de33d1390b5be87d4. Preserve both older branches. Main stays untouched.
- G0: Godot .NET project, exact portable C# rules, GLB and audio/icon pipeline, native scene/UI, real engine CI, Windows export. First implementation; verify actual run.
- G1: full U1.3 visual/input parity, boss telegraphs, deployables, correct muzzle effects and distinct weapon tests, exact crate mesh placement, tactile drag preview, phone safe areas, audio, automated real expedition and captures. Fix compile/runtime failures before further content.
- G2: resume 5.09 Hangar 2.0 — separate browse/own/equip and real model hardpoints; 5.10 modules, 5.11 expeditions, 5.12 sensory polish. Existing master roadmap remains product direction.
- No license secrets required for Godot. Native Windows/Linux first; mobile validation separate. C# web export unavailable.

## G1 first slice
Native hazard, mounted weapon FX, support models, spatial cargo presentation, differentiated trader intercepts and receipt improvements implemented. Verified Windows export and real engine smoke in 46652550416 at 22f9e21. First encounter movement policy cleared six enemies; later scenarios are fixtures. See [G1 devlog](qa/Godot-G1-devlog.md). Do not mark G1 complete: lighting, HUD, runtime resource cleanup, full natural expedition, actual pointer/mobile and exact parity remain open. Next G1 art/polish then G2 Hangar 2.0.
