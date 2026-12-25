# Changelog

All notable changes to this package are documented here.
This project follows [Semantic Versioning](https://semver.org/).

## [0.20.0] - 2026-12-25

### Added
- **Blender sync** (**Tools > Toolkit > Blender Sync**), with a Blender 4.2+ add-on that ships in the package and an **Install Add-on** button.
  - Exports FBX into the Unity project when you save in Blender: one per file, or one per top-level collection.
  - Import rules for the synced folder: colliders from name prefixes, LOD heights, and project materials matched by name.
  - Live link: previews Blender edits in the active scene. Off by default.

## [0.19.0] - 2026-12-10

### Added
- `AGENTS.md` in the package root: a guide for AI coding agents covering namespaces, optional-package defines, conventions, recipes for every runtime API and common mistakes.
- Project Setup **Agent Docs** step and **Tools > Toolkit > Write Agent Docs**: writes a project-level `AGENTS.md` (folders, asmdefs, packages, build scenes, render pipeline, input handling, domain reload, path to the Toolkit guide, Unity working rules). Only the generated section is rewritten. Optionally creates `CLAUDE.md` with `@AGENTS.md`, or adds that import to an existing one.

## [0.18.3] - 2026-12-10

### Changed
- PrimeTween is now installed from its Asset Store **UPM version** (Package Manager > My Assets) instead of the npm scoped registry. The Project Setup reminder offers to open its Asset Store page. Saved settings are migrated, keeping whether PrimeTween was ticked. An npm registry already added to a project's manifest is left alone.

## [0.18.2] - 2026-12-09

### Fixed
- `BootstrapPlayMode.WillLoadEditedScene` no longer stays true for the whole Play session. It now becomes false once the edited scene has loaded, so Bootstrap's `Awake`/`Start` still see true. It is also cleared, and nothing is loaded, when Play Mode didn't start in the Bootstrap scene (e.g. play-mode tests that load Bootstrap themselves).

## [0.18.1] - 2026-12-08

### Fixed
- `HitFlash` no longer erases existing MaterialPropertyBlock overrides. It saves each material slot's block when a flash starts, applies the flash on top of the current block (keeping other overrides), and restores the saved block when the flash ends or the component is disabled. A hit during an active flash extends it and keeps the original pre-flash state. Colours fade from the slot's overridden value if it had one.
- `SoundPlayer` resets reused AudioSources to fresh defaults (distances, priority, rolloff, pan, spread, bypass/mute flags, etc.). `PlayClip` now behaves the same with a new or reused source, and `SoundCue` still applies its own values.

## [0.18.0] - 2026-12-08

### Added
- **Sound cues**: `SoundCue` assets (random clip without repeats, volume/pitch ranges, 2D/3D, mixer group, cooldown) played through a pooled `SoundPlayer`. Inspector preview.
- **Runtime overlay** (UI Toolkit, created on demand):
  - `Toasts.Show(message, type)`.
  - `DamageNumbers.Show(position, amount)`: pooled floating numbers.
  - `StatsOverlay`: FPS, frame-time graph, memory, GC and render counters; F3 toggles.
- **ScriptableObject data**:
  - Float/Int/Bool/String/Vector3 variables (reset on Play, live value in the Inspector).
  - Constant-or-variable references with an Inspector dropdown.
  - Game events (plain and typed) with listener components and a Raise button.
  - `GameObjectSet` runtime sets with `RuntimeSetMember`.
- **Interaction**:
  - `Interactor` (look-at + proximity targeting, press/hold input, prompt with input icons and hold ring, simple inventory).
  - `Interactable` base class.
  - `Door`, `Pickup`, `Button` (`InteractButton`) and `Lever`.

## [0.17.0] - 2026-12-08

### Added
- **Combat effects** in the VFX Library:
  - Weapons: MuzzleFlashLarge (flash, streaks, smoke, light pop), ShellEject (bouncing brass mesh particles), BulletTracer, BarrelSmoke.
  - Impacts: Concrete, Metal, Wood, Dirt, Water, Glass.
  - Blood: BloodHit, BloodSpray, with a Blood Colour setting.
- **Impact kit** (Tools > Toolkit > Create Impact Kit): creates the effects, bullet hole / blood splat / scorch decal prefabs (URP Decal Projector), adds the Decal renderer feature, and creates `Resources/ImpactLibrary.asset`.
- **Runtime API** (`StuMillman.Toolkit.Effects`):
  - `Impacts.Hit(hit)`, `Blood`, `MuzzleFlash`, `EjectShell`, `Tracer`, `Explosion` and `Decal`, with surface lookup from a `Surface` component or the Physics Material name.
  - `VfxPool` for pooling effects; decals fade out and are capped by count.
  - `HitFlash`, `DamageVignette` (URP) and `LightFlash` components.
- New particle texture/materials: `T_Particle_Chunk`, `M_Particle_Chunk`, `M_Particle_Brass`.

## [0.16.0] - 2026-12-07

### Added
- **Greybox shapes**: parametric `GreyboxShape` component that rebuilds its mesh when its fields change. Scenes store only the settings.
  - Basics: Box, Ramp, Cylinder, Cone, Sphere, Capsule, Torus.
  - Traversal: Stairs, Spiral Stairs, Curved Ramp, Arch, Door Frame, Pillar.
  - Architecture: Wall (with door/window openings), Floor, Room (optional ceiling, openings on the front wall), Corner Wall, T Wall.
  - Reference: 1.8 m Reference Figure, Jump Gauge, Grid Floor.
  - GameObject > Toolkit > Greybox menu and a Greybox Scene view overlay (Tools > Toolkit > Greybox Palette). Shapes spawn where the Scene view is looking.
  - Scene view face handles for resizing, with size snapping (default 0.25 m). Settings are in the overlay and Preferences > Toolkit.
  - Prototype materials and colliders by default. Inspector shows only the fields each shape uses, has material swatches, and has **Bake to Mesh Asset**.
  - Scripting API for editor tools and AI agents: `GreyboxEditorUtility.Create` (with Undo) and `GreyboxShape.Create` / `Rebuild()`.

## [0.15.1] - 2026-11-01

### Fixed
- Particle Preview no longer tries to play prefab assets selected in the Project window ("Instantiate Particle System Prefabs before trying to play/simulate them"). It only controls effects in a scene or in Prefab Mode.

## [0.15.0] - 2026-10-31

### Added
- **Particle textures** (Utility Textures step): `T_Particle_SoftCircle`, `Glow`, `Spark`, `Smoke`, `Ring`. White with alpha, so colour comes from the particle system.
- **Particle materials** (URP Particles/Unlit): `M_Particle_Glow`, `Spark`, `Ring` (additive), `SoftAlpha` and `Smoke` (alpha, soft particles).
- **VFX Library** window (Tools > Toolkit > VFX Library): creates starter prefabs, with optional tint.
  - Combat: HitSparks, MuzzleFlash, Explosion.
  - Environment: DustPuff, FootstepDust, SmokeColumn, Fire.
  - Pickups & Magic: PickupSparkle, MagicTrail, HealBurst, LevelUpRing.
- **Particle Preview** Scene view overlay: loop one-shot effects, Restart, Play/Pause, simulation speed, and live particle/system/duration stats.

## [0.14.0] - 2026-10-31

### Added
- **Input prompts** (needs the Input System): show bound controls in UI from templates like `Press {Jump} to jump`.
  - `InputPromptText` component for TextMeshPro, using `<sprite>` icons with a `[Space]`-style text fallback.
  - `InputPromptElement` for UI Toolkit (UXML or code), with inline icon elements.
  - `InputDeviceTracker` switches prompts between keyboard/mouse, Xbox, PlayStation, Switch and generic gamepads when the player uses a different device. Prompts also update when bindings change.
  - `InputPromptIcons` asset mapping controls to icons per device family, with a TMP sprite asset built from them.
  - Tools > Toolkit > Input Prompts: download link and importer for the Kenney Input Prompts pack (CC0), which maps icons by file name. You can also assign your own icons.

## [0.13.0] - 2026-10-31

### Added
- **`[ResetOnPlay]`** for static fields: restores the initial value before each Play (for fast Enter Play Mode without domain reload).
- **`.editorconfig`** in the Git Files step: 4-space indent, Allman braces, `_camelCase` private fields, PascalCase types/members/constants, `I`/`T` prefixes.
- **`SceneLoader`** (needs UniTask): `await SceneLoader.Load("Game", loadingScene: "Loading")` with fade out/in, an optional loading scene, `Progress`, and start/complete events. Uses a persistent `ScreenFader` overlay (needs UGUI).
- **UI tween helpers** (needs PrimeTween): `FadeIn/FadeOut`, `SlideIn/SlideOut`, `PopIn/PopOut`, `Shake` for UGUI (`CanvasGroup`, `RectTransform`, `Transform`) and UI Toolkit (`VisualElement`). Unscaled time by default.

## [0.12.0] - 2026-10-31

### Added
- Optional packages: **UniTask** (from GitHub) and **PrimeTween** (from npm).
- Optional packages can declare a scoped registry. It's added to `Packages/manifest.json` automatically (or the scope is added to an existing registry with the same URL).
- Saved settings from older versions get the new optional packages added.

## [0.11.0] - 2026-10-31

### Added
- **Auto-save**: saves dirty scenes and assets every N minutes (default 5), before entering Play Mode and when the editor loses focus. Untitled scenes are skipped.
- **Play Mode tint**: sets Unity's built-in Playmode tint to a configurable colour (soft red by default).
- **Edit > Preferences > Toolkit** page for these settings, plus toggles for Bootstrap Play Mode and hierarchy headers. Settings are per user.

## [0.10.0] - 2026-10-31

### Added
- **Optional packages** in the Packages section, installed only when ticked:
  - **Alchemy** (open-source inspector attributes), installed from GitHub.
  - **ALINE** (paid, Asset Store): installs its dependencies (Burst, Mathematics, Collections) and reminds you to import ALINE from My Assets, with a button for its Asset Store page.
- The optional list can be edited, and package entries support `name=gitUrl` so git packages aren't reinstalled every run.

## [0.9.0] - 2026-10-31

### Added
- **Prototype Triplanar** URP shader (`StuMillman/Toolkit/Prototype Triplanar`): world-space, procedural grid / checker / plain patterns that keep their size however objects are scaled. Main light with shadows, ambient and fog.
- **Prototype Materials** window (Tools > Toolkit > Prototype Materials): pick a preset colour, pattern, tile size, line width and smoothness, then create the material.
- Default blockout set: `M_Proto_Floor`, `Wall`, `Interactive`, `Water`, `Vegetation`, `Danger`, `Special` in `Assets/_Project/Art/Materials/Prototype`. Created by the Materials setup step or the window's "Create Default Set" button.

## [0.8.0] - 2026-10-31

### Added
- **Utility Textures** setup step. Creates PNGs in `Assets/_Project/Art/Textures/Common`:
  - Solids (2x2): `T_White`, `T_Black`, `T_Grey`, `T_FlatNormal` (imported as a normal map).
  - Noise (256x256, seeded): `T_Noise_White`, `T_Noise_RGB`, `T_Noise_Perlin` (tileable). Linear, uncompressed, no mipmaps.
  - Prototype (512x512): `T_Proto_Grid` (1m tile with 0.25m lines), `T_Proto_Checker`, `T_Proto_UVTest`.
  - Gradients: `T_Gradient_Horizontal`, `T_Gradient_Vertical`, `T_Gradient_Radial`. Linear, clamped.
- Existing textures are never overwritten.

## [0.7.0] - 2026-10-29

### Added
- **Build info**: each build gets the version, an auto-incrementing build number, git commit/branch (and whether there were uncommitted changes) and the build time. Read it with `StuMillman.Toolkit.BuildInfo.Current`.
- The build number is stored in `ProjectSettings/StuMillmanToolkit/BuildNumber.txt` and also sets the Android version code and iOS/macOS build number.

## [0.6.4] - 2026-10-29

### Changed
- New Hierarchy window: header bars are drawn behind the row so the expand/collapse arrow stays visible. The name, icon and other columns are hidden on header rows.

## [0.6.3] - 2026-10-29

### Changed
- Hierarchy header bars now span the full row (all columns in the new Hierarchy window).
- Header colours are more muted.

## [0.6.2] - 2026-10-29

### Fixed
- Hierarchy headers didn't show in Unity 6.6's new Hierarchy window. They now hook `HierarchyWindow.BindViewItem` there. The legacy window still uses the IMGUI callback.

## [0.6.1] - 2026-10-29

### Fixed
- Compile errors on newer Unity 6 versions: hierarchy headers now use `hierarchyWindowItemByEntityIdOnGUI` and `EntityIdToObject` on Unity 6.3+.

## [0.6.0] - 2026-10-29

### Added
- **Hierarchy headers**: objects named like `--- Managers ---` are drawn as coloured bars (colour based on the name). Toggle with Tools > Toolkit > Hierarchy Headers. In builds, header children move up a level and the header objects are removed.
- **Scene switcher**: a main toolbar dropdown (Unity 6.3+) listing Build Settings scenes. On older versions use Tools > Toolkit > Switch Scene...

## [0.5.0] - 2026-10-29

### Added
- **Project Settings** section: company/product name and bundle ID, Linear color space, fast Enter Play Mode (no domain/scene reload), Input System as the only input handler (prompts for an editor restart).
- **Git Files** section: writes a Unity `.gitignore` and `.gitattributes` (Smart Merge rules, binary rules, Git LFS rules commented out) to the project root.
- **Assembly Definitions** section: creates `<Product>.Runtime` and `<Product>.Editor` asmdefs in `_Project/Scripts` with common package references.
- **Bootstrap Play Mode** (Tools > Toolkit > Bootstrap Play Mode): Play always starts in the first Build Settings scene, then loads the scene(s) you were editing. Runtime code can check `StuMillman.Toolkit.BootstrapPlayMode.WillLoadEditedScene`.
- **Screenshot tool** (Tools > Toolkit > Screenshot): F12 captures the Game view to `<Project>/Screenshots`, with x2/x4 options.

### Changed
- `com.unity.modules.screencapture` is no longer removed by default (the screenshot tool needs it). It's taken off saved remove lists automatically.

## [0.4.0] - 2026-10-29

### Added
- Default remove list now covers Unity 6.6 template modules: 2D (physics2d, physicscore2d, tilemap, vectorgraphics), platform/services (adaptiveperformance, androidjni, unityanalytics, xr), media/content (video, screencapture, assetbundle, unitywebrequest*) and terrain (terrain, terrainphysics, tetgen).
- Settings saved by older versions get the new defaults added automatically. Your own entries are kept.
- Console now lists packages skipped because they aren't in the manifest.

## [0.3.1] - 2026-10-29

### Fixed
- Package removal did nothing ("Packages already up to date"). Installed packages are now read with `Client.List` instead of `PackageInfo.FindForPackageName`.

## [0.3.0] - 2026-10-29

### Added
- Scene setup: creates Bootstrap, MainMenu and Game scenes in `Assets/_Project/Scenes` and adds them to Build Settings (Bootstrap first).
- Each scene can include a camera and light, organiser objects (`--- Managers ---`, `--- Environment ---`, `--- UI ---`, `--- Dynamic ---`), a URP Global Volume (shared profile with ACES tonemapping and light bloom) and test geometry (ground plane and cubes using the default materials). Each item can be toggled per scene.
- Opens the first scene and optionally deletes the template's `SampleScene`.

## [0.2.0] - 2026-10-29

### Added
- Package removal: removes unneeded default packages (Version Control, Visual Scripting, Multiplayer Center) and rarely used built-in modules (cloth, vehicles, VR, wind, umbra). The list is editable.

### Changed
- Packages are now installed and removed in a single request via **Apply Package Changes**.

## [0.1.0] - 2026-10-29

### Added
- Project Setup window (**Tools > Toolkit > Project Setup**).
- Folder setup with an editable folder list and optional `.gitkeep` files.
- Default URP material creation.
- Package installer (Input System, Cinemachine, AI Navigation by default).
