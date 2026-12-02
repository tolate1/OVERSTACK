# Open migration blockers
- RESOLVED infrastructure: private repository CI had runner_id=0/steps []; after repo became public, native attempt 2 succeeded on R5.
- OPEN visual evidence: R5 artifact 15496602219 exists; no independent comparison with assembled reference 5.08 yet. Container cannot resolve github.com and lacks local Godot/.NET; use CI and accessible artifact review.
- OPEN R6 current native compile/render status pending. Check exact head run; fix before claiming completion.
- OPEN browser regression results and full original parity. No final release until complete.

- R6 compilation failed in runs 46666592788 and 46666577906 with CS0136 local y collision. R6.1 scopes switch case and repairs arena scale/HUD/capture fixtures. New CI pending.
- R5 evidence downloaded and visually reviewed against original Firefox artifact 15497110900: incorrect arena aspect, blank lower HUD, overlapping player/crate capture and simplified cargo/trade. See qa/Godot-G1-R6-visual-audit-devlog.md. Formal visual acceptance still open.

- R7 source implementation pending native compile, actual transfer captures and risky trade/relay/save acceptance. Exact original trade lighting/typography, motion comparison remain open.

- R6.1 native gate passed 46667593183; visual review of 15499551358 still shows HUD health meter overlapping text and low cargo cell contrast. R7.1 fixes fixed-height meter and border colors; verify actual captures.
- R7 compile failed CS0136 price; R7.1 renamed linePrice. New exact CI must pass all prior and risk gates before declaring stable.

- R7.1 compiled, smoke failed line 584 (HUD not built); fix explicit synchronous test build in R7.2/R8.1, verify CI. WebKit failed in 46669525103; Firefox passed. Exact native audio/visual/input acceptance open.

- R8.1 native successful (46687520537), previous HUD/risk failure resolved. Visual review: home craft and thumbnail oversized due to TextureRect min-size ordering; missing physical launch diorama; R8.2 fixes candidate. Reward UI visual, source full game parity, audio listening, actual touch, save-resume, browser WebKit remain open.

- R8.2 native CI passed. R9.1 candidate fixes missing evacuation/continuation and real route persistence; natural full combat remains unverified. Cryo chassis, ambient particles, exact transition/gesture motion, full mobile and sound listening remain open.

- R9.2 source cryo chassis/atmosphere and quote persistence candidate; inspect native logs. R8.2 art visible, not visual acceptance. Natural combat through 16 sectors still open.

- R9.1 native both runs passed. R9.2.1 backup fixture now uses separate file to avoid expecting a trade profile backup to contain expedition statistics; production write protects good backup from corrupt primary. Repeated recovery gate pending.

- Separate campaign probe candidate uses production Core; all losses remain visible. If no evacuation, workflow fails independently of native build. No claim of full combat passage until results; policy reads exact tactical state, no trading, no visual input.

R9.5 candidate: R9.3 native run 46692217231 completed successfully, including Windows export. R9.3 behavioral workflow 46692201634 passed 10/15 expeditions: scout 3/3, tank 2/3, striker 1/3, vector 3/3, frontier 1/3. Four sector-10 timeouts and one sector-16 death remain open; no human input/trade/visual evidence. R9.4 native was still running when inspected. R9.5 adds bounded original-style hangar demo phases, weapon-specific recoil/charge light and cleanup, and a 15 hull/weapon combination smoke with screenshots. Timing is a native approximation, not measured reference parity. No score increase (46%).

R9.6 candidate: exact corrected R9.5 SHA 20c7a9d2a3648f2938f5f228dc44f0904ecbea44 passed both native runs 46776880245 and 46776869414; zero compiler warnings/errors, G1_R_POINTER_ROUTING_OK, G1_R_HANGAR_DEMO_OK combinations=15, disk/quote restore markers and Windows export. Evidence 15555545765, Windows 15555945002. Prior R9.4/R9.5 failed compilation CS1503 (focus notification long→int); now resolved. R9.6 replaces moving real cargo tiles with pointer-transparent visual flights, source return after invalid drop, bulk transfer per-item visuals, cancellation and actual viewport mouse gesture smoke. Original auto-packing displacement, reduced-motion parity, physical touch, and visual evidence still open. Keep 46% until verified; new CI pending.

R9.7 candidate: audited final 5.08 gameplay/salvage507.js transferPlan/moveTo/preview, not the superseded Cargo465 auto-repacking path. No displaced-neighbour search in final physical workspace; preserve free-footprint rejection and row-major auto-slot orientation fallback. Added explicit native finger ownership, pointer-transparent ghost and exact preview, second-finger isolation, cancellation, emulation guard, pending rotation on desktop drag, and synthetic touch smoke G1_R_CARGO_TOUCH_OK. R9.6 native 46794549790 still running at inspection; no new verified score. 46% remains. Device and visual acceptance pending.

R9.8 candidate: exact R9.7.1 9fb28d2c071923ff3ee1a7714c17a2a3e51292b7 native 46795181188 succeeded, zero errors/warnings, G1_R_CARGO_POINTER_OK and G1_R_CARGO_TOUCH_OK both headless and rendered, Windows artifact 15564370771 and evidence 15563681878. R9.6 native also passed twice. Source 019.part projectile floor lighting (28, 12px, .46 alpha), closest-approach warning (.38s, 14px, 2.4px gradient), .78 invulnerable actor opacity and .14s four hit rays ported. New smoke G1_R_PROJECTILE_PRESENTATION_OK verifies caps, visibility, cleanup and RNG/HP/kills invariance. Additive blend remains an approximation of screen, visual QA and physical device acceptance remain open. No score increase (46%).

R9.9 candidate: R9.8 initial native run 46796211783 failed Hit rays fixture (Godot sibling node names); corrected R9.8.1 46796238277 passed compile, native smoke and virtual-display render at inspection; Windows export not yet confirmed. Original 5.08 source-parts/000.part paint419Wreck and 023.part damage/smoke source inspected. Six atlas-clipped fragments, separate shadows, exact original dispersion/rotation/fade formulas and .72/1.1s lifetime, bounded sparks, ground glow and load-limited ordinary smoke. Source angle uses existing native pivot because original fa not exposed; additive glow approximation, reduced-motion and independent image acceptance open. New smoke G1_R_WRECK_FRAGMENTS_OK verifies wedge area, bounded fragment count, movement, cleanup and invariants. 46% remains pending visual evidence.

R9.10 candidate: source-parts/023.part 5.08 rocket450/lance449/escort445/outpost444 presentation ported. R9.9 native CI still pending at start. Original rocket .52s impact with radial core, ring, 10 sparks, 5 fragments, smoke; actual native .98 radius retained. Lance .42s blue triple trace and per-hit visual events, distinct .19/.20s auxiliary traces. Only Core event labels and per-hit notification changed; no damage/timing/rules changed. Important open original divergence: 5.08 rocket is delayed and radius 38/52px with target radius; native applies immediate .98 radius hit. Do not claim rocket mechanical parity. Source green outpost light approximated with existing gold texture. New controlled fixture and capture, CI pending, 46% remains.
