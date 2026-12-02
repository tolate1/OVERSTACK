# G1-R.3 — original engine trails, merchant and interaction

Reference: exact 5.08 web commit 838342490bbaffc9f954369a7e127081cc0262d9. Previous R2 ac51da8 native run 46658252909 failed after two seconds, runner_id=0, no steps or artifacts. Browser build also failed. Logs return BlobNotFound; no evidence of a source compile or runtime failure, nor of success. Do not waive tests.

- Ported actor() radial engine glow and original two quadratic exhaust paths, original idle/moving lengths, per-hull mount offsets and gradient stops. Implemented as native gradient meshes; tessellation/color interpolation is not byte-exact canvas rendering. Added original hull invulnerability opacity.
- Reused original merchant top renderer and shadow formula, 85-source-pixel width, original four buyer color marks. Retained existing settlement domain and native transfer rules. Empty cargo now opens the merchant UI without permitting a sale.
- Restored 5.07 click-to-approach for crate/trader from a distance, stop at original approach radius, manual steering cancels approach. Corrected screen X mapping for overhead camera in keyboard and touch movement; domain positions unchanged.
- Inventory/drag preview now use original cropped item art. Reopening an already open crate no longer plays the opening cue again.
- Added real engine smoke assertions for idle/moving exhaust, camera-projected right/up movement, original merchant and empty hold negotiation, plus frame captures. Automated tests for this revision still pending. Full original effects, dynamic hull modules, enemies, bosses, HUD, sale choreography, audio and mobile visual parity remain open. No new content or engine swap.

Progress reporting: previous overall estimate 25%; hold at 25% until an exact native run passes. No visual quality acceptance without actual comparison.
