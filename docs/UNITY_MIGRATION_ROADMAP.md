# OVERSTACK — migration to Unity 6.3 LTS
Baseline: web candidate 5.08 at 838342490bbaffc9f954369a7e127081cc0262d9; preserved without overwrite.
Target: Unity 6000.3.25f1, native C#, portrait top-down 3D, Windows first for developer iteration, Android/iOS following real-device profiling. WebGL optional after native parity, not a wrapper. No release approval merely because source export succeeds.

## U0 — native foundation (first implementation)
- Unity project directories, pinned Editor, minimal packages, editor scene/bootstrap and build entry point.
- C# serializable domain: exact 5 hull stats, Pulse/Rail/Tesla prices, 10 cargo item definitions, deterministic original primary roll and 5.07 crate packing/position generator, original sector skip schedule, buyer premiums, partial sale and one contract bonus. Single profile envelope for wallet/run/receipts. Source-level implementation, not compile-tested in Unity.
- Native vertical slice: orthographic world, movement, dash, basic automatic attack, simplified enemies, sequential discovery, click/tap grid placement/rotate/take-all, persistent crate, recurring trade, relay blockage and abort, receipt, simple rotating hangar preview. No HTML renderer. Temporary IMGUI, hull/enemy blockouts, limited enemy logic and effects are intentional migration placeholders, not approved art.
- Asset exporter: original mesh triangles and material assignments converted to OBJ/MTL, separate body/lid geometry, all existing item types and weapon models; copy original 14 audio WAVs. Source package pipeline creates project artifact with assets, not an exe.
- Native compile/import/play must be confirmed on actual Unity installation. Editor unavailable in current environment. No license credentials in repo.

## U1 — functional parity, highest priority
1. Port real encounter definitions, all enemies and boss attacks, reserve arrivals, projectiles, dash behavior/invulnerability, complete artifact catalog and stat/proc chain, reward choices, supply rooms, optional extra wave, route choices and final evacuation. Match source behavior under paired seeds rather than replacing gameplay with a simplified clone.
2. Preserve biome layouts and hull silhouettes: recover authored source or rebuild them at real scale with corresponding materials and attachment points. Move art into authored Unity prefabs, meshes, LODs, animation clips and shared material instances. No painted flat crate stuck onto arena.
3. Replace temporary UI with mobile-first responsive Canvas/UI Toolkit implementation; safe-area handling, actual two-grid item footprints, drag/anchor/ghost/rotate/reverse transfer, scroll and keyboard/touch cancellation. Gradual discovery, stable ownership, no duplicated pending card. Real 3D crate lid, contact shadow, scene continuity.
4. Trade parity: immutable selected quote, persistent stop status, exact settlement and abort, secure handoff vs relays and combat, real cargo transfer from selected manifest, compact receipt. Preserve 5.08 economy until actual play identifies changes.
5. Import legacy banked credits/owned equipment via explicit local export/import; retain source backup. Active run migration only after mapping all combat/artifact/transaction state; never silently drop items or pay twice. New Unity save format is isolated. Single-profile writer, corruption detection and recovery.
6. Audio mixer, original sound library, procedural/recorded effects, mute and reduced motion. New input system for multi-device controls, frame-independent simulation.
7. Build Windows and play representative route; then Android/iOS profiling. Record actual errors/visual quality; no self-assessed AAA label. Preserve web branch as last recovery point.

## U2 — resume existing Master Roadmap, not reset product direction
After U1 parity and playable native build:
- 5.09 C01–C07: full 3D hangar showroom, actual hull hardpoints, locked weapon inspection, shared firing preview, distinct browse/purchase/equip, new run snapshot.
- 5.10 D01–D06: functional utility/defense/salvage modules, real compatibility/power/capacity, sidegrades and visual attachments.
- 5.11 E01–E06: route forecast, varied events, contracts and progression, recurring traders, meaningful depth.
- 5.12 F01–F06: coherent sensory polish, optimization and actual owner acceptance.
Original master document remains authoritative for gameplay: docs/OVERSTACK_MASTER_ROADMAP_5.07-5.12.md. Migration changes implementation architecture, not design goals. Do not spend releases merely increasing tests; each large milestone delivers a native playable artifact.

## Release boundaries
Source migration != full playable Unity release. Unity installation, build support and license are required for an actual player build. Keep 5.08 web and Unity branches independent until native parity and owner playtest. No main merge or claim of shipped conversion.

## U1.1 status — combat and progression implementation
30 artifact effects, all 12 enemy stat definitions, five normal wave compositions and boss identities ported in first native implementation. Native projectiles/telegraphs, distinct enemy roles, precise dodge, deployables, reward selection, bonus wave, supply and repair integrated. Native pointer-based spatial cargo transfers added. Original exact individual boss sequences, full synergies, hull-specific behavior, actual biome/ship art, final UI, and verified Editor/player build remain open. Source package run 46638503760 passed independent C# compilation/domain checks and asset export. See [U1.1 devlog](qa/Unity-U1.1-combat-devlog.md). Do not mark U1 complete.

## U1.2 status — native art and boss tactics
First native mesh reconstruction of all five hulls and 23 enemy/boss variants, five sector decks and hangar (56 total exported meshes). Runtime uses new assets, source-authored mount transforms, angled hangar camera and live weapon discharge. Source-derived classic and tactical boss patterns with second phases and shared warning/collision zones implemented. First source package with boss rules passed in run 46640647276. Actual Unity import, scene visuals, mobile controls, full source combat nuance, final UI and player build remain open. See [U1.2 devlog](qa/Unity-U1.2-art-boss-devlog.md). Do not mark U1 complete.

## U1.3 status — native Canvas interface and cargo continuity
Replaced runtime IMGUI with native uGUI and safe-area portrait layout. Physical crate intro, ordered persistent reveal, two-grid spatial drag/drop and item icons, exact partial quote grid, physical selected-item transfer, itemized receipt, reward/supply/pause/home/report/hangar pages and touch feedback implemented. First source package with icons passed run 46645149683. Actual Unity Editor compile/import, screenshot review, device input and executable build remain open. See [U1.3 devlog](qa/Unity-U1.3-native-ui-devlog.md). Do not mark U1 complete or claim full production mobile reflow. Next: native Editor/player verification and outstanding original gameplay parity; then Hangar 2.0 and module roadmap.

## U1.4 — native Windows player delivery gate
Implemented local Build-and-Play.cmd / PowerShell build and launch, Editor initial scene creation, native asset and scene validation, shader inclusion, Windows Mono build entry point and restricted same-repository GameCI build workflow. U1.3 source package passed run 46645877056. The first native build run 46646606689 explicitly failed at activation preflight: no Unity activation configuration, so the Editor did not run. Local Unity is not installed in the authoring environment. Build remains BLOCKED until an authorized Unity license is activated locally or CI activation is configured. No claim of full Unity compilation, EXE, gameplay acceptance or migration completion. See [U1.4 devlog](qa/Unity-U1.4-native-build-devlog.md) and [local build instructions](../UnityProject/README.md). Continue remaining gameplay parity and original Hangar 2.0 roadmap after the build gate is resolved.
