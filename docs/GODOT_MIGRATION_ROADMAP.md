# OVERSTACK — Godot migration
Frozen Unity U1.4: 5d1d2e292e833dccf7a0470de33d1390b5be87d4. Preserve both older branches. Main stays untouched.
- G0: Godot .NET project, exact portable C# rules, GLB and audio/icon pipeline, native scene/UI, real engine CI, Windows export. First implementation; verify actual run.
- G1: full original pre-migration browser visual/motion/input parity (not Unity U1.3), boss telegraphs, deployables, correct muzzle effects and distinct weapon tests, exact crate mesh placement, tactile drag preview, phone safe areas, audio, automated real expedition and captures. Fix compile/runtime failures before further content.
- G2: resume 5.09 Hangar 2.0 — separate browse/own/equip and real model hardpoints; 5.10 modules, 5.11 expeditions, 5.12 sensory polish. Existing master roadmap remains product direction.
- No license secrets required for Godot. Native Windows/Linux first; mobile validation separate. C# web export unavailable.

## G1 first slice
Native hazard, mounted weapon FX, support models, spatial cargo presentation, differentiated trader intercepts and receipt improvements implemented. Verified Windows export and real engine smoke in 46652550416 at 22f9e21. First encounter movement policy cleared six enemies; later scenarios are fixtures. See [G1 devlog](qa/Godot-G1-devlog.md). Do not mark G1 complete: lighting, HUD, runtime resource cleanup, full natural expedition, actual pointer/mobile and exact parity remain open. Next G1 art/polish then G2 Hangar 2.0.

## G1-R — visual regression recovery (IN PROGRESS)
User reports original graphics and animations were lost. Prior green Godot build remains a functional checkpoint, not a replacement for the original game. Stop G2/Hangar 2.0 and all new feature expansion until original appearance and motion are restored. Pin web snapshot 838342490bbaffc9f954369a7e127081cc0262d9 as visual reference. Recover exact original art assets and compare actual frame sequences, preserve visual language and do not substitute approximate geometry/animations. First code restores original terrain and extracts actor renders; actor art and motion are not yet restored in runtime. See [visual restoration gate](qa/Godot-G1-R-visual-restoration.md).

## Current milestone — R6
R5 exact native build/functional smoke/Windows export passed after repository became public. R2–R5 technical candidates, not visually accepted. R6 cargo recovery implemented pending checks. See [R6 devlog](qa/Godot-G1-R6-cargo-workspace-devlog.md), [weighted progress](MIGRATION_PROGRESS.md), [parity matrix](MIGRATION_PARITY_MATRIX.md), [blockers](MIGRATION_BLOCKERS.md), [handoff](MIGRATION_HANDOFF.md). Next R7 trade, R8 UI, R9 full audit. G2 remains blocked.

R6.1: first evidence-based visual review, CS0136 compile fix and source battlefield fit/HUD recovery. See [visual audit](qa/Godot-G1-R6-visual-audit-devlog.md). Do not mark the HUD or crate motion accepted before new captures are reviewed.

R7 candidate: [original trade choreography](qa/Godot-G1-R7-trade-choreography-devlog.md). Verify latest native CI and visual evidence; retain all R6/R6.1 gates. Next complete risky trade tests, R8 and R9.

- R7.1: compile collision correction, HUD meter/grid visual fixes and risky buyer regression. Pending exact CI and screenshot review; R8 not accepted.

R7.2/R8.1 candidate: [original menu, audio, input](qa/Godot-G1-R8-menu-audio-input-devlog.md). Verify new and prior gates before further acceptance.

R8.1 passed exact native CI; R8.2 [reward/supply and original home diorama](qa/Godot-G1-R8.2-reward-art-devlog.md) candidate. Weighted score 46% from risk/pose smoke evidence, no formal art acceptance. Continue remaining interface and complete mechanics audit.

R9.1 candidate: [expedition route and real disk restore](qa/Godot-G1-R9.1-expedition-route-devlog.md). Verify new and all prior gates. Continue original cryo art and complete natural combat test.

R9.2 candidate: [cryo and trade restore](qa/Godot-G1-R9.2-cryo-and-trade-restore-devlog.md). Verify real native evidence before increasing score.

R9.1 verified in two native runs; R9.2.1 recovery rewrite and cryo edge padding candidate. Keep visual gates open.

R9.3 candidate: [behavioral campaign probe](qa/Godot-G1-R9.3-campaign-probe-devlog.md) using shared production flow, not controlled enemy clears. Keep all native/visual gates.

R9.5 candidate: R9.3 native run 46692217231 completed successfully, including Windows export. R9.3 behavioral workflow 46692201634 passed 10/15 expeditions: scout 3/3, tank 2/3, striker 1/3, vector 3/3, frontier 1/3. Four sector-10 timeouts and one sector-16 death remain open; no human input/trade/visual evidence. R9.4 native was still running when inspected. R9.5 adds bounded original-style hangar demo phases, weapon-specific recoil/charge light and cleanup, and a 15 hull/weapon combination smoke with screenshots. Timing is a native approximation, not measured reference parity. No score increase (46%).

R9.6 candidate: exact corrected R9.5 SHA 20c7a9d2a3648f2938f5f228dc44f0904ecbea44 passed both native runs 46776880245 and 46776869414; zero compiler warnings/errors, G1_R_POINTER_ROUTING_OK, G1_R_HANGAR_DEMO_OK combinations=15, disk/quote restore markers and Windows export. Evidence 15555545765, Windows 15555945002. Prior R9.4/R9.5 failed compilation CS1503 (focus notification long→int); now resolved. R9.6 replaces moving real cargo tiles with pointer-transparent visual flights, source return after invalid drop, bulk transfer per-item visuals, cancellation and actual viewport mouse gesture smoke. Original auto-packing displacement, reduced-motion parity, physical touch, and visual evidence still open. Keep 46% until verified; new CI pending.

R9.7 candidate: audited final 5.08 gameplay/salvage507.js transferPlan/moveTo/preview, not the superseded Cargo465 auto-repacking path. No displaced-neighbour search in final physical workspace; preserve free-footprint rejection and row-major auto-slot orientation fallback. Added explicit native finger ownership, pointer-transparent ghost and exact preview, second-finger isolation, cancellation, emulation guard, pending rotation on desktop drag, and synthetic touch smoke G1_R_CARGO_TOUCH_OK. R9.6 native 46794549790 still running at inspection; no new verified score. 46% remains. Device and visual acceptance pending.

R9.8 candidate: exact R9.7.1 9fb28d2c071923ff3ee1a7714c17a2a3e51292b7 native 46795181188 succeeded, zero errors/warnings, G1_R_CARGO_POINTER_OK and G1_R_CARGO_TOUCH_OK both headless and rendered, Windows artifact 15564370771 and evidence 15563681878. R9.6 native also passed twice. Source 019.part projectile floor lighting (28, 12px, .46 alpha), closest-approach warning (.38s, 14px, 2.4px gradient), .78 invulnerable actor opacity and .14s four hit rays ported. New smoke G1_R_PROJECTILE_PRESENTATION_OK verifies caps, visibility, cleanup and RNG/HP/kills invariance. Additive blend remains an approximation of screen, visual QA and physical device acceptance remain open. No score increase (46%).

R9.9 candidate: R9.8 initial native run 46796211783 failed Hit rays fixture (Godot sibling node names); corrected R9.8.1 46796238277 passed compile, native smoke and virtual-display render at inspection; Windows export not yet confirmed. Original 5.08 source-parts/000.part paint419Wreck and 023.part damage/smoke source inspected. Six atlas-clipped fragments, separate shadows, exact original dispersion/rotation/fade formulas and .72/1.1s lifetime, bounded sparks, ground glow and load-limited ordinary smoke. Source angle uses existing native pivot because original fa not exposed; additive glow approximation, reduced-motion and independent image acceptance open. New smoke G1_R_WRECK_FRAGMENTS_OK verifies wedge area, bounded fragment count, movement, cleanup and invariants. 46% remains pending visual evidence.

R9.10 candidate: source-parts/023.part 5.08 rocket450/lance449/escort445/outpost444 presentation ported. R9.9 native CI still pending at start. Original rocket .52s impact with radial core, ring, 10 sparks, 5 fragments, smoke; actual native .98 radius retained. Lance .42s blue triple trace and per-hit visual events, distinct .19/.20s auxiliary traces. Only Core event labels and per-hit notification changed; no damage/timing/rules changed. Important open original divergence: 5.08 rocket is delayed and radius 38/52px with target radius; native applies immediate .98 radius hit. Do not claim rocket mechanical parity. Source green outpost light approximated with existing gold texture. New controlled fixture and capture, CI pending, 46% remains.
