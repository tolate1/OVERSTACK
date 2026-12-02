# G1-R.2 — original projected salvage and player hulls

Candidate implementation; no visual acceptance yet. Previous G1-R.1 Godot native run 46655553726 completed successfully; separate browser visual QA 46655553074 failed. Reference remains exact web 5.08 commit 838342490bbaffc9f954369a7e127081cc0262d9.

## Actual implementation
- Native bake reuses original gameplay/salvage507_art.py::bake507 for all four body/lid layer pairs, exact framing, origin, offset and footprint. All ten physical item types reuse original renderer and transparent bounds, including the 5.07 extras. SHA-256 provenance is recorded for the baked outputs. Shadows are rasterized from the source ellipse formulas (sampled edge coverage), not byte-identical captured images.
- Native world planes use original pixel sizes divided by 50; lid offsets follow both original projected axes, not a guessed GLB translation. Contents retain source cell placement and aspect ratio. Original asset layers draw in body/item/lid order with anchored contact shadow. Domain, cargo persistence and original 620 ms opening duration are unchanged.
- All five original embedded hull textures are asserted and used in the battle scene at original actor size 19*2.45 source pixels. The native rotating 3D hangar and mounted weapon FX transforms stay intact; the temporary gun mesh is hidden only in battle. Original texture UV handedness corrected for the overhead camera. No claim that world movement/input mapping or camera framing has been restored.
- Native smoke now checks all original hulls and crate texture pairs, midpoint/final pose and contents visibility, and captures closed/mid/open frames at exact source times. CI requires those captures and the new art checkpoint.

## Remaining
Actor evolved hull/weapon attachments, exhaust, enemy/boss poses, recoil, lights, armor damage, all HUD/UI, original audio choreography, trading scene and complete camera/input parity remain open. No static sprite substitution is claimed as full animation parity. The visual presentation is not approved until actual rendered evidence is compared. Existing Godot/Unity/web branches and main remain intact.
