# R9.8 — original projectile lighting and hit feedback
Source original 5.08 at 838342490bbaffc9f954369a7e127081cc0262d9, source-parts/019.part artLights() and draw(). No changes to Core combat, collision, economy or assets.
- 28 bounded source-order projectile lights, 12 source pixels radius, .46 alpha. Reuse existing baked warm gradient.
- Reusable warning trace with exact closest-approach horizon and threshold, no prediction while invulnerable. Does not change damage or AI.
- Original .78 hull alpha during invulnerability; four 3px hit strokes for .14s in damage feedback. Existing damage numbers retained.
- New native fixture adds test projectiles temporarily, verifies limit/visibility/cleanup and unchanged RNG, HP, kills; captures projectile_light_and_warning and invulnerable_hull. Not a natural playthrough or independent visual acceptance.

R9.8 candidate: exact R9.7.1 9fb28d2c071923ff3ee1a7714c17a2a3e51292b7 native 46795181188 succeeded, zero errors/warnings, G1_R_CARGO_POINTER_OK and G1_R_CARGO_TOUCH_OK both headless and rendered, Windows artifact 15564370771 and evidence 15563681878. R9.6 native also passed twice. Source 019.part projectile floor lighting (28, 12px, .46 alpha), closest-approach warning (.38s, 14px, 2.4px gradient), .78 invulnerable actor opacity and .14s four hit rays ported. New smoke G1_R_PROJECTILE_PRESENTATION_OK verifies caps, visibility, cleanup and RNG/HP/kills invariance. Additive blend remains an approximation of screen, visual QA and physical device acceptance remain open. No score increase (46%).
