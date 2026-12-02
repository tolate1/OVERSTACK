# R6.1 — first actual visual review and compile fix (2026-12-01)
R6 native run 46666592788 failed at C# compile, CS0136 twice (local y collision in BuildPage switch). Same failure in run 46666577906. Scope cargo case explicitly; keep all smoke gates.

## Evidence reviewed
R5 native artifact 15496602219, 16 480x854 captures. Original browser Firefox artifact 15497110900 (131-case report passed), from same R5 source snapshot; original web source unchanged by Godot port. Compared combat and salvage/trader UI screenshots, different deterministic states so not pixel-diff acceptance.
- Arena aspect/scale 4/10: native arena 480x545 and camera size 11.5 rather than original 360:520 battlefield at dnaFit; huge bottom void and excessive lateral view. Fix native 480x854 view to 462x668 at x9,y86 and 10.4 vertical units, matching source fit, within rounding. HUD moves original sector/time to top, HP and dash to bottom, source-inspired colors, original dynamic values.
- Combat HUD visual 3/10: previous version lacked timer, danger and sector fraction, oversized grey HP bar. New HUD candidate remains to be reviewed; original animated build, threats and other details still absent.
- Physical crate opening N/A: old three capture fixtures placed player directly over crate, hiding lid/body. Correct capture fixture to original 54px approach standoff; merchant fixture similarly 70px. Do not treat identical obscured screenshots as proof of animation parity. No forced teleport during gameplay.
- Cargo workspace old R5 visual 4/10: missing original tier/borders and compact panels; R6 candidate addresses part, exact screenshot/motion pending.
- Trader art 6/10 provisional: original top asset visible but previous capture player overlaps transport; original trade UI and full effects N/A. No formal independent acceptance.
- Hangar original parity N/A, native screenshots show current simplified ship and fixed beam preview, need exact original comparison.
No increase above 43% weighted score. All formal acceptance ratings remain N/A until matched screenshots/animations and actual interaction tests. CI requires original arena projection and all existing smoke markers. 
