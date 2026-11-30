# OVERSTACK — Extraction & Permanent Progression
Status: planned extension, not implemented. Baseline: 4.64. Existing roadmap remains intact.

## Design contract
Preserve approved combat HUD, arena backgrounds, existing artifacts and dash. Loot is separate from run artifacts. Permanent purchases unlock equipment choices, not compulsory stat inflation.

## Loop
Fight → physical square crate → reveal random salvage → spatial cargo → optional one-time trade swipe → balanced elite encounter → atomic sale → permanent garage currency. Death before sale loses unsold cargo; banked currency survives. Trade entry consumes the single opportunity; no second sale in that run. Cargo after sale cannot be sold again during that run; disclose this before entry. Proposed: successful final extraction banks remaining cargo only if trade was not used, pending user confirmation.

## Cargo and crates
Initial grid 6×5 (proposal). Footprints 1×1, 2×1, 1×4, 2×2; rotation, collision checks, discard and replacement. No silent loss on overflow. Touch drag and tap alternatives. Crate: square industrial chassis, mechanical locks, lid hinge, reveal, item presentation, pickup. Rarity probabilities provisional: white 55%, green 30%, purple 12%, yellow 3%. Neutral item materials; colored backlight behind item only, masked from item surface. Separate deterministic loot RNG from combat RNG. Distinct item silhouettes and value per occupied cell.

## Trade and economy
Trade route uses existing swipe interaction outside combat. Show cargo value, one-use warning and encounter threat. Scale encounter by sector and combat power, not cargo price. No hidden punishment for rare drops. Atomic transaction keyed by run ID; prevent duplicate credit after reload, double tap or save interruption. Currency icon: machined metallic token with recessed central mark, neutral metal and restrained warm rim; readable at 16–24 px. No paid currency or monetization assumed.

## Garage
Add equipment and ability slots, retain dash. Unlock alternative active skills (shockwave, shield projector, drone command) and weapons (railgun, cluster launcher, gravity cannon). Expensive weapons need distinct anticipation, recoil, impact, sound, mechanical silhouette and attack behavior, not just larger damage. Keep sidegrades viable. Preview in Component Lab at actual combat scale. Garage shows owned/equipped/locked, price and preview; no purchases during combat.

## Incremental implementation
P1: loot schema, independent RNG, grid placement/rotation, persistence and tests; no menu changes yet.
P2: crate art, reveal animation, cargo screen, lab states, mobile visual audit.
P3: one-time trade route, elite encounter, atomic sale, loss/reload tests.
P4: currency art, garage economy and loadout screens, lab sync.
P5: first alternate active ability and weapon; then premium weapons and balance.
P6: paired full runs, economy pacing, device performance, visual audit; continue existing cinematic extraction and gameplay roadmap in parallel sequence, not replace it.

## Acceptance
No HUD/background changes. Old combat seeds match with feature inactive. Grid bounds/overlap/rotation/full cargo tests; rarity distribution tests; sale once, defeat, reload and duplicate credit tests; garage purchase/equip and insufficient funds tests. Screenshots at existing four control resolutions; reduced motion; no fabricated AAA score. Every menu update synchronized with Component Lab. No release claim until actual checks.
