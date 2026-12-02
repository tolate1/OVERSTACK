# G1-R.1 — restore 5.08 in-world crate continuity

Status: implementation candidate, NOT visual acceptance. New runtime checkpoint: `f3cd7477a576aab6e721862cbecf0f1419ae04db`. Native workflow [46655553726](https://github.com/tolate1/OVERSTACK/actions/runs/46655553726) was queued when inspected. Do not mark the gate complete without real rendered comparison.

## Verified lineage and recovery source
- Web 5.08 final branch HEAD: `838342490bbaffc9f954369a7e127081cc0262d9` (dev/5.08-trade-rework).
- Godot prior HEAD: `8a232e3affd9bf3a1e37aac325ca54185363b8c7`. GitHub comparison returned 118 commits ahead, 0 behind, and only added migration files; original browser sources, patches, authoring code and audio are still intact.
- Important distinction: `b3f94607528b40a1a07adb0a7dd21e1faa45d63086638f659e21945a44d4ef68` seals raw assembled base chunks, not the fully patched 5.08 candidate. `assemble.py` applies subsequent layers and prints the final candidate SHA-256. Use the complete build at the pinned commit for comparison, not the raw chunk concatenation.
- 5.08 is the fidelity target, not proof of an already accepted AAA release.

## Actual code change
Source: `gameplay/salvage507.js` functions paint, paintCrate, interact, tickSalvage.
Target: `GodotProject/ExpeditionGame.cs`.
- The same crate is visible from combat entry through cleared sector; no delayed appearance after wave completion.
- Original linear timeline: stationary through 120 ms, 390 ms slide, fully open at 510 ms, dual-inventory transition at 620 ms. Skip finishes the visual pose; persistent opening and ownership remain separate.
- Keep the same world camera, HUD and framing while opening; removed the new close-up zoom and standalone opening caption.
- Physical contents appear once the lid is beyond 62% open, independent of identification. Inventory ownership/reveal validation unchanged.
- Native smoke asserts visible closed crate at combat entry, 0/0.5/1 lid poses at original timestamps, unchanged camera position and size, full lid pose on cargo transition. Runtime execution still unverified for this exact revision.

## Next mandatory recovery batches (block G2)
| Batch | Exact reference | Required native work / evidence |
| --- | --- | --- |
| R2 Original crate art | gameplay/salvage507_art.py::bake507 and paintCrate | Reuse 4 exact authored body/lid layer pairs, projection origin, footprint and offset. Preserve shadow, placement, all item footprints, clipping, color. Compare closed, .315 s and .510 s frames. Current GLBs still not accepted art. |
| R3 Hulls and camera | source-parts/010.part actor(), source-parts/019.part draw()/dnaFit | Wire recovered original five hull renders into battle; map scale/orientation, per-actor shadows, exhaust and recoil. Maintain mount points and weapon effects; do not replace hangar with static images. Five terrain textures and twelve actor assets are extracted, not proof of full fidelity. |
| R4 Enemies and bosses | actor(), sprite(), enemyPose420, armorArt425, reactor430Local, kinetic431Local | Port authored enemy poses and boss phases, animated hardware, armor damage, cloak, exhaust and warning shapes. Capture all roles and boss states; exact static asset alone is insufficient. |
| R5 FX and audio | feelPaint, feelRecoil, paintSmoke454, artLights, extraction468 polish and cargoCue473 | Recover original layers, timing and easing, projectile/weapon signatures, dash, wrecks, hit feedback, synth cues and original audio mix. Current generic lines/rings are placeholders. |
| R6 Dual inventory | gameplay/salvage507.js, salvage507.css, cargo patches | Same source/destination grids, exact drag anchor, rotated ghost, rejected return, reveal animation, take-all, durable save/rollback, phone input. Compare actual pointer paths and frame sequence. |
| R7 Trading | gameplay/trade508.js/css, trade470.part, patches/physical505.py | Empty-hold merchant access (currently blocked), buyer presentation, actual transfer choreography, relay interruption, selected goods only, abort/retry/receipt and repeated merchant stops. Compare source/native paths; no duplicate credit. |
| R8 UI and full run | complete assembled 5.08, qa.py | Home, combat HUD, rewards, garage, contract selection and debrief; fit and responsive layouts. Run matched scenarios and real full expedition, no fixture-only quality claims. |

Each visual and interaction criterion remains N/A until actual source/native screenshots and motion are independently reviewed. A build or smoke pass alone does not establish parity. Preserve all old branches and main; no new content or new engine migration before acceptance.
