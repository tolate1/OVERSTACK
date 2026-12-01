# OVERSTACK — Unity migration preview U1.3
## Open the project
1. Install Unity Hub and Unity **6000.3.25f1 (6.3 LTS)**. Use the Windows Build Support module to build for Windows.
2. Clone repository branch `unity/6.3-migration` or download the **OVERSTACK-Unity-project** artifact from the "OVERSTACK Unity source package" workflow.
3. For a repository checkout run `python UnityProject/Tools/export_models.py` from repository root before opening. The Actions project artifact already includes the generated OBJ/MTL and original WAV files; Python is not needed for that artifact.
4. In Unity Hub choose Add → Add project from disk → `UnityProject` (or extracted artifact folder containing Assets, Packages, ProjectSettings). Wait for initial import.
5. The migration slice uses native uGUI Canvas with a legacy-input EventSystem; in Player Settings → Active Input Handling choose Input Manager (Old) or Both if needed. No webview is used.
6. In Unity Editor select OVERSTACK → Create or open migration scene. This generates and saves the real scene and sets it in build settings. Press Play.
7. For native Windows build use File → Build Profiles, or batchmode method ProjectBootstrap.BuildWindows. Editor license and build support must already be configured on the machine.

Controls: WASD/arrows or touch displacement, Space dash, E near crate or trader. Use contextual buttons, select discovered item, drag between grids or transfer/rotate, select a destination cell. Press R to rotate while dragging. Select an artifact after clearing each encounter; optional reinforcement and supply are available from the exit screen. Menu contains hull/weapon preview including locked weapons. This is a migration vertical slice and **not full 5.08 parity**.

## Data and assets
- Original branch `dev/5.08-trade-rework` is unchanged. Its exact source commit is 838342490bbaffc9f954369a7e127081cc0262d9.
- New standalone profile at Application.persistentDataPath/overstack-unity-v1.json, with backup. Wallet, receipts, run and cargo in one serialized file. No web localStorage modification or automatic active-run import. For banked-profile import see below.
- Source package now exports 56 native mesh assets: the original 22 cargo/weapon/transport objects plus 5 hulls, 11 non-boss enemy roles, 12 bosses, 5 decks and a hangar. The new meshes are authored reconstructions of the source silhouette language, not recovered identical 3D models. Original 14 WAV files are copied at export. Real weapon hardpoints, angled preview camera and native boss tactical warning geometry are connected. Exact art, device and Editor acceptance remain open.
- The prototype uses the built-in renderer and native retained-mode uGUI, with safe-area scaling, spatial inventory drag/drop, contextual controls and a floating touch joystick. Eleven cropped icons are rendered from the authored meshes. UI layout, actual pointer behavior, mobile performance, materials, lighting and high-quality art still require Editor/device review before production release. The mesh exporter is reproducible and no new asset purchases are required.

## Verification
Source package workflow compiles the standalone gameplay domain and checks mesh/icon/audio generation, not Unity Editor compilation or uGUI runtime behavior. Unity Editor is unavailable in the authoring environment. No claim of a native executable, successful Editor import, device performance, or AAA acceptance. See docs/UNITY_MIGRATION_ROADMAP.md in the repository for migration gates.

## Import your old banked credits (optional, before first Unity launch)
In the original browser game open DevTools Console and read only your local wallet data with `copy(localStorage.getItem('overstack.meta466'))` in Chromium browsers. Paste into a local file such as `overstack-web-profile.json`. Keep the original file offline; do not commit personal save data. In Unity choose OVERSTACK → Import banked web profile, select that JSON and confirm the displayed credit balance and ownership. The importer refuses to overwrite an existing Unity save or backup. No active run, combat state or unsold cargo is imported yet. Source browser data stays unchanged.
