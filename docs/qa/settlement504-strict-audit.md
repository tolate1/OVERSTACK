# Art Lab 504 — measured layout correction and interaction coverage

Evidence: exact 503 commit 7ffc969, run 46587963447. Firefox preview and browser passed, 12 actual frames inspected (artifact 15458361486) at 320×568, 390×844, 430×932. WebKit failed in original-frame locator screenshot with 29.766s timeout waiting for element stability; cause unproven. No full pass.

| Criterion | 502 | 503 | Defect |
|---|---:|---:|---|
| Raster clarity | 5 | 7.5 | improved, material edges still fairly soft |
| Currency identity | 3 | 7.5 | nested diamond now matches ledger symbol, gold rim differs |
| Emblem | 4 | 7 | recognizable diamond; no longer menu-like |
| Mechanism detail | 7 | 7 | joints and supports still basic |
| Materials | 6 | 6 | little material separation; no lighting/material redesign |
| Shadows | 6 | 7 | less diffuse, still approximate |
| Composition | 5 | 5 | failed: whole panel stretched by generic #panel>section flex:1 |
| Copy | 5 | 7.5 | removed repeated confirmation, small header still secondary |
| Amount | 8 | 8 | legible at all three tested widths |
| Motion / sound / real device | N/A | N/A | no continuous runtime evidence, listening or actual device traces |

Measured 503 panel height 546/822/910 while stage heights 292.60/404.62/409.20. Blank area moved below action, not eliminated. Exact assembled 4.99 CSS contains #panel>section,#panel>div{flex:1;min-height:0}. 504 explicitly overrides flex to 0 1 auto on new mode only, preserves centering, tests final button-to-panel padding (within 3px), flexGrow zero, centered margins and actual hit test. No global styling or runtime asset changes. Same 503 geometry, no new art score claimed. Full desktop 1100×820 added. Fixed screenshot clips with exact iframe/viewport bounds and PNG dimension verification replace element stability wait; does not conceal WebKit failure or guarantee resolution.

Preview now replays actual 25 baked poses on a 1050ms verification/release/credit clock, final receipt remains unchanged. Tests monotonic displayed sum and pose index, endpoint, live skip, original switch, reduced motion, receipt disclosure and actual button hit. Video recorded in browser and RAF callback trace captured; this is synthetic replay, not real-game playback, FPS or audio proof. Nominal decoded frame budget 25×384²×4=14,745,600 bytes (14.0625 MiB), hard ceiling 16 MiB for prototype frames alone. Actual browser memory/CPU/thermal/device performance still N/A. No integration, no main merge, no acceptance. Runtime 4.99 remains verified full functional candidate. All other whole-game components remain unreviewed in this scope.
