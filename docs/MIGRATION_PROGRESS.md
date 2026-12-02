# Migration progress — 2026-12-01
**43% preliminary weighted score; 0/10 domains fully accepted.** See MIGRATION_PARITY_MATRIX.md. Previous 25% informal estimate is not comparable; +18 pp is a change in estimate after new evidence and rubric.

Last technically verified commit dbba28385bb87b7b8f53b8ca5b81cd83cfe2e51a. Native CI attempt 2 [46662313447](https://github.com/tolate1/OVERSTACK/actions/runs/46662313447) succeeded, 0 compiler warnings/errors, all R1–R5 smoke markers and Windows export. Evidence 15496602219, Windows 15495448783, project 15495169226. Browser regression still running at inspection. Screenshots exist but have not been independently reviewed; visual ratings N/A. R6 candidate not accepted yet.

Next: validate R6 and repair failures, then original trade choreography (R7), UI/menus (R8), remaining combat/FX gaps and full run/platform parity (R9). No G2 until all mandatory gates clear.

R6 first CI failed CS0136; fixed in R6.1 candidate. First actual screenshot review performed (native 15496602219 and web Firefox 15497110900, report 131 passed). Visual gate remains open. See qa/Godot-G1-R6-visual-audit-devlog.md.

R7 code candidate added; no change to 43% weighted estimate. Source evidence now includes sealed browser input archive 15495234480. R6.1 exact CI still in progress at inspection, R7 checks pending.

R6.1 5321893f5817397be084b73a395b855aaf23d674 passed exact native CI [46667593183](https://github.com/tolate1/OVERSTACK/actions/runs/46667593183), evidence 15499551358, Windows 15499126926. R6.1 comparison found actual HUD height/contrast defects. R7 ea682034f54cf7097760021ffc004a5b0e203eae failed CS0136 price (runs 46668600820 and 46668585854). R7.1 fixes that collision and fixed-size HUD meter, inventory borders and original rarity colors; adds risk route smoke for 6/10/14 and immutable quote. New CI pending. 43% remains preliminary, 0/10 accepted.

R7.1 native compile succeeded but smoke failed before first capture (HUD uninitialized). R7.2/R8.1 explicitly builds page before assertion; adds original home assets/settings/records/restart, 5-channel audio + original loops and cargo recipes, native mouse/touch pilot. New candidate pending exact CI; 43% unchanged.

R8.1 exact 08a670e2a18957487f947c329ea2a1bff40090d1 passed native CI 46687520537, 0 compiler warnings/errors, all old and new smoke markers, Windows export. Evidence 15508907660; Windows 15508802909. Trade factor 0.25→0.50 based on G1_R_TRADE_RISK_OK and G1_R_TRADE_POSE_OK: weighted score 46%, +3 points. Real screenshot review found home art clipping and missing diorama. R8.2 candidate repairs texture sizing, restores source deck/support and all 30 artifact visuals and reward/supply selection; new checks pending.

R8.2 exact native success 46689207953, reward gates passed. R9.1 route, supply, evacuation/continuation, cycle boss/biome/buyer rules, trial/reroute, cryo annulus and real disk backup tests candidate. Score 46% until verified.

R9.2 candidate: sealed cryo chassis atlas + 24-particle source drift, persistent active quote validation and disk resume/settlement. R8.2 screenshot review confirms fixed launch sizing, reward icons; visual gates still open. CI pending.

R9.1 exact native passed both 46690595559 and 46690613319 (0 compiler errors/warnings, G1_R_EXPEDITION_ROUTE_OK sectors=12 extended=80, G1_R_DISK_RESTORE_OK; Windows export). R9.2.1 isolates backup fixture from prior trade profile and preserves known-good backup when rewriting corrupt primary, includes second-corruption test; adds 46px cryo atlas stroke padding. Score 46% remains unchanged: controlled route and disk proof do not establish full functional parity.

R9.3 candidate: extract shared production expedition flow and legal movement, add independent 15-attempt behavioral QA compiling actual Core sources. No enemy clearing, HP grants or free upgrades; normal battle ticks, earned rewards and supply. Workflow reports failed attempts and exits nonzero if none evacuate. This is informed automated domain QA, not native visual/human playthrough. Score unchanged until results.

R9.5 candidate: R9.3 native run 46692217231 completed successfully, including Windows export. R9.3 behavioral workflow 46692201634 passed 10/15 expeditions: scout 3/3, tank 2/3, striker 1/3, vector 3/3, frontier 1/3. Four sector-10 timeouts and one sector-16 death remain open; no human input/trade/visual evidence. R9.4 native was still running when inspected. R9.5 adds bounded original-style hangar demo phases, weapon-specific recoil/charge light and cleanup, and a 15 hull/weapon combination smoke with screenshots. Timing is a native approximation, not measured reference parity. No score increase (46%).

R9.6 candidate: exact corrected R9.5 SHA 20c7a9d2a3648f2938f5f228dc44f0904ecbea44 passed both native runs 46776880245 and 46776869414; zero compiler warnings/errors, G1_R_POINTER_ROUTING_OK, G1_R_HANGAR_DEMO_OK combinations=15, disk/quote restore markers and Windows export. Evidence 15555545765, Windows 15555945002. Prior R9.4/R9.5 failed compilation CS1503 (focus notification long→int); now resolved. R9.6 replaces moving real cargo tiles with pointer-transparent visual flights, source return after invalid drop, bulk transfer per-item visuals, cancellation and actual viewport mouse gesture smoke. Original auto-packing displacement, reduced-motion parity, physical touch, and visual evidence still open. Keep 46% until verified; new CI pending.
