# OVERSTACK 5.08 → Godot parity matrix
Reference 838342490bbaffc9f954369a7e127081cc0262d9. 100 points across ten domains. Coarse rubric: 0 missing; 0.25 candidate/limited evidence; 0.50 partial subsystem smoke with substantial gaps; 0.75 full functional parity, visual acceptance pending; 1.00 verified all acceptance criteria (visual >=8/10 and functional parity). All independent visual ratings currently N/A. No domain fully accepted.

| Domain | Weight | Factor | Earned | Evidence and remaining gap |
|---|---:|---:|---:|---|
| Domain, saves and progression | 12 | 0.50 | 6.00 | Native smoke first sector and partial trade only; full campaign and persistence matrix open. |
| Environment, camera and movement | 10 | 0.50 | 5.00 | R2/R3 asset and camera checks passed; mobile and reference comparison open. |
| Player/enemy/boss art and motion | 12 | 0.50 | 6.00 | 767 baked poses and basic runtime pose/armor checks passed; dynamic modules, rotors, exact motion open. |
| Combat, AI, weapons and artifacts | 10 | 0.50 | 5.00 | First encounter simulation and controlled boss warning tested; full roster/tactics parity open. |
| Combat VFX and audio | 10 | 0.50 | 5.00 | R8.1 13 source cargo cues baked and routing passed; listening, limiter, exact FX and motion parity remain open. |
| Crates, loot and inventory | 10 | 0.50 | 5.00 | R8.1 opening, grid clamp, transfer and large crate smoke passed; real drag/touch and exact visual comparison still open. |
| Trading, contracts and economy | 12 | 0.50 | 6.00 | R8.1 exact native smoke passed safe partial sale, original pose and all three risky relay/abort fixtures. Full natural run, save-resume and visual motion still open. |
| Main UI, hangar and screen motion | 8 | 0.25 | 2.00 | R8.1 menu art/settings smoke passed; actual home screenshot shows texture clipping, fixed in R8.2 candidate. Reward/supply and hangar acceptance open. |
| Responsive input and mobile | 8 | 0.25 | 2.00 | Keyboard axes checked; real touch and safe areas open. |
| Build, regression and optimization | 8 | 0.50 | 4.00 | Native build/smoke/Windows export passed; full expedition, platform and benchmark acceptance open. |
| **Total** | **100** | | **46.00** | |

Prior 25% was an unweighted estimate before successful R5 CI. 43% is the first coarse weighted estimate; the difference is not a measured like-for-like improvement. Keep it fixed until new evidence changes domain factors. R6 is a candidate.

2026-12-01: 46% (+3 points compared with the same 43% rubric) after successful R8.1 native run 46687520537. Only trade factor raised; no accepted visual domains. R8.2 candidate not yet scored.

R8.2 reward assets/selection smoke passed 46689207953; R9.1 controlled route/disk restore candidate not yet scored. 46% remains current.

R9.1 controlled route across 12 battle sectors, extended plan indices 17–80 and real isolated disk restore/backup gates passed twice. Domain remains 0.50 until natural full run and complete persistence parity. R9.2.1 pending; 46% unchanged.

R9.23 candidate: R9.22 campaign 46804924070 passed; native 46804924082 compile, smoke, render passed at inspection. Reference 023.part enemy421/paintDeploy421/cloak421 and 000.part tacticalZones. Port engineer deployment 1.1s, alternating 48px locked placement, two turrets per engineer/four living total, recheck cap at completion, turret 1.35s initial cooldown; fallback .75s shot. Turret 165px lane/8px half width, .95s preparation/2.45s recovery; chameleon persistent cloak, 55px reveal threshold, 145px activation, fixed 32px ambush disk and 1.05s wind/2.1s recovery. Share cloak predicate among directed target selection, lance and fire designation. Native source atlas ghost/airborne turret and placement guide, source timing with approximate screen-space height and impact. Replace obsolete generic enemy fallback. Controlled domain/native fixtures, five captures. Remaining original area-effect target eligibility, spawn RNG, exact warning and cinematic effects, boss variants, whole combat tick and visual acceptance remain open. 46% remains pending CI.

R9.24 candidate: R9.23 campaign 46805431850 passed; native 46805431840 compiled at inspection. Audit 000.part tacticalTick/tacticalHit, 022.part spawnWave, 023.part bossTick422/bossZones422/miniTick424/enemyTickCore420. Restore mini spawn cooldown 2.1s, decrement during .85s introduction, source lane end rules, source close radius in repeated stages and during phase shift, distinct reinforcement offsets/cooldowns for classic/tactical/late bosses, source movement bounds/retreat speeds and mini aim clamp. Boss projectiles retain swept collision but use original 14px hit threshold; old saves lack source tag and retain legacy behavior. New roster fixture covers 12 variants, phase transition and repeat cycle. No visual acceptance; full spawn/encounter RNG, damage-at-spawn snapshots, exact phase effects and source global tick order remain open. R9.24 CI pending; coarse score 46/100 unchanged.

R9.25 candidate: R9.24 campaign 46805793642 passed; native 46805793652 compiled at inspection. Source 022.part spawnWave/spawnOne/encounterUnit/encounterTick and 024.part arrival marker drawing. Restore source formations, random distant spawn and forced placement RNG consumption, first-sector dart cooldown, hunt elite, warning .8s before reinforcement, minimum .65s lead even after early clear, fixed farthest original eight arrival points, staggered initial cooldowns. Persist warning coordinates and timer, no duplicate spawn on restore. Native bounded marker/countdown meshes and arrival effect approximation. Keep existing native player entry coordinate for cargo/route regression isolation; source y350 start and exact RNG initialization, damage snapshots, remaining direct-spawn modifier differences and global tick ordering still open. Domain/native fixtures and three captures; new CI pending, 46/100 unchanged.
