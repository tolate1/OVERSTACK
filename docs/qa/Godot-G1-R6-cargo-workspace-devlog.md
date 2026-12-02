# G1-R.6 — salvage workspace recovery
R5 exact commit dbba28385bb87b7b8f53b8ca5b81cd83cfe2e51a passed native CI 46662313447 attempt 2. Zero compiler errors/warnings, baked 59 atlases/767 frames, headless and Xvfb native smoke passed, Windows export succeeded. Evidence 15496602219; Windows artifact 15495448783. Screenshots exist, no independent visual acceptance.

Reference 5.08: gameplay/salvage507.js and .css at 838342490bbaffc9f954369a7e127081cc0262d9.
- Source rarity scan delays .21/.28/.39/.54 s, reveal animation .18/.25/.34/.50 s and brightness keyframes. Skip does not replay per-item sound.
- Actual hold heights instead of fixed y coordinates, shared grid scale, scan strip and occupancy, source palette, selected borders, rarity badges, price, hidden state and original item art.
- Grab-point anchored native drag preview, original source opacity .30, rotated silhouette and footprint; clamp destination cells, verify occupancy before atomic transfer. Item transfer motion .18 s; native cubic easing approximates source.
- R rotates held or selected item; blocked in-place rotation selects pending orientation for the next transfer. Explicit rotated automatic placement does not silently rotate back. Two-step discard in cargo-only screen, no-space feedback.
- Smoke checks scan delay, edge clamp, large crate bounds and cargo ownership; rendered capture cargo_large_crate.
- Remaining: real pointer/touch testing, original CSS gradients and stripe/dashed borders, precise grab sound and motion parity, reduced motion and responsive safe areas. No visual acceptance.
