# R7.1 — review fixes and risk regression
- R6.1 exact native run 46667593183 passed; evidence 15499551358 visually inspected against browser 5.08.
- Both R7 native builds failed at ExpeditionGame.cs CS0136 price. Renamed receipt-local variable.
- Replaced theme-constrained ProgressBar with explicit 5px HUD draw control; assertion prevents overlap. Restored source grid outline and rarity colors, selected trade indicator. Settled large crate capture after reveal.
- Added controlled risky-buyer scenarios for sectors 6/10/14, 40% gate, initial and reinforcement counts, relay partial hold retention, no credit/cargo loss on two-click abort, rejection of modified quote. Requires G1_R_TRADE_RISK_OK. Does not replace natural expedition/pointer/motion acceptance.
- Last verified 43% estimate, no visual acceptance increase; new CI pending.
