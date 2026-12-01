# OVERSTACK — MASTER ROADMAP / GAMEPLAY REBUILD
**Revision 1 · 2026-12-01 · 5.07–5.12 · Status: proposed implementation specification based on owner playtest, not shipped.**

## 0. Authority, evidence and working rules

This document supersedes the earlier *implementation direction* for R1–R5 in docs/ROGUELIKE_AAA_ROADMAP.md wherever they conflict. Keep that file as an historical record, not a reason to preserve the rejected one-sale/one-item mechanics. Owner's latest playtest of 5.06 is the product acceptance evidence. The owner asks for a full rebuild, not another series of QA-only releases.

Evidence: seven supplied gameplay screenshots in chronological groups: (1–2) sector 05/16 after combat, ship approaches crate with a large two-line floating button; crate appears as a separate raster object on the room background; (3–4) one 2×2 power unit worth 95 credits is shown twice in a one-item manifest and pending card; empty 6×5 cargo grid is visually very faint; an attempted drag gives "Предмет не помещается в выбранные ячейки" despite the empty grid, but exact pointer position was not captured; (5) 235 credits in cargo, two items occupying 6/30 cells, repeated crate/manifest/inspector surfaces, large unused lower area; (6) merchant transfer at 57% with a circular hold zone, transport, one carried item; (7) settlement +95, garage balance 715, enormous empty stage, machine and receipt. Owner additionally reports one-use merchant, boring interference, awkward back/action controls, locked weapons cannot be inspected, and garage routes directly into weapon purchase before hull selection. Static screenshots cannot establish animation timing, input causality, or audio quality. The drag problem is a reported/reproduced user experience requiring diagnosis, not a proven packing-engine defect.

Verified code baseline: branch dev/5.06-contract-expeditions, commit 2c45b908e091c479018e185f9d2ba5c5d1bbeb1f. GitHub Actions 46605106345: build succeeded, Firefox succeeded, WebKit cancelled; do not call this fully accepted. Existing portable build is a useful recovery point. Previous 5.04 fully passed automation but the user playtest demonstrates that green automation does not imply good game design.

Protect original combat HUD, responsive portrait combat area, existing ship and biome art until deliberate replacement, save ownership and banked credits. Design new subsystems coherently; avoid piling more duplicate wrappers onto the old screens. Retain sealed source inputs and their reproducibility until a controlled migration is approved. A playable HTML + assets or self-contained portable HTML must accompany each gameplay batch. No merge to main solely because CI passes. QA supports production; it does not substitute for production. No unrelated test-only batches. Keep the last playable build available. Do not invent completed tasks, visual ratings or footage.

Priority: P0 = core experience blocker, P1 = content/depth, P2 = subsequent enrichment. All numerical rules below are first-pass tuning proposals, not validated economy or promises of final quantities. Owner can change them after a representative playthrough.

## 1. Product and experiential pillars

The game is a fast portrait PvE spaceship extraction roguelike: fight, explore a persistent sector, physically find salvage, inspect and pack it, choose risk versus cash, defend a delivery or extract, spend permanent credits on alternative loadouts, launch again. The combat remains the adrenaline part; salvage is a satisfying short tactical rest; trade is an optional meaningful climax; hangar is the player's personal ship and motivation to return.

Four pillars:
1. One continuous world: objects belong to the same arena before, during and after combat. No scene jump to an unrelated background when the last enemy dies.
2. Meaningful physical cargo: two actual inventories; uncertainty before discovery, explicit ownership and deliberate transfer afterward.
3. Voluntary risk: always know why trading now versus going deeper is attractive. Avoid a single obviously optimal option, obligatory long chores or forced extra fights for trivial loot.
4. Visible build identity: a ship is the protagonist. Preview and actual equipment correspond. Every new component has an observable purpose.

Core loop:
Hangar → choose hull/loadout and expedition → sector combat → discovery → container access → gradual identification → pack cargo → choose next route / merchant / extraction → delivery or loss → receipt → permanent progress → next loadout.

Run economy: shards = spend inside current run; credits = banked permanent purchasing power; cargo = unbanked goods, not another wallet. Combat artifacts = run build. Permanent modules = unlocked loadout sidegrades. These distinctions must remain explicit in UI and save format.

## 2. Research and transfer rules

Reference research (public documentation, not a claim of personally playing those games):
- Escape from Tarkov: spatial containers and searching them; preserve the principle of occupying real footprint cells and gradual discovery, not the PC-specific UI complexity. https://escapefromtarkov.fandom.com/wiki/Looting ; https://escapefromtarkov.fandom.com/wiki/Search
- DREDGE: packing hold for profit, spatial cargo next to an interacting inventory; useful for a compact mobile puzzle, not a fishing reskin. https://www.dredge.game/ ; https://steamcommunity.com/app/1562430/discussions/0/732532498321546905/
- ZERO Sievert: top-down extraction, loot used for trade, crafting and base progress; reference the chain of incentives, not its combat or assets. https://store.steampowered.com/app/1782120/ZERO_Sievert/ ; https://zero-sievert.fandom.com/wiki/Beginners_guide
- EVERSPACE 2: ship classes, modular appearance, equipment attributes; reference a coherent catalogue and physical customization. https://everspace.fandom.com/wiki/Ships_(ES2) ; https://everspace.fandom.com/wiki/Modifiers
- Deep Rock Galactic: salvage operation has uplink, refuel, power-up/defense stages; translate into readable short delivery objectives with distinct actions. https://deeprockgalactic.wiki.gg/wiki/Salvage_Operation

Use legally authored or appropriately licensed assets. Reference analysis must produce component behavior, proportion and motion notes, not copied screenshots or models. Visual direction: industrial sci-fi, believable engineering, worn alloy, muted olive/graphite, amber safety indicators, restrained emissive accents. Existing ship silhouettes and biome character must remain recognizable. No arbitrary AI noise, generic glowing cards, floating headings unrelated to action, or giant empty containers.

## 3. Architecture decisions before implementation

Current technical blockers (source verified):
- cargo473.controller.part: lootManifest475 splits the legacy roll budget into 1–3 pieces; validLoot475 caps contents at 3 and requires sequential cursor/pending. commit() advances cursor on taken/left; that is not a two-inventory model.
- loot474.part: startLoot474 places one object for room after exit; current state is S.loot474 and cargo opened list is room-based. trader494 requires fully resolved crate, nonempty cargo and no S.sale466; coupled to a crate, not independently scheduled.
- extraction468.polish.part: trade start refuses any S.sale466, creates one defense and transfer timer. 000.part cash466 empties cargo on success; 5.04/5.06 wrap this with checkpoint/receipt and optional bonus. Partial, repeatable sales need actual transaction model changes, not merely removing a condition.
- 000.part / 006.part: title routes openHangar to garage466 (arsenal); hull selection is openFitout after arsenal. Locked cards disabled; selected weapon equals equipped weapon. Need separate browsing selection from owned/equipped and active run snapshot.
- assemble.py and patches/physical505.py, patches/expeditions506.py currently replace exact strings over sealed source. New changes should be coherent feature modules with explicit exported interfaces and minimal integration hooks. Avoid growing dozens of competing CSS and handler overrides. Introduce canonical controllers for WorldSalvage, CargoTransfer, TraderEncounter, Settlement, Hangar, Loadout, ExpeditionDirector. Keep baseline source-seal check and old version build path while migrating.

Proposed persistent data:
- Run ID stable per launch, room/sector, immutable loadout snapshot, risk route, combat state, contract state.
- Sector entity list: id, type, world transform, collision/approach bounds, state, deterministic spawn/reward seed. Containers use crateId, not just room number; no more implicit one container per room assumption.
- Container: crateId, type, width/height, blocked cells, actual placed item records, revealed IDs, search progress, opened/closed state; ownership represented by authoritative container/cargo locations, not duplicated mutable objects. Versioned deterministic manifest generated once.
- Cargo: item IDs, kind, footprint, position, orientation, rarity, credit value, condition and tags; stable unique IDs across all containers. Catalog separate from instances; runtime stores only instance properties needed to recreate the item.
- Merchant opportunity: merchantId, sector, archetype, quoted offers, availability, state, encounter seed. Distinct from a loot entity.
- Sale: unique runId + monotonic sequence, merchantId, chosen item IDs, original manifest, immutable quote, gross amount, premium, total, status, checkpoint, receiptId. Keep activeSale nullable and sale history, not one sticky S.sale466. Wallet receipt binds exact committed delta to id. Contract bonus receipt keyed by run and contract, not per sale (so repeat trade cannot duplicate it).
- Profile: permanent credit balance, idempotent receipts, ownership, selected loadout, unlocks, progression stats; canonical migration preserves exact value and ownership from 5.06. Never delete existing saves on failed migration. Versioned recovery copies before migration; explicit incompatible state handling. Legacy opened and unresolved pending item maps to a valid new container; previously left items must not magically reappear after sector departure; already banked sale marked complete, no second payout. Contract rules in old runs frozen until completion or explicit new run.

Save after meaningful committed action, not every frame. Single source of truth for simulation and visual projection. Persist prepared sale including selected IDs before wallet commit; receipt and exact balance update together; if run finalization fails after payment, reconcile only those IDs with exact matching receipt. Disallow edits to reserved goods during sale. Failed writes roll back proposed ownership and charges. Consider one versioned envelope or journal for cross-key continuity; localStorage is not transactional across tabs. Single active run writer or explicit lock; do not claim multi-tab atomicity without evidence. No reroll on reopen, reload, escape, tab switch or interrupted animation. Keep independent RNG streams for combat, world generation, and rewards, plus deterministic merchant/event streams.

## 4. 5.07 — Salvage Rework (P0) [A01–A08]

Goal: first playable delivery contains the whole physical loot loop, not just new cards.

### A01 World continuity
- Spawn crate on the original sector before or during combat, visible in its physical location; optional sources: fixed supply cache, enemy wreck salvage at death position, mini-boss cargo. Initially use one authored source per encounter plus optional bonus caches after tuning. No mandatory exploration overlay replacing the arena on clear.
- Keep floor, wall, lighting, camera fit and coordinates when wave ends. Ship remains exactly where it ended, controls transition seamlessly to safe movement. Reward selection does not reset arena or teleport ship. If a sector truly changes, communicate actual transition.
- Choose spawn position using walkable area, clearance from walls, hull, doors, exits and obstacles; world coordinate scale. Object grounded with directional contact shadow, ambient occlusion and light matching that biome. Match top-down camera projection of ship/environment, not isometric crate pasted onto top-down floor. Use a distinct authored top-view/world asset and close-up asset with consistent materials and identity.
- Do not require button text to locate it: visible silhouette, small locator/bracket only when needed. No permanent "Подлететь / сигнал добычи" two-line plate glued under object. Far distance: contextual interact or tap object to approach. Near: one action "Открыть", reachable by keyboard E, mobile contextual button, tap target. Auto-approach optional, manual movement never disabled merely because crate exists. Camera/HUD does not jump when prompt changes.
- Avoid crate behind HUD or overlap with next-sector buttons. Interaction geometry anchored to world entity; show actual near radius subtly only when needed. User can skip loot and go onward. Warn only if departing with unexamined contents or a meaningful unsaved choice; no repeated nag.
- Art deliverables: world closed/open crate sprites with same ortho camera and contact footprint; close-up lock/hinge/interior; scale check next to player hull in all four biomes. Distinct container variants by silhouette/size, not just badge color.

### A02 Container distribution and real spatial contents
- First-pass crate families: supply 3×3 with 2–4 items; industrial 4×3 with 3–5; sealed 4×4 with 4–6; boss cache 5×4 with 4–8. Exact count is constrained by actual footprint packing, not forced overlap. 1 item only as explicitly rare special object/cache outcome, never the default ordinary supply case.
- Generate manifest from container class, depth, difficulty and independent seed, with a value budget and composition table. Occupancy 45–85% target; leave natural empty cells. Do not artificially fragment a single legendary item's value into filler microchips if it makes loot worse. Budget, rarity and count are separate parameters.
- Start with existing six item types, plus 8–12 curated new kinds over A/B content batches: wiring bundle 1×2, alloy plate 2×2, sensor 1×2, coolant 1×1, relay 2×1, data core 1×1, engine coil 2×3, shield capacitor 2×2; each has distinct recognizable geometry and use/economic role. Prices later tuned; no fictitious art placeholders shipped. Item identity stable by crateId + slot, not by room alone.
- Preserve 5.06 free vs shard-assisted opening only if it creates a real choice. Initial values +35% for 3 shards, +60% for 6 shards are existing hypotheses; reevaluate against combat supply opportunity cost. Ordinary opening always available. Upgrade does not reroll rarity or disclose exact hidden values beforehand. The player can close without spending.
- Generation validates dimensions, packing and integer credit totals. For very large pieces choose a compatible crate/footprint or smaller companion items, never silently clip. Design target for 500-seed simulation: compare actual bankable value under several policies versus old game; publish distribution, not just mean. Do not predeclare success.

### A03 Discovery and opening choreography
- Sequence: approach → mechanical alignment → latch (80–150 ms) → lid/door (300–500 ms) → interior settle (100–200 ms) → open workspace. Aim ≤0.9 s from interaction to usable grid excluding deliberate premium choice. No fake full-screen cut after every tiny click. Camera easing preserves spatial relationship; close-up may overlay a darkened actual background, not generic alternate room.
- Unknown objects occupy real silhouettes/footprints, but name, rarity and value are concealed. Search sweeps actual slots or compartments one by one. While first item is revealed, it can already be transferred; do not lock all buttons until the last search. Reveal durations proposed 160–240 ms common, 240–360 uncommon, 360–500 rare, 500–700 legendary with limited extra emphasis. One short sound per discovery, no excessive spark showers. One sequence per crate, resumed not replayed on reopening.
- Skip reveals all remaining already generated data, never changes outcome. Close/back/escape can interrupt at any point without losing known items or rolling again. Reduced motion uses same information and immediate usable state. Avoid input blocking from decorative animation.
- No separate duplicate "manifest card" + "pending card" showing same item. The actual container grid is the source. Inspect only on selection.

### A04 Two-inventory workspace, mobile-first
Portrait wireframe:
  header [‹ Назад]  Контейнер 03   [Закрыть ×]
  context strip: type / remaining items / search progress
  CONTAINER 4×3       3/5 found
  [grid: unknown footprints / revealed item icons / empty cells]
  selected item inspector: name, rarity, size, price, price/cell
  CARGO 6×5           12/30 · 620 credits
  [grid: actual ship cargo]
  contextual bottom bar: [Повернуть] [Перенести] [Взять всё]
Desktop: same data side-by-side, not two entirely different controllers. On mobile keep both grids visible whenever fit; on 320×568 compact header, sticky actions, controlled vertical scrolling or source-focused pane with destination preview. No tiny buttons or full-screen blank gaps. 44 CSS px touch target goal; visible grid lines; cell occupied/free/unknown/valid/invalid contrast. Reduce text duplication and nested card borders; use shared visual tokens. Header close/back always reachable; one tap returns exactly to world and preserves state. Close confirmation only if genuinely destructive (not ordinary close).
- Render each item once per location. Item art fills footprint, rarity mark small and readable, price tabular, no illegible tiny microtype. Inspector follows selection, not always a second large card. Cargo capacity and value update in place.
- Drag container → cargo and cargo → container, including already taken items returned into the same active crate. Move within both grids, rotate before or during drag, select + transfer as accessible alternative. Auto-pack or take-all explicitly invoked; never silently rearrange neighbors for a normal precise drop unless preview and user policy allow it. Multi-touch cannot duplicate item.
- Pointer anchor: convert source grab offset from displayed item to cell offset; compute destination from actual current bounding rect and cell size including gap/scale/scroll. Show exact ghost footprint and planned cells; clamp only in valid edge snap tolerance. Hovering over obvious empty interior must accept if item fits. Large item at edge displays why it cannot fit; drag invalid return follows source. Fix the user's reported empty-grid failure using real pointer trace; do not blindly relax packing constraints.
- Keyboard Enter/Space pickup, arrow focus, R rotate, Escape cancel or back; accessible names state exact footprint and item. Touch long press optional only where tap already works. No hold delay before ordinary drag; start threshold 4–8 px provisional. Resize/scroll/lost capture cancels safely. Stable DOM nodes to preserve hit geometry.
- Take-all greedy policy explicitly labeled, only fits; remaining items stay in container. Offer sort by value/cell, keep manual organization. Discard requires deliberate action; no red accidental bottom button in normal crate flow. Return to crate preferable over destroy when available.
- On successful transfer animate the actual committed object from source to destination 120–240 ms, modest contact snap; visual clone pointer-transparent; currency and capacity derived from real committed contents. On failure no item loss, no success cue. Open/close/reload preserves both inventories and reveal status.
- Definition of done A: owner can fight, see existing crate, approach manually, open, search at least 3 items, place 2 with drag/tap, rotate one, return one, close/reopen, leave with leftovers, continue next fight in portable build. No redundant pending/manifest panels; no invisible grid; real gameplay screen recording and user walkthrough.

### A05–A08 scope split
A05 implement canonical sector entity lifecycle and old-save migration first. A06 deliver actual container/cargo controller and common visual layout. A07 integrate new art, opening and discovery cues into real run. A08 deliver curated item set, tune budgets with representative policies, issue playable candidate. These may be combined in a substantial batch; do not split into tiny version increments that never deliver the loop.

## 5. 5.08 — Trader and Sale Rework (P0) [B01–B08]

Goal: trader is a recurring independent opportunity, cargo decisions and actual hazards matter.

### B01 Scheduling and map presence
- First-pass cadence on 16-sector route: guaranteed trade opportunities after sectors 3, 7, 11, 15, with one optional independently seeded roaming opportunity per biome, at most one merchant per sector. No merchant after each first crate or once-per-run hard gate. A visible route forecast marks next guaranteed dock. Tutorial may show an optional first safe sale, but normal economy begins on scheduled stops. All schedule values subject to play balance.
- Merchant independent from crate completion; can approach with unopened loot, but unresolved active drag or reserved cargo must be settled. No need to open a crate merely to make trader appear. If no cargo, merchant can still be inspected and leave; no automatic fight.
- Physically enter/land at dock, matching world lighting, clearance and camera. Merchant silhouette distinct by class; cargo hatch and lane align. Use the same ship asset identity in quote and world. Approach with manual or optional auto-flight, one contextual action. Depart/leave with explicit opportunity rules; no hidden despawn when user inspects inventory.
- Track opportunity by merchant ID and status available/negotiating/active/completed/declined/expired. After completed sale archive it; next scheduled merchant can sell again, including newly acquired goods. Initially at most one settlement per stop to prevent infinite reroll, not one per expedition.

### B02 Trader archetypes and prices
1. Dock broker: 100% reference buy price, shorter secure handoff, guaranteed route stops.
2. Industrial buyer: +20% mechanical/electronic components, baseline other cargo; standard risk.
3. Collector: +25% rare and relic categories, baseline otherwise, deeper stop.
4. Smuggler (optional): +35% eligible cargo, more dangerous handoff, can be declined. No real-money gambling or hidden tax.
Quote visible as base value, buyer modifier, contract premium if eligible, exact total and expected exposure. No arbitrary cash multiplier hidden behind animations. Round per item deterministically, no floating point drift. No stacking multipliers without cap. Numbers provisional; ensure safe route remains viable and high-risk route is not universally dominant. Early sale small and safer, late sale higher density and exposed to loss. Allow partial sale; protected contract item can be retained.

### B03 Negotiation interface
Use same two-grid interaction language: cargo and sale tray. Tap select/unselect, drag optional, "Продать всё" preview (not immediate commit), "Очистить", selected total, exact remaining cargo, expected time/risk and merchant preferences. Selected objects not removed until durable settlement. Can close without charge; quote immutable for current offer. Show contract progress calculated from cumulative delivered qualifying items/value if contract specifies cumulative goals; single delivery goals labeled. Decide 5.06 contracts migration explicitly: freeze their original first-sale semantics for existing runs; new version contract completion one per run/contract, regardless of how many sales. No double premium with repeat merchants. Confirm sale once with visible total.

### B04 Delivery gameplay, not waiting
Three encounter profiles with authored mechanics, each short and legible:
- Secure docking (low risk): align briefly, scan cargo, load sequentially, release. Normal movement outside zone may pause alignment, not reset entire operation. Reward modest; no mandatory fight for low-value cargo.
- Interception (medium): threat approaches from telegraphed lane; loading continues when carrier linked; intercept attackers aiming at connection; a distinct jammer appears with visible objective and weak point; destroy jammer or switch to backup transmitter; final cargo seat. Enemy behavior targets meaningful state, not just arbitrary extra mobs.
- Blackout / pirate raid (high): short telegraphed interference, two relay nodes or one prioritized target; decide whether to disconnect and flee (lose only unsold reserved cargo if explicitly specified, preferably return untouched goods before commit), or keep valuable shipment and defend. Clear risk preview. No unavoidable damage or surprise loss on menu open.
- Standard state machine negotiate → align → scan → load → interference (optional) → resume → lock → settle / abort / death. One clear HUD objective, no text carpet. Use existing enemies and combat controls; no extra minigame requiring tiny buttons while dodging. Phase design 2–4 meaningful actions across ~8–20 seconds provisional; low value delivery shorter, high value can be longer within cap. Avoid one identical circle-hold every stop. Spawn counts and scales bounded by actual depth, not unbounded power punishment.
- Physical carrier and loading track, articulated jaws and actual object silhouettes moving from cargo to hatch. Visual movement follows authoritative progress. No payout on individual presentation, no object pops at phase transitions. If blocked by jammer, show blocked path and audible state change; if player exits, pause according to documented mechanic. Transport exit/arrival animation short, not a wait wall.
- Combat loss before settlement means selected goods not banked, consistent run-death rule. Abort policy explicit: initially return all selected goods if still alive and before commit, consume opportunity if risk started, no double item duplication. After receipt commit abort is not allowed. Final evacuation may bank unsold cargo only if economy explicitly redesigned; initially preserve existing loss rule and communicate before departure. Decide after play balance.

### B05 Settlement screen
Replace enormous empty +95 screen with compact cinematic overlay: physical hatch closes, short transfer confirmation, actual receipt rises, base proceeds + bonus + total + new balance. Do not repeat total as three huge elements. Suggested 0.8–1.4 seconds skippable; after success one clear "Продолжить" returns to same sector with ship and cargo remainder. Show selected objects sold, price modifiers, received amount and left in hold. Audio: satisfying short mechanical impact and credit cue, no fake coins thrown unrelated to transaction. Count-up must end at actual delta; balance already durably final, screen never writes currency.
B06 migrate and integrate repeated/partial transaction journal. B07 tune risk/offer/contract and route pacing. B08 playable milestone: two sales in one run at different stops, partial sale leaves actual items, one delivery hazard needs different action than another, continue after both, death before sale no gain, restart no duplicate. Existing 5.04 checkpoint principle retained, not copied blindly with all-cargo clearing.

## 6. 5.09 — Hangar 2.0 (P0) [C01–C07]

Goal: press "Ангар" and see your ship, not the weapon store.

### C01 Navigation and composition
Header [back] Ангар [permanent credits]; hero ship dominates central stage (~35–50% of usable vertical area on tall phone, adaptive compact on short viewport); below one coherent tab row Корабль / Корпус / Оружие / Модули; selected-item detail and one primary action fixed within safe bottom area. Optional Полигон button from each relevant item; Склад introduced only when actual storage mechanics exist. No nested independent windows. Home return always one click. Back follows predictable stack, not mandatory route through another purchase menu.
Ship showroom: authored stage with depth, shadows, restrained moving lights; actual hull art at consistent scale. Swipe/arrow switches hull, drag rotates model if actual 3D supported; otherwise clearly labeled fixed orthographic views (front/top/isometric) with transition, not false claim of 3D orbit. Pinch/zoom or focus view optional. Always show main ship, selected weapon and module locations; model and actual combat silhouette remain linked.
- Browsed hull/weapon/module separate from equipped and ownership. Locked/unaffordable entries selectable for inspection, not disabled. "Осмотреть" is implicit click, "Купить" explicit action, "Установить" explicit owned action. Preview changes do not debit credits or alter current saved run; actual new run snapshots equipped loadout. User can compare A/B and cancel back to equipped configuration.
- All existing Pulse/Rail/Tesla visible, with actual cost, acquisition state, damage and interval as implemented. Do not claim Pulse base attack is a special extra effect. Show actual effect against test target, cooldown and role; compare same baseline hull to avoid fake DPS. Provide preview without purchase. If incompatible, explain slot/energy requirement, still permit viewing.

### C02 Physical model composition
Use canonical model-space hardpoints per hull. Separate mesh/raster layers for hull, turret, side modules, thrusters, shield emitters, cargo unit. Shared projection/camera, depth ordering or true mesh render, anchor positions generated from real geometry. Contact/shadow, mounting rails, animation in correct place, no floating weapons on unrelated stand alone. Show installed and preview loadout distinction. Maintain original hull art until matched replacements. New models authored with coherent silhouette/material, no generic cylinders for every item. Existing 5.05 mount markers are prototype, not full attachment solution.
- Preview uses actual weapon effect logic or shared parameters, independent sandbox target simulation, not separate invented beam. Aim, charge, shot, recoil/arc, impact, cool; no delayed sound after frame skip. Engine audio respects mute, volume and visibility. Preview does not create rewards, use active run RNG or alter save. Show multiple views of a selected item and let player return to ship.
- Selected weapon purchase: confirm exact price, store durable ownership before installation motion, one purchase per ID, equip separately or explicit buy-and-equip, insufficient funds shows missing amount but inspection still usable. No random case monetization needed.

### C03–C07 production
C03 complete responsive showroom and navigation. C04 ship hardpoints and render composition. C05 weapon catalog with locked previews and working test targets. C06 hull comparison and selected loadout snapshot/migration. C07 polish transition, touch, keyboard, actual owner walkthrough with locked Rail and Tesla, change hull, see equipment on hull, buy/equip and start a run with chosen configuration. No fake tabs for features not ready; module tab comes with actual C/D functionality.

## 7. 5.10 — Build System / Equipment (P1) [D01–D06]

Goal: horizontal progression, more choices than one gun purchase. Do not replace existing artifacts or make combat incoherent.

- Existing hull catalog remains. Add roles through measured traits first; new hulls only if materially distinct. Proposed sidegrade concepts: Scout (mobility), Hauler (capacity), Vanguard (durability), Surveyor (salvage information). Keep base numbers from actual HERO definitions until deliberate rebalance; don't claim all new hulls already exist. For new capacity use configurable grid dimensions with invalid-cell masks; never hardcode 30 across new UI/validators. Capacity cannot shrink below actual items: apply only at next launch and preview lost/extra slots.
- Shared slots: primary weapon 1; utility 1; defensive 1; salvage 1; power budget (e.g. 6 units provisional, modules cost 1–3). Hull-specific constraints visible; no automatic stat inflation from all slots. Add one module at a time with real effects.
- Initial curated module proposals (values to tune, not currently implemented): cargo rack +4 cells / -5% speed; scanner reveals next compartment faster, not rarity reroll; transfer coupler -15% handling time, floor; shield buffer absorbs limited first damage with cooldown; afterburner -8% dash cooldown / energy tradeoff; stabilizer removes one minor interference event per stop or reduces its duration; repair kit one limited run-use; salvage magnet improves pickup convenience not value generation. Actual visual models attached at hardpoints with distinct shape. First 4–6 functional modules shipped, expand only when each changes decision/gameplay.
- Weapon sidegrade ideas after current effects validated: spread/short-range, sustained beam with heat, missile with reload, precision burst. Preserve Pulse/Rail/Tesla as readable archetypes; no identical weapons with +1 stat. Shared test target and telemetry show damage/cooldown/control. Add one or two new weapons in this release if their behavior, art, sound and balance are complete. No placeholder icons.
- Permanent ownership through credits, contract unlocks or found blueprint choice. Start with one free alternative so new players can experiment. No pay-to-win or endless mandatory grind; sidegrades with tradeoffs. Artifacts acquired in run remain meaningful relative to prelaunch loadout.
- D01 normalized item/equipment definitions and compatibility. D02 run loadout snapshot and stat pipeline with explicit modifiers/caps. D03 actual modules. D04 visual attachment and firing effects. D05 economy/unlock pacing. D06 full hangar-to-run verification: preview, purchase, equip, launch, real effect, death, banked ownership persists, next build differs.

## 8. 5.11 — Expedition Depth (P1) [E01–E06]

- Preserve fast 16-sector rhythm and core enemies. Add route decisions at selected junctions, not endless menu between waves: safe supply/merchant route vs high-risk salvage route vs elite miniboss. Preview next threat, possible reward type, next guaranteed merchant, no exact hidden loot. At most one extra decision per 3–4 sectors initially.
- Introduce small authored event library: derelict supply cache (different crate), abandoned convoy (multiple salvage objects), distress beacon (optional rescue/defense for module or credits), pirate ambush (telegraphed), maintenance terminal (repair/shard choice), rare deep vault (risk/valuable cargo). At least 3 mechanically distinct events before expanding to 6. Do not add random clutter to every combat room.
- Depth curve: more diverse crate families and higher opportunity, not guaranteed legendary inflation. Deeper sectors reveal access to better buyers, higher-value contracts and tactical risks. Player can still choose early extraction/low-risk merchant and feel progress.
- Contracts evolve into real objectives: cumulative delivered components, single rare-object delivery, exploration/discovery, defend convoy. Goal conditions known before launch. New contract board offers progression and difficulty without replacing standard play. One premium per contract; persistent completion from receipts. 5.06 shard premium and contract values recalibrate after repeated sale economy.
- Optional early extraction at explicitly marked route nodes only after balance study; clear what is banked versus lost. Do not silently change existing final extraction or loss behavior.
- E01 route data and forecast. E02 3 complete encounter/event types. E03 trade and event scheduling conflict resolution. E04 contract progression and varied conditions. E05 deep-run reward/risk balance. E06 complete varied 16-sector playthrough including at least two route decisions and two trades; no repetitive scripted filler.

## 9. 5.12 — Meta, sensory quality and release integration (P1) [F01–F06]

- Persistent profile: banked credits, earned unlocks, discovered item catalogue, completed contract history, best route, losses and purchases. Show progress with concrete attainable goal (next unlock) rather than meaningless XP. No new currencies unless a clear role exists. Inventory stash only if actual retained item storage between runs is approved; no empty placeholder tab.
- Reward direction: distinguish common, rare, legendary by authored movement and sound; credit settlement short and tactile; visible physical attachment, route transition, environmental light and shadows. Maintain consistent menu typography, alignment, spacing, affordances; no technical debug-like labels in player UI.
- Audio: catalog every action latch/hinge/search/grab/rotate/place/reject/transfer/interference/success/mount/fire; short non-overlapping variations; use existing master/UI/combat/music/ambience mixer; no late queued sound from closed screens; mute and reduced motion supported. Actual listening session required for quality, waveform peak alone insufficient.
- World asset pipeline: art brief, silhouettes, model geometry, materials, lighting, projection, export sprite/mesh, texture compression, integration, in-world check. Review object at actual phone size and in motion; do not accept standalone glamour renders as gameplay evidence. Reuse shared atlas/texture instances, no unbounded duplicated embedded PNGs.
- Performance: 60 fps target on representative physical phone, p95 frame time ≤20 ms under normal play as goal, record actual hardware. Keep input responsive during reveals/packing; no per-frame DOM rebuild, avoid extra RAF loops after closed screen, bounded particle count, decode on demand, cache. Reduced motion and keyboard/touch equally functional.
- F01 progression tune and profile presentation. F02 consolidated UI/motion/audio pass. F03 optimize build/runtime and mobile controls. F04 playtest 3 different build styles and early/mid/late decisions. F05 owner acceptance of actual portable build, fix reported issues. F06 release 5.12 candidate; update devlog and roadmap with what actually shipped.

## 10. Design metrics and balance framework (not a QA-only workstream)

Key metrics from real play (collect locally with explicit optional telemetry; no external tracking required): time from sector clear to first loot interaction; time to first identified item; average time spent in cargo; invalid placement rate; proportion of cases with 2+ meaningful items; useful return-to-container choices; route trade opportunities encountered and chosen; sale count per run, percent aborted, average value sold and lost, early vs late banked earnings, shards spent on openings vs supply; contract completion and bonus share; sessions until first weapon/module purchase; loadout variety; time from hangar entry to preview, purchase and launch. Report actual observed sessions, not invented user data. Use paired seed simulations for loot budget, then human playtest to assess engagement. Compare multiple strategies, not optimal solver only. Balance target: early cautious strategy viable, deeper strategy higher expected reward with real variance; no endlessly farmable trivial sale or guaranteed rich single crate.

Acceptance is behavior-first, not score theater. Every phase delivers a runnable gameplay update and one short real sequence. Automated checks: smoke existing stable flows, migrations, item ownership conservation, pointer cancel, repeated transaction and receipt consistency, preview no credit or RNG changes. Do not increase test count as an achievement. Use focused tests for new mechanics, full suite before merge, adapt obsolete tests to new explicit design (do not preserve old one-sale behavior just to keep tests green). Independent review minimum 8/10 per required domain only when evidenced; N/A for unseen. Owner's actual play is the decisive experiential feedback, not screenshot-only self-approval.

## 11. Delivery order and blocking dependencies

5.07: A01–A08 world and two-inventory core → first owner playable. Do not start new weapon catalogue before loot loop usable.
5.08: B01–B08 repeated/partial trade and varied defense → next owner playable.
5.09: C01–C07 showroom and all locked previews → next owner playable.
5.10: D01–D06 modules and functional build choices (depends on C hardpoints + A cargo dimensions).
5.11: E01–E06 route/event depth (depends on B merchant schedule and D loadouts).
5.12: F01–F06 coherent polish and progression (depends on playable prior phases).
Work in substantial batches rather than tiny experimental QA commits. Every batch: update actual gameplay and devlog, verify commit on GitHub, provide playable artifact, state honestly untested/failed aspects. Preserve prior recovery build. At most one active product milestone with owner-visible output; do not bury development in isolated test branches.

## 12. Immediate developer brief (5.07)

Start with A01, A02, A04/A05 as integrated vertical slice. Inspect existing source and play 5.06. Replace one-item cursor architecture with versioned container grid and item transfer transactions, adapt validator and migration, preserve real physical world after combat; use actual authored crate art with consistent world projection. Integrate sequential search in the grid, compact two-grid UI and one-action close, direct drag and accessible tap placement, optional take all. Produce a complete scenario at least three items, two taken, one returned, interrupted reveal reopened, next sector. Use gameplay code and assets, not only a test harness. Do not claim work completed until committed and playable build exists. Keep 5.06 recoverable and do not merge main without owner approval. After first gameplay build, owner plays, reports issues and the next batch corrects them before expanding trade.

## 13. Explicit open design decisions

- Exact loot counts/price distribution and crate family probabilities; tune after first playable A batch.
- Whether secure stops require no combat vs brief optional threat, and final evacuation bank policy; initial proposal preserves prior rules except explicitly designed repeated trade.
- Actual true 3D renderer vs same-camera authored layered raster: current 2.5D asset pipeline is known, true 3D must be evaluated for mobile performance before commitment. No false claim of orbitable model.
- Existing/new hull ownership and capacity costs, new modules balance, purchase prices and unlock cadence. No silent price changes.
- Owner requests "more modules" and "all weapons preview"; catalogue size is not substitute for meaningful mechanics.
- No date estimates; phases are ordered by dependency and experiential readiness. This roadmap is a proposed design spec, not implemented gameplay.

