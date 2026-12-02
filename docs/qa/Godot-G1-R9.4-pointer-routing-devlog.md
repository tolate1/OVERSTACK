# G1-R9.4 — native pointer routing
Code commit be1fe260812fe9c177574cbc055794d51351fb83. Reference remains original 5.08 at 838342490bbaffc9f954369a7e127081cc0262d9. No changes to the historical branch, art, combat balance or source assets.

## Changes
- Layout-only root Control no longer stops arena input before _UnhandledInput. Hit test uses the SubViewportContainer global rectangle.
- One active touch owns movement; a second finger cannot steal it or cancel it. A mouse press cannot reset an active pilot origin. Pointer motion is bounded using the same screen-axis transform.
- Release outside arena, screen transitions and focus loss release the pilot; focus loss also cancels destination autopilot and engine motion.
- VerifyPilotInput uses actual Viewport.PushInput dispatch (mouse press/motion/release, outside press/release, touch press/drag/release, second finger, screen switch, focus reset, real HUD pause click). This is synthetic viewport QA, not an actual Android/iOS device test. Focus notification is invoked explicitly in the fixture.
- New marker: G1_R_POINTER_ROUTING_OK. Must pass existing native smoke and export too; inspect exact workflow before accepting.

## Evidence at authoring
R9.3 native run 46692217231 reported compile, engine import, native scene smoke and virtual-display render success; Windows export still in progress at inspection. R9.3 campaign probe result not returned by the PR-filtered workflow endpoint. R9.4 CI not yet visible. No new visual acceptance or score increase. 46% remains the existing preliminary weighted score; 0/10 fully accepted.

## Next
Review actual workflow logs and fix any failures, then rendered drag/drop and real-device safe-area/touch tests, exact hangar and source animation parity. Do not equate synthetic events with human or device acceptance.
