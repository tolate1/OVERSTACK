# OVERSTACK — full-game AAA benchmark (single-agent development and acceptance)

Applies to every candidate, not merely the latest modified screen. Owner decision: one conversation, one agent performs development, art direction, game design, QA, strict self-assessment, correction and final acceptance. No external reviewer, reviewer handoff, separate approval request or reviewer dependency. Scores are explicitly self-assessments, grounded in actual evidence. Historical reviews are archival only.

## Non-negotiable gate
- Minimum 8/10 on **every applicable mandatory criterion and component**; target 9–10. No weighted average, no compensating for weak areas, no rounding upward to pass. The previous weighted categories are superseded by this disaggregated matrix.
- N/A means missing evidence; it is never a pass. Not applicable by design must be justified separately and cannot hide a missing required feature.
- Technical QA, creative assessment, player experience and physical-device performance are distinct gates. Green CI is not evidence of visual quality or fun.
- Protect the approved combat HUD and original location background assets. Compare full control frames and canvas pixels in both browsers at 320×568, 390×844, 430×932 and 1100×820.
- No merge to main before all mandatory quality and regression gates pass in the internal assessment; no closing Issue #2 without owner authorization, no force push. Preserve existing tests and reproducible source assembly.

## Scoring anchors
0: absent or unusable; 1–2: severely broken; 3–4: crude prototype; 5–6: functional prototype with obvious artistic/interaction defects; 7: cohesive but visibly unfinished; 8: commercially convincing at actual gameplay scale, no critical defects in tested scope; 9: exceptional polished execution; 10: reference-quality execution in measured scope. A source-only assessment cannot certify a visual or auditory result. Document the specific evidence and limitation for each score.

## Mandatory domains
| Domain | What to inspect | Evidence required |
|---|---|---|
| Art direction | coherent shape language, palette, world identity, no AI-slop | actual before/after frames across menus and gameplay |
| Geometry & modeling | silhouette, believable construction, scale, articulations, connections | close views and phone-scale views; motion where articulated |
| Textures | texel density, seams, wear logic, detail distribution, no random noise | texture/source inventory and enlarged + native-size frames |
| Materials | distinguish metal, glass, rubber, ceramic, energy; coherent response | reference-matched frames under scene lighting |
| Lighting | consistent key light, contact shadows, occlusion, emissive response | actual rendered interaction frames |
| Graphics | clarity, depth, edge quality, aliasing, composition, readability | native resolution captures; zoom only as supplemental |
| Environment | architecture, biome identity, ambient motion, atmosphere | original biome references and actual scenes; no replacement of protected art |
| Animation | anticipation/action/recovery, weight, timing, mechanical pivots, interruption, reduced motion | real complete recordings with timestamps/frame rate |
| Particles | physical emitter, trajectory, lifetime, scale, layering, budget | isolated effect and dense combat recordings |
| VFX | charge, fire, impact, damage, destruction, readability and synchronization | natural combat and isolated actual game events |
| UI design | hierarchy, spacing, typography, contrast, purposeful controls, no decorative clutter | actual screenshots on all four viewports |
| UX | discoverability, touch targets, gestures, feedback, cancellation, accessibility | real interaction recordings, synthetic and physical tests labeled separately |
| Game design | meaningful choices, core loop, differentiated objectives, replay depth | design contract + full natural expeditions with outcomes |
| Combat design | enemies, bosses, weapon mechanics, telegraphs, counters, skill expression | natural runs with real encounters and build variety |
| Economy | risk/reward, loot value per cell, decision timing, affordability, no exploit | paired seeds and transaction traces; document distribution and sample size |
| Progression | build choices, permanent ownership, sidegrades, meaningful unlocks | acquisition, equipment, death, reload, full run evidence |
| Engagement | tension, pacing, payoff, desire to repeat | natural play sessions and observed player feedback; no retention claims without data |
| Sound | material-specific cues, music, ambience, loudness, mix, unlock/mute/resume | live browser capture + listening on actual hardware; offline samples supplementary |
| Performance | frame times, dropped frames, memory, loading, thermal and touch response | real iOS/Android traces, device model/OS/refresh rate, exact SHA |
| Stability | no data loss, duplicate credit, overlap, dead ends, runtime errors | both browser suites, failure injection, restore and repeated action tests |

## Component matrix
Review every applicable domain above for: boot/title and navigation; main-menu ship and all hulls; HUD (protected regression checks); all biomes (protected art); combat enemies and bosses; artifacts and synergies; ordinary and late dense fights; crate closed/open/reveal; each loot identity and all four rarities; empty/partial/full/fragmented cargo, drag/rotate/reject/retry; trader approach and decision; actual trading combat objective; settlement and currency; garage, every equipped/owned/locked weapon and active ability; reward and evacuation; defeat, pause, settings, persistence; Component Lab. Maintain a row per component/domain with prior score, current score, evidence SHA and link, defect, next action, and status. Uninspected rows remain N/A.

## Design standards from the owner's 4.67 audit
- Build a common material vocabulary from the original ship. Use deliberate construction, joins, wear where handled, recessed mechanical parts, directional light and contact shadows. No random texture noise, decorative gradient stacks or glow as a substitute for modeling.
- Crate: clear lock release, articulated lid, interior illumination, contents reveal, rarity-specific payoff. Loot recognizable by physical silhouette before labels; rarity light behind the item, not a colored surface.
- Cargo: held/previewed/invalid/committed/cancelled states; inertia and contact feedback, distinct item trajectories, actual destination previews, no overlap or duplication. Auto-packing is a functional spatial mechanic, not an Excel grid with decoration.
- Trade: a physical participant in the world, a distinct gameplay objective rather than another ordinary fight, meaningful one-use decision, real consequence for failure. See extraction contract for proposed hold/transfer objective and fairness.
- Garage: sense of ownership; physical mounting, different weapon silhouettes and attack mechanics, differentiated anticipation/recoil/impact; dash stays independent from active equipment.
- Each meaningful action has anticipation, action, recovery and aligned sound/lighting. Effects originate at the physical source. No indiscriminate particles or cosmetic movement as proof of quality.
- Evacuation: coherent with original locations, cinematic exit and reward sequence without misleading rewards.

## Historical evidence, not current candidate scores
Owner-supplied preliminary 4.67 internal visual audit: textures/materials 4, cohesion 4, crate/loot 5, cargo 5, trade visual presentation 3, garage/weapons 4, typography/composition 5. Dynamic animation, sound, balance and performance N/A in that audit. These are supplied historical judgments, not independently verified or rescored here.
Independent Reviewer at b97086a: [static/component assessment](https://github.com/tolate1/OVERSTACK/pull/1#issuecomment-7271953817), [expanded assessment](https://github.com/tolate1/OVERSTACK/pull/1#issuecomment-7272128879). Animation 5.5; static VFX/light 5.5; sound implementation 5; gameplay loop design 6; performance proxy 6; tested functionality 7. These are scoped historical scores, not current scores or device certification. Current art scores must be based on fresh candidate evidence.

## Single large iteration: implement → inspect → score → correct → retest → deliver
1. Read exact HEAD, open PR/Issue, last findings and prior artifacts. Separate observed evidence from proposals.
2. Fix blockers first; then implement a substantive art/gameplay slice. Preserve protected assets.
3. Build losslessly, parse scripts, run existing and expanded regressions, synchronize Lab.
4. Capture actual frames, complete motion, audio, natural expeditions and performance traces. Compare with prior candidate and reference. No generated concepts as game screenshots, no short/forced combat as full natural run.
5. Record individual domain and component scores with links to exact candidate and evidence; tag missing evidence N/A, list critical defects and concrete fixes. Report technical tests separately.
6. Correct each deficiency found, retest affected features and regressions, and repeat inside the same work session as far as available evidence permits. Group substantive related changes; do not stop after a cosmetic pass or ask the owner to approve intermediate steps.
7. Commit to candidate branch; record SHA, CI, artifacts and exact evidence. Deliver one consolidated user report with actual game screenshots, animation/audio links where available, the strict complete benchmark, previous/current scores, remaining deficiencies and next scope. Do not send a prompt to a separate reviewer. Internal acceptance requires every mandatory criterion >=8/10 and passing regression gates. Do not claim unfinished or unverified work as accepted. Report blockers honestly if tools or physical hardware are unavailable.

## Current checkpoint
Candidate code SHA 1c69e52309d2fda44834aed0087e50bbab05c10c. PR run 46394647622: Firefox 46/46 confirmed by job logs; WebKit completed with failure. Candidate not accepted. Both jobs passed source assembly and JavaScript syntax check. Current visual/auditory/physical-device scores are not established in this documentation pass. No new screenshots or recordings were inspected in this pass.

## Priority review scope
Roguelike extraction loop is the active quality program: see ROGUELIKE_AAA_ROADMAP.md. For every action independently inspect anticipation, main action, recovery, physical source, visual and audio evidence, cancel/reload, functional correctness and mobile performance. Whole-game regression gates remain mandatory. No N/A passes.
