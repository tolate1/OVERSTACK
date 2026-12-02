# G1-R.5 — source-derived native combat effects

Reference 5.08 commit 838342490bbaffc9f954369a7e127081cc0262d9. R4 run 46661537162 completed with runner_id=0, no steps after two seconds; no compile or screenshot evidence. Overall expert estimate held at 25%.

## Candidate implementation
- Original projectile gradient, velocity-scaled .085 s tail, .025 s core, 5/2.2 px widths and 2.8 px head. Native geometry replaces old box bullets.
- Original draw() shot start/end, heavy/fast hull trace width and palette, three-layer rail beam, five-segment electric bolts, source light gradients. Native additive light approximation instead of exact Canvas screen compositing.
- Original smokeArt454() baked from the actual source with the old renderer; native paintSmoke454 timing and scale. Actor lights use original radius/intensity; shot/kill lights fade. No new runtime browser.
- Kill rings, radial sparks, dash trail, floating damage and critical text, original wreck pose/duration. Wreck breakup and spark motion are approximations, not full original fragment animation; ordinary death particle burst, precise hit feedback, recoil and boss reactor effects still outstanding.
- Native bounded effect lifetime list (100 max, specific group caps, no combat RNG consumption), resets on sector rebuild; visuals update only in world/reward. Hangar mounted preview remains unchanged. Battle uses source-style beams rather than the previous GLB muzzle box effects; exact mounted muzzle reconciliation remains open.
- New hit-number callback encodes dealt damage in the existing FX delegate; does not change domain damage. Verify native call sites and any external consumers before full acceptance.
- Smoke checks creation, lifetimes, actual captures and cleanup. No current runtime evidence, no production release.

## Remaining
Exact original FX/chassis feedback, all distinct artifact and weapon effects, original audio choreography, loot/UI drag animation, trade and full camera/input/phone parity. Continue visual comparisons before assigning acceptance scores.
