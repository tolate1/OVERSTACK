# Migration progress — 2026-12-01
**43% preliminary weighted score; 0/10 domains fully accepted.** See MIGRATION_PARITY_MATRIX.md. Previous 25% informal estimate is not comparable; +18 pp is a change in estimate after new evidence and rubric.

Last technically verified commit dbba28385bb87b7b8f53b8ca5b81cd83cfe2e51a. Native CI attempt 2 [46662313447](https://github.com/tolate1/OVERSTACK/actions/runs/46662313447) succeeded, 0 compiler warnings/errors, all R1–R5 smoke markers and Windows export. Evidence 15496602219, Windows 15495448783, project 15495169226. Browser regression still running at inspection. Screenshots exist but have not been independently reviewed; visual ratings N/A. R6 candidate not accepted yet.

Next: validate R6 and repair failures, then original trade choreography (R7), UI/menus (R8), remaining combat/FX gaps and full run/platform parity (R9). No G2 until all mandatory gates clear.

R6 first CI failed CS0136; fixed in R6.1 candidate. First actual screenshot review performed (native 15496602219 and web Firefox 15497110900, report 131 passed). Visual gate remains open. See qa/Godot-G1-R6-visual-audit-devlog.md.

R7 code candidate added; no change to 43% weighted estimate. Source evidence now includes sealed browser input archive 15495234480. R6.1 exact CI still in progress at inspection, R7 checks pending.
