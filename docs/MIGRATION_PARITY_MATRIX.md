# OVERSTACK 5.08 → Godot parity matrix
Reference 838342490bbaffc9f954369a7e127081cc0262d9. 100 points across ten domains. Coarse rubric: 0 missing; 0.25 candidate/limited evidence; 0.50 partial subsystem smoke with substantial gaps; 0.75 full functional parity, visual acceptance pending; 1.00 verified all acceptance criteria (visual >=8/10 and functional parity). All independent visual ratings currently N/A. No domain fully accepted.

| Domain | Weight | Factor | Earned | Evidence and remaining gap |
|---|---:|---:|---:|---|
| Domain, saves and progression | 12 | 0.50 | 6.00 | Native smoke first sector and partial trade only; full campaign and persistence matrix open. |
| Environment, camera and movement | 10 | 0.50 | 5.00 | R2/R3 asset and camera checks passed; mobile and reference comparison open. |
| Player/enemy/boss art and motion | 12 | 0.50 | 6.00 | 767 baked poses and basic runtime pose/armor checks passed; dynamic modules, rotors, exact motion open. |
| Combat, AI, weapons and artifacts | 10 | 0.50 | 5.00 | First encounter simulation and controlled boss warning tested; full roster/tactics parity open. |
| Combat VFX and audio | 10 | 0.50 | 5.00 | R5 smoke passed; full authored FX and audio parity open. |
| Crates, loot and inventory | 10 | 0.50 | 5.00 | R1–R5 opening/transfer smoke passed; R6 candidate not yet tested. |
| Trading, contracts and economy | 12 | 0.25 | 3.00 | Partial sale smoke exists; original choreography and complete parity not demonstrated. |
| Main UI, hangar and screen motion | 8 | 0.25 | 2.00 | Basic native implementation; no original appearance/motion acceptance. |
| Responsive input and mobile | 8 | 0.25 | 2.00 | Keyboard axes checked; real touch and safe areas open. |
| Build, regression and optimization | 8 | 0.50 | 4.00 | Native build/smoke/Windows export passed; full expedition, platform and benchmark acceptance open. |
| **Total** | **100** | | **43.00** | |

Prior 25% was an unweighted estimate before successful R5 CI. 43% is the first coarse weighted estimate; the difference is not a measured like-for-like improvement. Keep it fixed until new evidence changes domain factors. R6 is a candidate.
