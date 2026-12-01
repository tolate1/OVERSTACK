# G1-R — restore original OVERSTACK, not a redesign

**Status: BLOCKED — visual/motion parity not demonstrated.** The G1 Windows export succeeded, but this is not art acceptance. User reports loss of original graphics and animation. Stop Hangar 2.0/module expansion until restoration. No main merge, no deletion of working browser/Unity/Godot revisions.

## Source of truth
- Pre-migration web snapshot: `838342490bbaffc9f954369a7e127081cc0262d9`. Its sealed OVERSTACK.html inputs hash to `b3f94607528b40a1a07adb0a7dd21e1faa45d63086638f659e21945a44d4ef68`. The current branch contains those exact same manifest inputs. Treat the pre-migration assembled game and actual captures as the fidelity reference, not Unity U1.3 or the new Godot G1 look.
- G1 native checkpoint: `22f9e2112e30c56f065dfec456b0445711f1dbd5`; evidence run 46652550416. Functional engine tests do not measure art or motion.

## Verified missing/simplified systems
| Reference implementation | Godot regression | Recovery |
| --- | --- | --- |
| `draw()` in source-parts/019.part: dnaGrounds, camera fit, HUD edge fades, biome art and cryo particles | Reconstructed flat panel deck with generic lighting, different viewport | Extract exact terrain, preserve fit, HUD transition and overlays |
| `actor()` in source-parts/010.part: renderedActors, sprite pose, evolvedHull, per-actor shadows, recoil, engine trails, artifact modules | New GLB approximations, generic orientation and simple muzzle bars | Preserve original actor artwork and motion; rebuild layered equivalents only against original captures |
| `reactor430Local`, `kinetic431Local`, `armorArt425`, `paintArmor425`, `paintSmoke454` | Mostly static hardware, generic warning and impact meshes | Restore individual animated hardware, armor damage stages, smoke and local glow |
| `feelPaint`, `feelRecoil`, artLights and distinct artifact painters | Simplified generic lines/rings and gadget models | Port original timing, curves, colors, recoil and particle behavior |
| Original physical crate/loot, trade approach and settlement animations (patches, extraction468/469, trade470) | Basic camera zoom, sliding lid, simple fades and receipt count-up | Restore original choreography, easing, item weight, feedback and sale sequences |
| Original home/HUD/garage/field screens | New temporary Control layouts | Restore hierarchy, typography, color, density, visual state transitions; no redesign without approval |

## First restoration implementation
- `Tools/recover_original_art.py` extracts all 5 embedded JPEG biome images and 12 PNG actor renders, validates sealed source hash, writes per-asset SHA-256 provenance, without repainting. All images enter the native asset pipeline. The 12 actor images are recovered reference assets, not yet wired into battle rendering.
- `OriginalArt.cs` uses original terrain texture as native world surface at source scale 1/50, UV mapped from original draw position (-80,-180,520,880). Imported 3D actor/cargo and mechanics remain. Unshaded floor preserves baked lighting; dynamic shadow composition and original camera/HUD geometry still open.
- Reference workflow captures exact pre-migration browser screens and motion using existing real QA scenarios. Native smoke captures initial arena. Neither a capture nor a passing build proves visual equivalence.

## Acceptance and sequence
1. Freeze exact original home, combat, reward, crate approach/opening/reveal, drag/drop, buyer arrival, transfer/interruption, receipt and weapon sequences. Save actual source and native frames plus motion, not generated mockups.
2. Recover original biome framing and layers, then the original five hulls and individual enemies/bosses. Keep existing meshes where they match; source raster art is valid native Godot art if it preserves the look. Do not silently substitute new models.
3. Restore original light, shadows, exhaust, recoil, sparks, trails, damaged armor, animated boss hardware, transitions, audio timing. Restore HUD and all meta UI against the original.
4. Compare at same viewport, seed, sector, state and motion time; reference video plus native video or frame sequence. Rate each mandatory original scene/animation independently; N/A for untested. Visual parity is mandatory (at least 8/10 per criterion, no material regression relative to original). A functional smoke green cannot waive it.
5. Resume new content only after visual and interaction acceptance. Preserve Godot native engine and CI; don't migrate again to fix an art regression.
