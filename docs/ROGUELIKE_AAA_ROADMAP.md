# OVERSTACK — PRIORITY 1: roguelike extraction experience
Owner directive 2026-11-30. All unrelated feature expansion is deferred. Single-agent development / self-review / fixes / verification in large batches. Target 9–10/10; mandatory 8 minimum on every applicable domain. N/A blocks acceptance. Preserve approved combat HUD, original biome art, existing hulls, progression and stable saves. Do not rewrite unrelated combat balance or add weapons simply to inflate content.

## Dependency gate P0 — stability and continuity
Before each batch: verified HEAD, recovery branch/tag and portable source artifact; keep migration-compatible saves and source checksums. Run both engines including existing 4.73 cancel, repeat, storage fault, transaction and combat pixel baselines. Real touch and lifecycle (background, resize, interrupted reveal), memory and frame traces on phones required for final acceptance. Never change drop probabilities or bank rules silently.
Current 4.73 Firefox: four test fixture failures restoring Storage.prototype.setItem; pointer cancellation now passed. Correct fixture by returning no function; actual fault injection and recovery assertions retained. Final CI not yet green.

## R1 — world loot encounter (4.74 first slice)
- After real combat and artifact choice, discover a physically placed crate on original arena. Use deterministic separate spawn decision; no change to battle RNG or existing reward probability. Exit is optional, never force the player to loot.
- Readable silhouette/scale, directional contact shadow, ground light, contextual prompt. Ship travels to container; proximity validates access. No remote opening from pause inventory when world crate exists.
- Lock release, lid rotates on hinge, internal light, particles from actual seams. Durable opening transaction before reveal. Repeat tap, skip, reload, leave, death or cancellation must never reroll or duplicate. Reduced motion and keyboard equivalent.
- Initial one-item crate retains legacy loot roll. Later multi-item crate manifests require explicit distribution and economy study. Generate complete contents once; silhouettes of ALL slots, sequential reveal, rarity-specific light/sound, no random rerolls on re-entry. Show remaining items in physical interior, take individual items, keep leftovers until departure; never silently discard. Persist per-item identity, status, room and crate ID. UI distinguishes open, empty, not opened and inaccessible. No fake reveals.
- Evidence: actual encounter video, 4 viewports, touch, keyboard, skip/reload/write-failure, full and fragmented cargo, same seeded loot results, no protected frame regression.

## R2 — inventory tactile puzzle
- One pointer owner, stable node and shared texture; tap/keyboard controls, long press optional; pickup lift + depth shadow, object-space drag, readable valid/invalid ghost, rotation orientation, cancel and restore. Distinct grab, slot, release, rejection, rotation, discard and rarity cues. No repeated heavy PNG embedding.
- Optimize minimal displacement subject to bounds and exact item identity; preview must be same plan committed. Animate only changed items; no overlap after settle. Full cargo: choice to rotate, discard, leave, or retry. Explicit destructive action confirmation for valuable items, no accidental discard. Display value per cell and totals consistently; no spreadsheet-style excessive chrome.
- Stress 30 moves, second pointer, cancellation, touch scroll, device rotate, lost focus, background, quota error, reload. Performance budget: no long tasks during drag under measured normal load, p95 frame ≤20ms on target 60Hz phone as goal, report actual device.

## R3 — trader, risk and economy
- World participant, credible approach, explicit one-sale opportunity. Player chooses bank now or continue; visible reward, threat, risk and opportunity cost. Keep existing defend-transfer objective and bounded reinforcement, evaluate risk tiers separately; cargo price must not silently punish player.
- Physical transfer sequence: clamps, scanning, per-item transfer, actual accepted manifest, synchronized audio; never show a payout before durable commit. Unique transaction ID, retry after storage failure, no double payout on reload, duplicate click, or corrupted save. Defeat loses unbanked cargo; existing final evacuation rule unchanged until explicit balance decision.
- Currency: distinctive modeled metallic token, readable at 16px and hero size, counted animation matching exact credit delta, distinct success sound, optional skip; balance remains correct without animation.
- Test same seeds early vs late sale, low/high-value cargo, different builds, purchase pacing, repeated reload; report results including failures. No arbitrary price/loot inflation.

## R4 — hangar and weapon ownership
- Spatial hangar with deliberate lighting, mounting rails, grounded contact shadow; larger weapon presentation with close-up and combat-scale preview. Build-specific geometry and material palette, mechanical assembly and attachment, readable shape at phone size. No decorative clutter or nested cards.
- Pulse, rail, Tesla retain real mechanics. Per weapon: silhouette, material, mount, preparation, charge, firing, recoil, impact, cooling, mechanical and electrical audio. Preview matches actual firing behavior. Purchase confirmation, installation animation, owned/equipped/locked distinct, affordable and unaffordable state, durable transaction.
- Sidegrades and progression pacing evaluated before new weapon roster. No replacement of approved combat HUD or original backdrops. Component Lab mirrors actual runtime states, not mock pictures.

## R5 — integration, sensory polish and acceptance
- Establish timing/sound language across world discovery, latch, reveal, grab, placement, sale, currency, acquisition, mounting and evacuation. Each action anticipation/action/recovery, interruption safety; audio source, variation, limiting, mute and independent volumes. Distinct rare-item cues without masking common sound. No loudness jumps or redundant glow.
- Real captures and recordings; compare before/after exact SHA. 20-domain AAA benchmark plus per-action score matrix, including texture/material, animation, VFX, sound, performance, functionality, risk/reward, engagement. Each mandatory row ≥8/10; target 9–10. No averages, no invented subjective score. Human natural play sessions, physical phones, repeated seeded progression. No merge until gate.

## First implementation scope
4.74: world crate from current reward handler, contextual approach button, visible flight, proximity gate, transactional opening, world-space hinged animation, silhouette-to-reveal for existing single loot item; preserves existing inventory and trade. New tests for normal reward, actual approach, single opening, reload. Manual free-flight and multiple contents are subsequent R1 substeps; not claimed shipped. 4.73 remains unaccepted until full regression suite passes.
